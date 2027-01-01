using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Vela.Avalonia.Motion;

/// <summary>
/// Reusable spring-driven sliding indicator controller shared by Tabs, SegmentedControl,
/// NavigationView, DockBar, and menus. Moves a single indicator element along X/Y/Width/Height
/// using compositor-friendly transforms with zero per-frame allocations.
/// </summary>
public sealed class SpringGlideTrack
{
    private readonly Visual _owner;
    private readonly SpringChannel _x;
    private readonly SpringChannel _y;
    private readonly SpringChannel _w;
    private readonly SpringChannel _h;
    private readonly SpringChannel _opacity;
    private readonly SpringRunner _runner;

    private Control? _indicator;
    private TranslateTransform? _translate;
    private bool _hasPositioned;
    private bool _trackVertical;
    private bool _driveHeight;

    public SpringGlideTrack(Visual owner, SpringSpec? spec = null, bool trackVertical = false, bool driveHeight = false)
    {
        _owner = owner;
        var motion = spec ?? VelaMotionTokens.Springs.Morph;
        _x = new SpringChannel(0.0, motion);
        _y = new SpringChannel(0.0, motion);
        _w = new SpringChannel(0.0, motion);
        _h = new SpringChannel(0.0, motion);
        _opacity = new SpringChannel(0.0, VelaMotionTokens.Springs.Snappy);
        _runner = new SpringRunner(owner, OnTick);
        _trackVertical = trackVertical;
        _driveHeight = driveHeight;
    }

    public bool HasPositioned => _hasPositioned;

    public void AttachIndicator(Control? indicator)
    {
        _indicator = indicator;
        _hasPositioned = false;

        if (_indicator is null)
        {
            _translate = null;
            return;
        }

        _translate = new TranslateTransform();
        _indicator.RenderTransformOrigin = RelativePoint.TopLeft;
        _indicator.RenderTransform = _translate;
        _indicator.Opacity = 0.0;
    }

    public void ConfigureAxis(bool trackVertical, bool driveHeight)
    {
        _trackVertical = trackVertical;
        _driveHeight = driveHeight;
    }

    public void MoveTo(Rect targetBounds, bool animate)
    {
        if (_indicator is null)
            return;

        if (!double.IsFinite(targetBounds.Width) || targetBounds.Width <= 0 ||
            !double.IsFinite(targetBounds.Height) || targetBounds.Height <= 0)
            return;

        if (!_hasPositioned || !animate || VelaMotion.IsReducedMotionEffective(_owner))
        {
            _x.Jump(targetBounds.X);
            _y.Jump(targetBounds.Y);
            _w.Jump(targetBounds.Width);
            _h.Jump(targetBounds.Height);
            _opacity.Jump(1.0);
            _hasPositioned = true;
            Apply();
            return;
        }

        _x.SetTarget(targetBounds.X);
        _y.SetTarget(targetBounds.Y);
        _w.SetTarget(targetBounds.Width);
        _h.SetTarget(targetBounds.Height);
        _opacity.SetTarget(1.0);
        _runner.Wake();
    }

    public void MoveToTarget(Visual track, Visual target, bool animate, Thickness inset = default)
    {
        var origin = target.TranslatePoint(new Point(0, 0), track);
        if (!origin.HasValue)
            return;

        var rect = new Rect(
            origin.Value.X + inset.Left,
            origin.Value.Y + inset.Top,
            Math.Max(0, target.Bounds.Width - inset.Left - inset.Right),
            Math.Max(0, target.Bounds.Height - inset.Top - inset.Bottom));

        MoveTo(rect, animate);
    }

    public void Hide(bool resetPosition = false, bool animate = true)
    {
        if (resetPosition)
            _hasPositioned = false;

        if (_indicator is null)
            return;

        if (!animate || VelaMotion.IsReducedMotionEffective(_owner))
        {
            _opacity.Jump(0.0);
            Apply();
            return;
        }

        _opacity.SetTarget(0.0);
        _runner.Wake();
    }

    public void Stop()
    {
        _runner.Stop();
    }

    private bool OnTick(double dt)
    {
        var active = _x.Step(dt);
        if (_trackVertical)
            active |= _y.Step(dt);
        active |= _w.Step(dt);
        if (_driveHeight)
            active |= _h.Step(dt);
        active |= _opacity.Step(dt);

        Apply();
        return active;
    }

    private void Apply()
    {
        if (_indicator is null)
            return;

        if (_translate is not null)
        {
            _translate.X = _x.Value;
            if (_trackVertical)
                _translate.Y = _y.Value;
        }

        if (_w.Value > 0.5)
            _indicator.Width = _w.Value;
        if (_driveHeight && _h.Value > 0.5)
            _indicator.Height = _h.Value;

        _indicator.Opacity = Math.Clamp(_opacity.Value, 0.0, 1.0);
    }
}
