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

    public void Jump(double value)
    {
        _runner.Stop();
        _channel.Jump(value);
        _apply(value);
    }

    public void Animate(double target, double velocity = 0)
    {
        _channel.SetTarget(target, initialVelocity: velocity);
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
    private ulong _timestamp;
    private double _last;
    private double _velocity;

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
        if (_dragging || !e.GetCurrentPoint(_owner).Properties.IsLeftButtonPressed)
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
        _last = _velocity = 0;
        _timestamp = e.Timestamp;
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
                _timestamp = e.Timestamp;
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

        if (e.Timestamp > _timestamp)
        {
            _velocity = Math.Clamp((distance - _last) * 1000 / (e.Timestamp - _timestamp), -4000, 4000);
            _timestamp = e.Timestamp;
        }
        _last = distance;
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
        _end(e.Timestamp > _timestamp + 100 ? 0 : _velocity, false);
    }
}
