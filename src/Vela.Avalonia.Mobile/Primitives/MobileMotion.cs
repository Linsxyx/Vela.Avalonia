using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Vela.Avalonia.Motion;

namespace Vela.Avalonia.Mobile;

/// <summary>
/// A single interactive spring. Detached controls and reduced-motion transitions
/// publish the endpoint synchronously, including the completion callback.
/// </summary>
internal sealed class MobileSpring
{
    private readonly Control _owner;
    private readonly SpringChannel _channel;
    private readonly SpringRunner _runner;
    private readonly Action<double> _apply;
    private readonly Action? _completed;

    public MobileSpring(Control owner, Action<double> apply, Action? completed = null)
    {
        _owner = owner;
        _apply = apply;
        _completed = completed;
        _channel = new SpringChannel(0, VelaMotionTokens.Springs.Gentle);
        _runner = new SpringRunner(owner, Tick);
        owner.DetachedFromVisualTree += (_, _) => Finish();
    }

    public double Value => _channel.Value;
    public double Target => _channel.Target;
    public double Velocity => _channel.Velocity;

    public void Jump(double value)
    {
        _runner.Stop();
        _channel.Jump(value);
        _apply(value);
    }

    public void Animate(double target, double velocity = 0)
    {
        // A programmatic reversal keeps the current momentum. Dragging calls Jump,
        // so even a zero-speed handoff starts with the correct velocity.
        _channel.SetTarget(target, initialVelocity: velocity == 0 && _channel.IsAnimating ? null : velocity);
        if (_channel.IsAnimating && TopLevel.GetTopLevel(_owner) is not null)
            _runner.Wake();
        else
            Finish();
    }

    private void Finish()
    {
        Jump(Target);
        _completed?.Invoke();
    }

    private bool Tick(double dt)
    {
        var active = _channel.Step(dt);
        _apply(Value);
        if (!active)
            _completed?.Invoke();
        return active;
    }
}

/// <summary>Time-weighted pointer speed in DIPs per second, independent of the input sampling rate.</summary>
internal struct MobileVelocity
{
    private ulong _timestamp;
    private double _position;
    private double _speed;
    private bool _hasSpeed;

    public void Reset(ulong timestamp)
    {
        this = default;
        _timestamp = timestamp;
    }

    public void Sample(double position, ulong timestamp)
    {
        if (timestamp <= _timestamp)
            return;

        var elapsed = timestamp - _timestamp;
        var speed = Math.Clamp((position - _position) * 1000 / elapsed, -4000, 4000);
        _speed = _hasSpeed && elapsed < 100
            ? double.Lerp(_speed, speed, 1 - Math.Exp(elapsed / -32.0))
            : speed;
        _hasSpeed = true;
        _position = position;
        _timestamp = timestamp;
    }

    public readonly double Release(ulong timestamp)
    {
        if (timestamp < _timestamp)
            return 0;
        // A held finger should never turn an earlier flick into a dismissal.
        return _speed * Math.Clamp((100.0 - (timestamp - _timestamp)) / 68.0, 0, 1);
    }
}

/// <summary>
/// Defers capture until the pointer moves along the requested axis. All coordinates
/// are relative to the stationary owner, even while its content is being translated.
/// </summary>
internal sealed class MobileDrag
{
    private readonly Control _owner;
    private readonly bool _horizontal;
    private readonly Func<Point, Visual?, double, bool> _begin;
    private readonly Action<double> _move;
    private readonly Action<double, bool> _end;

    private IPointer? _pointer;
    private Point _origin;
    private Visual? _source;
    private ScrollViewer? _scroll;
    private bool _dragging;
    private MobileVelocity _velocity;

    public MobileDrag(Control owner, bool horizontal, Func<Point, Visual?, double, bool> begin,
        Action<double> move, Action<double, bool> end)
    {
        _owner = owner;
        _horizontal = horizontal;
        _begin = begin;
        _move = move;
        _end = end;
        owner.AddHandler(InputElement.PointerPressedEvent, Pressed, RoutingStrategies.Tunnel);
        owner.AddHandler(InputElement.PointerMovedEvent, Moved, RoutingStrategies.Tunnel);
        owner.AddHandler(InputElement.PointerReleasedEvent, Released, RoutingStrategies.Tunnel);
        owner.PointerCaptureLost += (_, e) =>
        {
            if (_dragging && e.Pointer == _pointer && e.Pointer.Captured != owner)
                Cancel();
        };
        owner.DetachedFromVisualTree += (_, _) => Cancel();
    }

    public void Cancel()
    {
        var pointer = _pointer;
        var dragging = _dragging;
        Reset();
        if (!dragging)
            return;

        if (pointer?.Captured == _owner)
            pointer.Capture(null);
        _end(0, true);
    }

    private void Reset()
    {
        _pointer = null;
        _source = null;
        _scroll = null;
        _dragging = false;
    }

    private void Pressed(object? sender, PointerPressedEventArgs e)
    {
        if (_dragging || !e.Pointer.IsPrimary || !e.GetCurrentPoint(_owner).Properties.IsLeftButtonPressed)
            return;

        _pointer = e.Pointer;
        _origin = e.GetPosition(_owner);
        _source = e.Source as Visual;
        _scroll = null;
        if (!_horizontal)
        {
            for (var visual = _source; visual is not null && visual != _owner; visual = visual.GetVisualParent())
            {
                if (visual is ScrollViewer scroll)
                {
                    _scroll = scroll;
                    break;
                }
            }
        }
        _velocity.Reset(e.Timestamp);
    }

    private void Moved(object? sender, PointerEventArgs e)
    {
        if (_pointer != e.Pointer)
            return;
        if (!e.GetCurrentPoint(_owner).Properties.IsLeftButtonPressed)
        {
            Cancel();
            return;
        }

        var position = e.GetPosition(_owner);
        var delta = position - _origin;
        var distance = _horizontal ? delta.X : delta.Y;
        if (!_dragging)
        {
            var cross = _horizontal ? delta.Y : delta.X;
            if (Math.Max(Math.Abs(distance), Math.Abs(cross)) < 6)
                return;
            if (Math.Abs(cross) >= Math.Abs(distance))
            {
                Reset();
                return;
            }

            // While a nested list can scroll, keep moving the origin with the finger.
            // Only the remaining downward pull after reaching the top belongs to us.
            if (_scroll is not null && (_scroll.Offset.Y > 0.5 || distance < 0))
            {
                _origin = position;
                _velocity.Reset(e.Timestamp);
                return;
            }
            if (!_begin(_origin, _source, distance))
            {
                Reset();
                return;
            }

            e.PreventGestureRecognition();
            e.Pointer.Capture(_owner);
            _dragging = true;
        }

        _velocity.Sample(distance, e.Timestamp);
        _move(distance);
        e.Handled = true;
    }

    private void Released(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _pointer)
            return;

        var dragging = _dragging;
        Reset();
        if (!dragging)
            return;

        e.Pointer.Capture(null);
        e.Handled = true;
        _end(_velocity.Release(e.Timestamp), false);
    }
}
