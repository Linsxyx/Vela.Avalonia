using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;
using Vela.Avalonia.Primitives;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Borderless Skia progressive-blur scroll edge surface (iOS 26 style soft glass edge).
/// Captures the underlying backdrop, applies a clamped Gaussian blur with optional translucent tint,
/// and smoothly feathers alpha to transparent along the inner edge with zero border lines or hard seams.
/// </summary>
public sealed class VelaProgressiveBlur : Control
{
    private const double MinOpacity = 0.01;
    private IDisposable? _suspension;
    private bool _renderSuspended;

    public static readonly StyledProperty<VelaProgressiveBlurEdge> EdgeProperty =
        AvaloniaProperty.Register<VelaProgressiveBlur, VelaProgressiveBlurEdge>(
            nameof(Edge), VelaProgressiveBlurEdge.Top);

    public static readonly StyledProperty<double> BlurRadiusProperty =
        AvaloniaProperty.Register<VelaProgressiveBlur, double>(
            nameof(BlurRadius), 16.0, validate: value => double.IsFinite(value) && value >= 0);

    public static readonly StyledProperty<double> FeatherStartProperty =
        AvaloniaProperty.Register<VelaProgressiveBlur, double>(
            nameof(FeatherStart), 0.56, validate: value => double.IsFinite(value) && value is >= 0 and <= 0.95);

    public static readonly StyledProperty<IBrush?> TintBrushProperty =
        AvaloniaProperty.Register<VelaProgressiveBlur, IBrush?>(nameof(TintBrush));

    public VelaProgressiveBlurEdge Edge { get => GetValue(EdgeProperty); set => SetValue(EdgeProperty, value); }
    public double BlurRadius { get => GetValue(BlurRadiusProperty); set => SetValue(BlurRadiusProperty, value); }
    public double FeatherStart { get => GetValue(FeatherStartProperty); set => SetValue(FeatherStartProperty, value); }
    public IBrush? TintBrush { get => GetValue(TintBrushProperty); set => SetValue(TintBrushProperty, value); }

    static VelaProgressiveBlur()
    {
        AffectsRender<VelaProgressiveBlur>(
            EdgeProperty,
            BlurRadiusProperty,
            FeatherStartProperty,
            TintBrushProperty);
    }

    public VelaProgressiveBlur()
    {
        IsHitTestVisible = false;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _suspension?.Dispose();
        _suspension = VelaTopLevelSuspension.Subscribe(this, OnRenderSuspensionChanged, out _renderSuspended);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _suspension?.Dispose();
        _suspension = null;
        _renderSuspended = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnRenderSuspensionChanged(bool suspended)
    {
        if (_renderSuspended == suspended)
            return;
        _renderSuspended = suspended;
        InvalidateVisual();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty ||
            (change.Property == OpacityProperty &&
             (change.GetOldValue<double>() > MinOpacity) != (Opacity > MinOpacity)))
            InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_renderSuspended || !IsEffectivelyVisible || Opacity <= MinOpacity ||
            Bounds.Width <= 1 || Bounds.Height <= 1)
            return;

        var tintColor = ResolveTintColor(TintBrush);
        if (BlurRadius <= 0.1 && tintColor.Alpha == 0)
            return;

        context.Custom(new ProgressiveBlurDrawOp(
            new Rect(Bounds.Size),
            Edge,
            (float)Math.Clamp(BlurRadius, 0.0, 48.0),
            (float)Math.Clamp(FeatherStart, 0.0, 0.95),
            tintColor));
    }

    private static SKColor ResolveTintColor(IBrush? brush)
    {
        if (brush is ISolidColorBrush solid)
        {
            var c = solid.Color;
            var alpha = (byte)Math.Clamp(Math.Round(c.A * Math.Clamp(solid.Opacity, 0.0, 1.0)), 0, 255);
            return new SKColor(c.R, c.G, c.B, alpha);
        }

        return SKColors.Transparent;
    }

    private sealed class ProgressiveBlurDrawOp : ICustomDrawOperation
    {
        private static readonly SKSamplingOptions LinearSampling = new(SKFilterMode.Linear, SKMipmapMode.None);

        // Cubic smoothstep alpha samples across [FeatherStart, 1.0]:
        // t = 0.00 -> 1.000 (255), 0.25 -> 0.844 (215), 0.50 -> 0.500 (128), 0.75 -> 0.156 (40), 1.00 -> 0.000 (0).
        private static readonly SKColor[] FeatherMaskColors =
        [
            new(255, 255, 255, 255),
            new(255, 255, 255, 255),
            new(255, 255, 255, 215),
            new(255, 255, 255, 128),
            new(255, 255, 255, 40),
            new(255, 255, 255, 0),
        ];

        private readonly Rect _bounds;
        private readonly VelaProgressiveBlurEdge _edge;
        private readonly float _blurRadius;
        private readonly float _featherStart;
        private readonly SKColor _tintColor;

        public Rect Bounds => _bounds;

        public ProgressiveBlurDrawOp(
            Rect bounds,
            VelaProgressiveBlurEdge edge,
            float blurRadius,
            float featherStart,
            SKColor tintColor)
        {
            _bounds = bounds;
            _edge = edge;
            _blurRadius = blurRadius;
            _featherStart = featherStart;
            _tintColor = tintColor;
        }

        public bool HitTest(Point p) => false;

        public bool Equals(ICustomDrawOperation? other) =>
            other is ProgressiveBlurDrawOp op &&
            _bounds == op._bounds &&
            _edge == op._edge &&
            MathF.Abs(_blurRadius - op._blurRadius) < 0.01f &&
            MathF.Abs(_featherStart - op._featherStart) < 0.001f &&
            _tintColor == op._tintColor;

        public void Dispose()
        {
        }

        public void Render(ImmediateDrawingContext context)
        {
            if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } skiaFeature)
                return;

            using var lease = skiaFeature.Lease();
            if (lease.CurrentOpacity <= MinOpacity || lease.SkSurface is not { } surface)
                return;

            var canvas = lease.SkCanvas;
            var totalMatrix = canvas.TotalMatrix;
            if (!totalMatrix.TryInvert(out var deviceToLocal))
                return;

            var w = (float)_bounds.Width;
            var h = (float)_bounds.Height;
            var localRect = SKRect.Create(w, h);
            var deviceRect = totalMatrix.MapRect(localRect);
            var region = VelaLiquidGlassLens.ComputeSnapshotRegion(deviceRect, canvas.DeviceClipBounds);
            if (region.IsEmpty)
                return;

            var sigma = _blurRadius * 0.5f;
            if (lease.GrContext is null)
                sigma = MathF.Min(sigma, 10.0f);

            var layerAlpha = (byte)Math.Clamp(Math.Round(lease.CurrentOpacity * 255.0), 0, 255);
            if (layerAlpha == 0)
                return;

            using var layerPaint = new SKPaint { Color = SKColors.White.WithAlpha(layerAlpha) };

            canvas.Save();
            canvas.ClipRect(localRect);
            canvas.SaveLayer(localRect, layerPaint);

            if (sigma > 0.05f)
            {
                using var snapshot = surface.Snapshot(region);
                if (snapshot is not null)
                {
                    var snapshotToLocal = deviceToLocal.PreConcat(SKMatrix.CreateTranslation(region.Left, region.Top));
                    using var sceneShader = snapshot.ToShader(
                        SKShaderTileMode.Clamp,
                        SKShaderTileMode.Clamp,
                        LinearSampling,
                        snapshotToLocal);
                    using var shaderInput = SKImageFilter.CreateShader(sceneShader);
                    using var blurFilter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp, shaderInput);
                    using var blurPaint = new SKPaint { ImageFilter = blurFilter };
                    canvas.DrawRect(localRect, blurPaint);
                }
            }

            if (_tintColor.Alpha > 0)
            {
                using var tintPaint = new SKPaint { Color = _tintColor };
                canvas.DrawRect(localRect, tintPaint);
            }

            var span = 1.0f - _featherStart;
            var p0 = _edge == VelaProgressiveBlurEdge.Top ? new SKPoint(0, 0) : new SKPoint(0, h);
            var p1 = _edge == VelaProgressiveBlurEdge.Top ? new SKPoint(0, h) : new SKPoint(0, 0);
            float[] maskPositions =
            [
                0.0f,
                _featherStart,
                _featherStart + span * 0.25f,
                _featherStart + span * 0.50f,
                _featherStart + span * 0.75f,
                1.0f,
            ];

            using var maskShader = SKShader.CreateLinearGradient(
                p0, p1, FeatherMaskColors, maskPositions, SKShaderTileMode.Clamp);
            using var maskPaint = new SKPaint
            {
                BlendMode = SKBlendMode.DstIn,
                Shader = maskShader,
            };
            canvas.DrawRect(localRect, maskPaint);

            canvas.Restore();
            canvas.Restore();
        }
    }
}
