using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Styling;
using SkiaSharp;
using Vela.Avalonia.Primitives;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Clean-room MIT GPU optical refraction layer for <see cref="VelaLiquidGlass"/>.
/// Uses a rounded-box signed distance field (SDF) convex lens profile in SkSL to bend
/// the underlying scene along the glass bezel with chromatic dispersion and Fresnel specular rim lighting.
/// The optical effect stays active while scrolling unless the window explicitly opts into suspension.
/// </summary>
public sealed class VelaLiquidGlassLens : Control
{
    internal const double MinOpacity = 0.01;
    private VelaGlassInteractionState? _interaction;
    private IDisposable? _suspension;
    private bool _suspended;
    private bool _renderSuspended;

    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        Border.CornerRadiusProperty.AddOwner<VelaLiquidGlassLens>();

    public static readonly StyledProperty<double> BevelWidthProperty =
        AvaloniaProperty.Register<VelaLiquidGlassLens, double>(nameof(BevelWidth), 16.0);

    public static readonly StyledProperty<double> RefractionProperty =
        AvaloniaProperty.Register<VelaLiquidGlassLens, double>(nameof(Refraction), 0.75);

    public static readonly StyledProperty<double> DispersionProperty =
        AvaloniaProperty.Register<VelaLiquidGlassLens, double>(nameof(Dispersion), 0.55);

    public static readonly StyledProperty<double> SpecularProperty =
        AvaloniaProperty.Register<VelaLiquidGlassLens, double>(nameof(Specular), 0.85);

    public static readonly StyledProperty<bool> EnableRefractionProperty =
        AvaloniaProperty.Register<VelaLiquidGlassLens, bool>(nameof(EnableRefraction), true);

    public CornerRadius CornerRadius { get => GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public double BevelWidth { get => GetValue(BevelWidthProperty); set => SetValue(BevelWidthProperty, value); }
    public double Refraction { get => GetValue(RefractionProperty); set => SetValue(RefractionProperty, value); }
    public double Dispersion { get => GetValue(DispersionProperty); set => SetValue(DispersionProperty, value); }
    public double Specular { get => GetValue(SpecularProperty); set => SetValue(SpecularProperty, value); }
    public bool EnableRefraction { get => GetValue(EnableRefractionProperty); set => SetValue(EnableRefractionProperty, value); }

    static VelaLiquidGlassLens()
    {
        AffectsRender<VelaLiquidGlassLens>(
            CornerRadiusProperty,
            BevelWidthProperty,
            RefractionProperty,
            DispersionProperty,
            SpecularProperty,
            EnableRefractionProperty);
    }

    public VelaLiquidGlassLens()
    {
        IsHitTestVisible = false;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _suspension?.Dispose();
        _suspension = VelaTopLevelSuspension.Subscribe(this, OnRenderSuspensionChanged, out _renderSuspended);
        if (TopLevel.GetTopLevel(this) is { } top)
        {
            _interaction = VelaGlassInteractionState.For(top);
            _interaction.Changed += OnInteractionChanged;
            OnInteractionChanged(this, EventArgs.Empty);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _suspension?.Dispose();
        _suspension = null;
        _renderSuspended = false;
        if (_interaction is not null)
            _interaction.Changed -= OnInteractionChanged;
        _interaction = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnRenderSuspensionChanged(bool suspended)
    {
        if (_renderSuspended == suspended)
            return;
        _renderSuspended = suspended;
        // Re-record on both edges so suspending drops the retained LiquidGlassDrawOp
        // (releasing native Skia lens resources and preventing refraction against an unblurred scene)
        // and resuming restores it immediately.
        InvalidateVisual();
    }

    private void OnInteractionChanged(object? sender, EventArgs e)
    {
        var suspended = _interaction?.IsRefractionSuspended == true;
        if (_suspended == suspended)
            return;
        _suspended = suspended;
        // Replace the retained draw operation at both edges of a scroll, even if the
        // lens itself is stationary and only the content behind it has changed.
        InvalidateVisual();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // A cached empty draw list needs recording again when the lens fades back in.
        if (change.Property == IsVisibleProperty ||
            (change.Property == OpacityProperty && (change.GetOldValue<double>() > MinOpacity) != (Opacity > MinOpacity)))
            InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_renderSuspended || !IsEffectivelyVisible || Opacity <= MinOpacity || !EnableRefraction || Bounds.Width <= 1 || Bounds.Height <= 1)
            return;

        var isDark = ActualThemeVariant == ThemeVariant.Dark;
        context.Custom(new LiquidGlassDrawOp(
            new Rect(Bounds.Size),
            CornerRadius,
            (float)Math.Clamp(BevelWidth, 2.0, 48.0),
            (float)Math.Clamp(Refraction, 0.0, 1.5),
            (float)Math.Clamp(Dispersion, 0.0, 1.5),
            (float)Math.Clamp(Specular, 0.0, 1.5),
            isDark,
            rimOnly: _suspended));
    }

    internal static SKRectI ComputeSnapshotRegion(SKRect deviceRect, SKRectI deviceClipBounds)
    {
        if (deviceClipBounds.IsEmpty)
            return SKRectI.Empty;

        var left = Math.Max(Math.Max(0, deviceClipBounds.Left), (int)MathF.Floor(deviceRect.Left));
        var top = Math.Max(Math.Max(0, deviceClipBounds.Top), (int)MathF.Floor(deviceRect.Top));
        var right = Math.Min(deviceClipBounds.Right, (int)MathF.Ceiling(deviceRect.Right));
        var bottom = Math.Min(deviceClipBounds.Bottom, (int)MathF.Ceiling(deviceRect.Bottom));

        return right > left && bottom > top
            ? new SKRectI(left, top, right, bottom)
            : SKRectI.Empty;
    }

    /// <summary>
    /// Returns <c>true</c> when the dirty clip rectangle lies strictly inside the flat optical interior
    /// of the rounded box (<c>edgeDist >= bevel + margin</c> at all 4 corners). Because the rounded box
    /// is convex, <c>-sdRoundBox</c> is concave on its interior, so checking the 4 corners guarantees
    /// every pixel inside <paramref name="localClip"/> would take the SkSL flat-interior identity branch
    /// (<c>return uScene.eval(fragCoord)</c>), letting us skip <c>surface.Snapshot</c> and shader dispatch.
    /// </summary>
    internal static bool IsInsideFlatInterior(
        SKRect localClip,
        float width,
        float height,
        float[] radii,
        float effectiveBevel)
    {
        if (localClip.IsEmpty)
            return true;

        var halfW = width * 0.5f;
        var halfH = height * 0.5f;
        var threshold = effectiveBevel + 1.0f;

        return -SdRoundBox(localClip.Left - halfW, localClip.Top - halfH, halfW, halfH, radii) >= threshold &&
               -SdRoundBox(localClip.Right - halfW, localClip.Top - halfH, halfW, halfH, radii) >= threshold &&
               -SdRoundBox(localClip.Right - halfW, localClip.Bottom - halfH, halfW, halfH, radii) >= threshold &&
               -SdRoundBox(localClip.Left - halfW, localClip.Bottom - halfH, halfW, halfH, radii) >= threshold;
    }

    private static float SdRoundBox(float px, float py, float bx, float by, float[] radii)
    {
        var rad = py < 0f
            ? (px < 0f ? radii[0] : radii[1])
            : (px < 0f ? radii[3] : radii[2]);
        var qx = MathF.Abs(px) - bx + rad;
        var qy = MathF.Abs(py) - by + rad;
        var outX = MathF.Max(qx, 0f);
        var outY = MathF.Max(qy, 0f);
        return MathF.Min(MathF.Max(qx, qy), 0f) + MathF.Sqrt(outX * outX + outY * outY) - rad;
    }

    private sealed class LiquidGlassDrawOp : ICustomDrawOperation
    {
        private static readonly SKRuntimeEffect? ShaderEffect = CompileShader(rimOnly: false);
        private static readonly SKRuntimeEffect? RimEffect = CompileShader(rimOnly: true);
        private static readonly SKSamplingOptions LinearSampling = new(SKFilterMode.Linear, SKMipmapMode.None);

        [ThreadStatic] private static float[]? t_radii;
        [ThreadStatic] private static SKPoint[]? t_skRadii;

        private readonly Rect _bounds;
        private readonly CornerRadius _corners;
        private readonly float _bevelWidth;
        private readonly float _refraction;
        private readonly float _dispersion;
        private readonly float _specular;
        private readonly bool _isDark;
        private readonly bool _rimOnly;

        // Only immutable lens parameters and clips survive a replay. The scene
        // and its device transform are always sampled from the current frame.
        private SKRuntimeEffectUniforms? _uniforms;
        private SKRoundRect? _outerClip;
        private SKRoundRect? _innerClip;
        private float _preparedBevel;

        public Rect Bounds => _bounds;

        public LiquidGlassDrawOp(
            Rect bounds,
            CornerRadius corners,
            float bevelWidth,
            float refraction,
            float dispersion,
            float specular,
            bool isDark,
            bool rimOnly)
        {
            _bounds = bounds;
            _corners = corners;
            _bevelWidth = bevelWidth;
            _refraction = refraction;
            _dispersion = dispersion;
            _specular = specular;
            _isDark = isDark;
            _rimOnly = rimOnly;
        }

        public bool HitTest(Point p) => false;

        public bool Equals(ICustomDrawOperation? other) =>
            other is LiquidGlassDrawOp op &&
            _bounds == op._bounds &&
            _corners == op._corners &&
            MathF.Abs(_bevelWidth - op._bevelWidth) < 0.01f &&
            MathF.Abs(_refraction - op._refraction) < 0.01f &&
            MathF.Abs(_dispersion - op._dispersion) < 0.01f &&
            MathF.Abs(_specular - op._specular) < 0.01f &&
            _isDark == op._isDark &&
            _rimOnly == op._rimOnly;

        public void Dispose() => ReleaseLens();

        private void ReleaseLens()
        {
            _uniforms?.Dispose();
            _outerClip?.Dispose();
            _innerClip?.Dispose();
            _uniforms = null;
            _outerClip = _innerClip = null;
        }

        public void Render(ImmediateDrawingContext context)
        {
            var effect = _rimOnly ? RimEffect : ShaderEffect;
            if (effect is null)
                return;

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
            var minSide = MathF.Min(w, h);
            var effectiveBevel = MathF.Min(_bevelWidth, minSide * 0.45f);

            // Clamp bevel on CPU software fallback to stay responsive on high-DPI displays
            if (lease.GrContext is null)
                effectiveBevel = MathF.Min(effectiveBevel, 10f);

            float ClampR(double r) => Math.Clamp((float)r, 0f, minSide * 0.5f);
            var radii = t_radii ??= new float[4];
            radii[0] = ClampR(_corners.TopLeft);
            radii[1] = ClampR(_corners.TopRight);
            radii[2] = ClampR(_corners.BottomRight);
            radii[3] = ClampR(_corners.BottomLeft);

            var localRect = SKRect.Create(w, h);
            // Intersect with DeviceClipBounds so partial dirty-rect redraws never snapshot stale
            // previous-frame foreground/refraction pixels outside the freshly cleared clip region.
            var deviceRect = totalMatrix.MapRect(localRect);
            var region = ComputeSnapshotRegion(deviceRect, canvas.DeviceClipBounds);
            if (region.IsEmpty)
                return;

            // Partial dirty-rect updates strictly inside the flat optical interior (e.g. a ticking
            // progress bar or scrolling label inside a glass toolbar) don't touch the refractive bezel.
            var localClip = deviceToLocal.MapRect(new SKRect(region.Left, region.Top, region.Right, region.Bottom));
            if (IsInsideFlatInterior(localClip, w, h, radii, effectiveBevel))
                return;

            // A change of rendering backend can change the effective bevel.
            if (_uniforms is null || _preparedBevel != effectiveBevel)
                PrepareLens(effect, localRect, radii, effectiveBevel);

            using var lensShader = _rimOnly
                ? effect.ToShader(_uniforms!)
                : CreateRefractionShader(effect, _uniforms!, surface, region, deviceToLocal);
            if (lensShader is null)
                return;

            using var paint = new SKPaint
            {
                IsAntialias = true,
                Shader = lensShader,
                Color = SKColors.White.WithAlpha((byte)Math.Clamp(lease.CurrentOpacity * 255.0, 0, 255)),
            };

            canvas.Save();
            canvas.ClipRoundRect(_outerClip!, SKClipOperation.Intersect, antialias: true);
            if (_innerClip is not null)
                canvas.ClipRoundRect(_innerClip, SKClipOperation.Difference, antialias: false);
            canvas.DrawRect(localRect, paint);
            canvas.Restore();
        }

        private void PrepareLens(SKRuntimeEffect effect, SKRect localRect, float[] radii, float effectiveBevel)
        {
            ReleaseLens();
            var w = localRect.Width;
            var h = localRect.Height;
            _preparedBevel = effectiveBevel;
            _uniforms = new SKRuntimeEffectUniforms(effect)
            {
                ["uHalfSize"] = new SKPoint(w * 0.5f, h * 0.5f),
                ["uRadii"] = radii,
                ["uBevel"] = effectiveBevel,
                ["uSpecular"] = _specular,
                ["uDark"] = _isDark ? 1.0f : 0.0f,
            };
            if (!_rimOnly)
            {
                _uniforms["uRefraction"] = _refraction;
                _uniforms["uDispersion"] = _dispersion;
            }

            var skRadii = t_skRadii ??= new SKPoint[4];
            for (var i = 0; i < skRadii.Length; i++)
                skRadii[i] = new SKPoint(radii[i], radii[i]);
            _outerClip = new SKRoundRect();
            _outerClip.SetRectRadii(localRect, skRadii);

            // Exclude only the flat interior. Keep the antialiasing margin.
            var inset = effectiveBevel + 1.0f;
            if (w > inset * 2.0f + 2.0f && h > inset * 2.0f + 2.0f)
            {
                var innerRect = new SKRect(inset, inset, w - inset, h - inset);
                // The outer round rect already owns its radii. Reuse this thread's scratch array.
                for (var i = 0; i < skRadii.Length; i++)
                {
                    var r = MathF.Max(0f, radii[i] - inset);
                    skRadii[i] = new SKPoint(r, r);
                }
                _innerClip = new SKRoundRect();
                _innerClip.SetRectRadii(innerRect, skRadii);
            }
        }

        private static SKShader? CreateRefractionShader(SKRuntimeEffect effect, SKRuntimeEffectUniforms uniforms,
            SKSurface surface, SKRectI region, SKMatrix deviceToLocal)
        {
            using var snapshot = surface.Snapshot(region);
            if (snapshot is null)
                return null;

            var snapshotToLocal = deviceToLocal.PreConcat(SKMatrix.CreateTranslation(region.Left, region.Top));
            using var sceneShader = snapshot.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, LinearSampling, snapshotToLocal);
            using var children = new SKRuntimeEffectChildren(effect) { ["uScene"] = sceneShader };
            return effect.ToShader(uniforms, children);
        }

        private static SKRuntimeEffect? CompileShader(bool rimOnly)
        {
            // The rim-only variant has no scene input. It composites the same directional
            // Fresnel highlight over the native blurred backdrop without any texture reads.
            const string sceneInputs = """
                uniform shader uScene;
                uniform float uRefraction;
                uniform float uDispersion;
                """;
            const string refract = """
                float2 normP = p / max(uHalfSize, float2(1.0));
                float cornerBoost = 1.0 + 0.28 * abs(normP.x * normP.y);
                float bendMag = uBevel * domeSlope * uRefraction * 1.45 * cornerBoost;
                float2 refractedPos = fragCoord - n * bendMag;

                // Subtle RGB chromatic dispersion along the refraction normal
                float dispMag = uBevel * domeSlope * uDispersion * 0.26 * cornerBoost;
                half4 cG = uScene.eval(refractedPos);
                half4 cR = uScene.eval(refractedPos - n * dispMag);
                half4 cB = uScene.eval(refractedPos + n * dispMag);
                half3 rgb = half3(cR.r, cG.g, cB.b);
                half alpha = max(cG.a, max(cR.a, cB.a));
                half3 outRgb = clamp(rgb * (1.0 - innerShade) + half3(highlight), half3(0.0), half3(1.0));
                return half4(outRgb, max(alpha, half(clamp(highlight, 0.0, 1.0))));
                """;
            const string rim = "return half4(half3(highlight), half(clamp(highlight + innerShade, 0.0, 1.0)));";
            var sksl = $$"""
                {{(rimOnly ? "" : sceneInputs)}}
                uniform float2 uHalfSize;
                uniform float4 uRadii;
                uniform float uBevel;
                uniform float uSpecular;
                uniform float uDark;

                half4 main(float2 fragCoord) {
                    // Share the rounded-box distance terms with its analytical gradient.
                    float2 p = fragCoord - uHalfSize;
                    float rad = p.y < 0.0 ? (p.x < 0.0 ? uRadii.x : uRadii.y) : (p.x < 0.0 ? uRadii.w : uRadii.z);
                    float2 q = abs(p) - uHalfSize + rad;
                    float2 outside = max(q, 0.0);
                    float len = length(outside);
                    float sdf = min(max(q.x, q.y), 0.0) + len - rad;
                    float edgeDist = max(0.0, -sdf);

                    // Flat optical interior: sample directly with subtle glass clarity
                    if (edgeDist >= uBevel) {
                        return {{(rimOnly ? "half4(0.0)" : "uScene.eval(fragCoord)")}};
                    }

                    float2 grad = len > 0.0001
                        ? outside / len
                        : (q.x > q.y ? float2(1.0, 0.0) : float2(0.0, 1.0));
                    float2 n = grad * sign(p);
                    float u = clamp(edgeDist / max(uBevel, 0.001), 0.0, 1.0);

                    // Convex glass bezel curvature (steep at lip, smoothly tangent to flat interior)
                    float invU = 1.0 - u;
                    float domeSlope = invU * invU * (0.75 + 0.25 * invU);

                    // Fresnel-style directional specular catchlight along the glass lip
                    float2 keyLight = normalize(float2(-0.55, -0.835));
                    float facing = dot(n, keyLight);
                    float lipMask = 1.0 - smoothstep(0.0, max(1.3, uBevel * 0.16), edgeDist);
                    float rimGlow = pow(max(facing, 0.0), 1.6);
                    float backBounce = pow(max(-facing, 0.0), 2.2);

                    // Dark-mode Liquid Glass uses a restrained smoky catchlight (Weber contrast is much
                    // higher on dark surfaces), while Light mode keeps its crisp sunlit rim.
                    float specBoost = mix(0.75, 0.36, uDark) * uSpecular;
                    float baseLip = mix(0.08, 0.025, uDark);
                    float highlight = (lipMask * (baseLip + 0.44 * rimGlow + 0.16 * backBounce)
                                    + 0.05 * domeSlope * rimGlow) * specBoost;
                    float innerShade = 0.07 * domeSlope * backBounce * uSpecular;

                    {{(rimOnly ? rim : refract)}}
                }
                """;

            var effect = SKRuntimeEffect.CreateShader(sksl, out var error);
            if (effect is null && !string.IsNullOrEmpty(error))
                System.Diagnostics.Debug.WriteLine($"[VelaLiquidGlass] SkSL compile error: {error}");
            return effect;
        }
    }
}

/// <summary>
/// Liquid Glass container combining Avalonia 12.2's native GPU BackdropEffect blur
/// with <see cref="VelaLiquidGlassLens"/> optical SDF refraction, chromatic dispersion, and specular rim.
/// </summary>
[TemplatePart("PART_BackdropHost", typeof(Border))]
public class VelaLiquidGlass : ContentControl, IVelaBackdropCacheOwner
{
    public static readonly StyledProperty<double> BlurRadiusProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, double>(nameof(BlurRadius), 6.0);

    public static readonly StyledProperty<double> BevelWidthProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, double>(nameof(BevelWidth), 16.0);

    public static readonly StyledProperty<double> RefractionProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, double>(nameof(Refraction), 0.8);

    public static readonly StyledProperty<double> DispersionProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, double>(nameof(Dispersion), 0.55);

    public static readonly StyledProperty<double> SpecularProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, double>(nameof(Specular), 0.85);

    public static readonly StyledProperty<bool> EnableRefractionProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, bool>(nameof(EnableRefraction), true);

    public static readonly StyledProperty<IBrush?> GlassTintProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, IBrush?>(nameof(GlassTint));

    public static readonly StyledProperty<BoxShadows> GlassShadowProperty =
        AvaloniaProperty.Register<VelaLiquidGlass, BoxShadows>(nameof(GlassShadow));

    public double BlurRadius { get => GetValue(BlurRadiusProperty); set => SetValue(BlurRadiusProperty, value); }
    public double BevelWidth { get => GetValue(BevelWidthProperty); set => SetValue(BevelWidthProperty, value); }
    public double Refraction { get => GetValue(RefractionProperty); set => SetValue(RefractionProperty, value); }
    public double Dispersion { get => GetValue(DispersionProperty); set => SetValue(DispersionProperty, value); }
    public double Specular { get => GetValue(SpecularProperty); set => SetValue(SpecularProperty, value); }
    public bool EnableRefraction { get => GetValue(EnableRefractionProperty); set => SetValue(EnableRefractionProperty, value); }
    public IBrush? GlassTint { get => GetValue(GlassTintProperty); set => SetValue(GlassTintProperty, value); }
    public BoxShadows GlassShadow { get => GetValue(GlassShadowProperty); set => SetValue(GlassShadowProperty, value); }

    protected override Type StyleKeyOverride => typeof(VelaLiquidGlass);

    private Border? _backdropHost;
    private bool _backdropSuspended;
    private IDisposable? _suspension;
    private bool _renderSuspended;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BlurRadiusProperty || change.Property == IsVisibleProperty ||
            (change.Property == OpacityProperty &&
             (change.GetOldValue<double>() > VelaLiquidGlassLens.MinOpacity) != (Opacity > VelaLiquidGlassLens.MinOpacity)))
            SyncBlurEffect();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _backdropHost = e.NameScope.Find<Border>("PART_BackdropHost");
        SyncBlurEffect();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _suspension?.Dispose();
        _suspension = VelaTopLevelSuspension.Subscribe(this, OnRenderSuspensionChanged, out _renderSuspended);
        SyncBlurEffect();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _suspension?.Dispose();
        _suspension = null;
        _renderSuspended = false;
        base.OnDetachedFromVisualTree(e);
        VelaBackdropCacheHelper.Release(_backdropHost);
    }

    private void OnRenderSuspensionChanged(bool suspended)
    {
        _renderSuspended = suspended;
        SyncBlurEffect();
    }

    void IVelaBackdropCacheOwner.SuspendBackdropCache()
    {
        _backdropSuspended = true;
        VelaBackdropCacheHelper.Release(_backdropHost);
    }

    void IVelaBackdropCacheOwner.ResumeBackdropCache()
    {
        _backdropSuspended = false;
        SyncBlurEffect();
    }

    private void SyncBlurEffect()
    {
        if (_backdropHost is null) return;
        var opaque = Opacity > VelaLiquidGlassLens.MinOpacity;
        if (_backdropHost.IsVisible != opaque)
            _backdropHost.IsVisible = opaque;
        var enabled = opaque && IsVisible && !_backdropSuspended && !_renderSuspended && VisualRoot is not null && BlurRadius > 0.1;
        VelaBackdropCacheHelper.ApplyBlur(_backdropHost, enabled, BlurRadius);
    }
}
