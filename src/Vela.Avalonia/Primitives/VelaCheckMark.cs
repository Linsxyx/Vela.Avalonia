using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Vela.Avalonia.Motion;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Self-driving 3-point morphing checkbox glyph that smoothly morphs between a checkmark
/// and an indeterminate dash while drawing along its path via spring physics.
/// Bind <see cref="State"/> directly to a native <see cref="CheckBox.IsChecked"/> property,
/// or drive <see cref="DrawProgress"/> / <see cref="DashMorph"/> manually.
/// </summary>
public sealed class VelaCheckMark : Control
{
    public static readonly StyledProperty<bool?> StateProperty =
        AvaloniaProperty.Register<VelaCheckMark, bool?>(nameof(State), false);

    public static readonly StyledProperty<double> DrawProgressProperty =
        AvaloniaProperty.Register<VelaCheckMark, double>(nameof(DrawProgress), 0.0);

    public static readonly StyledProperty<double> DashMorphProperty =
        AvaloniaProperty.Register<VelaCheckMark, double>(nameof(DashMorph), 0.0);

    public static readonly StyledProperty<IBrush?> StrokeProperty =
        AvaloniaProperty.Register<VelaCheckMark, IBrush?>(nameof(Stroke));

    public bool? State { get => GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public double DrawProgress { get => GetValue(DrawProgressProperty); set => SetValue(DrawProgressProperty, value); }
    public double DashMorph { get => GetValue(DashMorphProperty); set => SetValue(DashMorphProperty, value); }
    public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    private readonly SpringChannel _drawSpring = new(0.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringChannel _morphSpring = new(0.0, VelaMotionTokens.Springs.Morph);
    private SpringRunner? _runner;
    private bool _hasAnimatedState;

    private Pen? _cachedPen;
    private IBrush? _cachedStroke;
    private StreamGeometry? _cachedGeom;
    private double _cachedWidth = -1;
    private double _cachedHeight = -1;
    private double _cachedProgress = -1;
    private double _cachedMorph = -1;

    static VelaCheckMark()
    {
        AffectsRender<VelaCheckMark>(DrawProgressProperty, DashMorphProperty, StrokeProperty);
        StateProperty.Changed.AddClassHandler<VelaCheckMark>((m, _) => m.OnStateChanged());
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (IsSet(StateProperty))
            SyncFromState(animate: false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _runner?.Stop();
    }

    private void OnStateChanged()
    {
        var animate = _hasAnimatedState && VisualRoot is not null;
        _hasAnimatedState = true;
        SyncFromState(animate);
    }

    private void SyncFromState(bool animate)
    {
        var active = State != false;
        var indeterminate = State is null;

        var targetDraw = active ? 1.0 : 0.0;
        var targetMorph = indeterminate ? 1.0 : 0.0;

        if (!animate || VelaMotion.IsReducedMotionEffective(this))
        {
            _runner?.Stop();
            _drawSpring.Jump(targetDraw);
            _morphSpring.Jump(targetMorph);
            DrawProgress = targetDraw;
            DashMorph = targetMorph;
            return;
        }

        _runner ??= new SpringRunner(this, OnTick);
        _drawSpring.SetTarget(targetDraw, VelaMotionTokens.Springs.Snappy);
        _morphSpring.SetTarget(targetMorph, VelaMotionTokens.Springs.Morph);
        _runner.Wake();
    }

    private bool OnTick(double dt)
    {
        var a = _drawSpring.Step(dt);
        var b = _morphSpring.Step(dt);
        DrawProgress = Math.Clamp(_drawSpring.Value, 0.0, 1.0);
        DashMorph = Math.Clamp(_morphSpring.Value, 0.0, 1.0);
        return a || b;
    }

    public override void Render(DrawingContext context)
    {
        var progress = Math.Clamp(DrawProgress, 0.0, 1.0);
        if (progress <= 0.01 || Stroke is null)
            return;

        var sx = Bounds.Width / 18.0;
        var sy = Bounds.Height / 18.0;
        var m = Math.Clamp(DashMorph, 0.0, 1.0);

        static double Lerp(double a, double b, double t) => a + (b - a) * t;

        var p0 = new Point(Lerp(4.25, 4.75, m) * sx, Lerp(9.25, 9.0, m) * sy);
        var p1 = new Point(Lerp(7.25, 9.0, m) * sx, Lerp(12.25, 9.0, m) * sy);
        var p2 = new Point(Lerp(13.75, 13.25, m) * sx, Lerp(5.75, 9.0, m) * sy);

        var len1 = Dist(p0, p1);
        var len2 = Dist(p1, p2);
        var total = len1 + len2;
        if (total <= 1e-4)
            return;

        var drawDist = total * progress;
        if (_cachedPen is null || !ReferenceEquals(_cachedStroke, Stroke))
        {
            _cachedStroke = Stroke;
            _cachedPen = new Pen(Stroke, 1.85, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        }

        if (_cachedGeom is null
            || Math.Abs(_cachedWidth - Bounds.Width) > 0.01
            || Math.Abs(_cachedHeight - Bounds.Height) > 0.01
            || Math.Abs(_cachedProgress - progress) > 1e-4
            || Math.Abs(_cachedMorph - m) > 1e-4)
        {
            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                ctx.BeginFigure(p0, isFilled: false);
                if (drawDist <= len1)
                {
                    var t = drawDist / len1;
                    ctx.LineTo(new Point(Lerp(p0.X, p1.X, t), Lerp(p0.Y, p1.Y, t)));
                }
                else
                {
                    ctx.LineTo(p1);
                    var t = Math.Clamp((drawDist - len1) / Math.Max(len2, 1e-4), 0.0, 1.0);
                    ctx.LineTo(new Point(Lerp(p1.X, p2.X, t), Lerp(p1.Y, p2.Y, t)));
                }
                ctx.EndFigure(isClosed: false);
            }
            _cachedGeom = geom;
            _cachedWidth = Bounds.Width;
            _cachedHeight = Bounds.Height;
            _cachedProgress = progress;
            _cachedMorph = m;
        }

        context.DrawGeometry(null, _cachedPen, _cachedGeom);
    }

    private static double Dist(Point a, Point b) => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
}
