using Avalonia;
using Avalonia.Controls;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Registers Skia-backed optical glass surfaces (<see cref="VelaLiquidGlass"/>, <see cref="VelaGlassCard"/>,
/// <see cref="VelaLiquidGlassLens"/>, and <see cref="VelaShaderBackground"/>) into <see cref="VelaSurfaceRegistry"/>.
/// </summary>
public sealed class VelaGlassSurfaceProvider : IVelaSurfaceProvider
{
    public static VelaGlassSurfaceProvider Instance { get; } = new();

    private VelaGlassSurfaceProvider()
    {
    }

    public static void EnsureRegistered() => VelaSurfaceRegistry.Register(Instance);

    public bool CanCreateSurface(VelaSurfaceMaterial material)
        => material is VelaSurfaceMaterial.GlassCard or VelaSurfaceMaterial.LiquidGlass;

    public Control? CreateSurface(VelaSurfaceRequest request, Control? content)
    {
        if (request.Material == VelaSurfaceMaterial.GlassCard)
        {
            var card = new VelaGlassCard
            {
                CornerRadius = request.CornerRadius,
                Padding = request.Padding,
                BlurRadius = request.BlurRadius,
                BlurBackground = true,
                TintLevel = request.TintLevel,
                RimThickness = request.RimThickness,
                Content = content,
            };
            if (!string.IsNullOrEmpty(request.ShadowResourceKey))
                card[!VelaGlassCard.CardShadowProperty] = VelaResourceBinding.Create(request.ShadowResourceKey);
            else
                card.CardShadow = default;
            if (request.MinWidth.HasValue) card.MinWidth = request.MinWidth.Value;
            if (request.MaxWidth.HasValue) card.MaxWidth = request.MaxWidth.Value;
            return card;
        }

        if (request.Material == VelaSurfaceMaterial.LiquidGlass)
        {
            var glass = new VelaLiquidGlass
            {
                CornerRadius = request.CornerRadius,
                Padding = request.Padding,
                BlurRadius = request.BlurRadius,
                BevelWidth = request.BevelWidth,
                Refraction = request.Refraction,
                Dispersion = request.Dispersion,
                Specular = request.Specular,
                Content = content,
            };
            if (!string.IsNullOrEmpty(request.ShadowResourceKey))
                glass[!VelaLiquidGlass.GlassShadowProperty] = VelaResourceBinding.Create(request.ShadowResourceKey);
            else
                glass.GlassShadow = default;
            if (request.MinWidth.HasValue) glass.MinWidth = request.MinWidth.Value;
            if (request.MaxWidth.HasValue) glass.MaxWidth = request.MaxWidth.Value;
            return glass;
        }

        return null;
    }

    public Control CreateLens(VelaLensRequest request)
    {
        return new VelaLiquidGlassLens
        {
            CornerRadius = request.CornerRadius,
            BevelWidth = request.BevelWidth,
            Refraction = request.Refraction,
            Dispersion = request.Dispersion,
            IsHitTestVisible = false,
            IsVisible = false,
        };
    }

    public Control CreateShaderBackground(VelaShaderBackgroundRequest request)
    {
        var shader = new VelaShaderBackground
        {
            IsHitTestVisible = false,
        };
        shader[!VelaShaderBackground.PresetProperty] = request.Host[!request.PresetProperty];
        shader[!VelaShaderBackground.ShaderCodeProperty] = request.Host[!request.ShaderCodeProperty];
        shader[!VelaShaderBackground.ShaderFileProperty] = request.Host[!request.ShaderFileProperty];
        shader[!VelaShaderBackground.IsAnimatedProperty] = request.Host[!request.IsAnimatedProperty];
        shader[!VelaShaderBackground.IntensityProperty] = request.Host[!request.IntensityProperty];
        shader[!VelaShaderBackground.SpeedProperty] = request.Host[!request.SpeedProperty];
        shader[!VelaShaderBackground.TransitionDurationProperty] = request.Host[!request.TransitionDurationProperty];
        shader[!VelaShaderBackground.ForceSoftwareRenderingProperty] = request.Host[!request.ForceSoftwareRenderingProperty];
        shader[!Visual.OpacityProperty] = request.Host[!request.OpacityProperty];
        return shader;
    }

    public Control CreateProgressiveBlur(VelaProgressiveBlurRequest request)
    {
        var blur = new VelaProgressiveBlur
        {
            Edge = request.Edge,
            BlurRadius = request.BlurRadius,
            FeatherStart = request.FeatherStart,
            IsHitTestVisible = false,
        };
        if (!string.IsNullOrEmpty(request.TintBrushResourceKey))
            blur[!VelaProgressiveBlur.TintBrushProperty] = VelaResourceBinding.Create(request.TintBrushResourceKey);
        return blur;
    }
}
