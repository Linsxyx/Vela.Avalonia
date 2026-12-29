using Avalonia;
using Avalonia.Controls;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Parameters describing an elevated or optical surface container requested by a host control.
/// </summary>
public sealed record VelaSurfaceRequest
{
    public required VelaSurfaceMaterial Material { get; init; }
    public CornerRadius CornerRadius { get; init; } = new(16);
    public Thickness Padding { get; init; }
    public double BlurRadius { get; init; } = 14.0;
    public double BevelWidth { get; init; } = 18.0;
    public double Refraction { get; init; } = 0.85;
    public double Dispersion { get; init; } = 0.65;
    public double Specular { get; init; } = 0.85;
    public VelaGlassTintLevel TintLevel { get; init; } = VelaGlassTintLevel.HighContrast;
    public Thickness RimThickness { get; init; } = new(1.2);
    public string? ShadowResourceKey { get; init; } = "VelaShadowFloating";
    public double? MinWidth { get; init; }
    public double? MaxWidth { get; init; }
}

/// <summary>
/// Parameters describing an optical SDF lens overlay (used by DockBar and similar chrome).
/// </summary>
public sealed record VelaLensRequest
{
    public CornerRadius CornerRadius { get; init; } = new(999);
    public double BevelWidth { get; init; } = 14.0;
    public double Refraction { get; init; } = 0.72;
    public double Dispersion { get; init; } = 0.52;
}

/// <summary>
/// Parameters describing a live-bound SkSL shader background attached to a host control (e.g. VelaWindow).
/// </summary>
public sealed record VelaShaderBackgroundRequest
{
    public required AvaloniaObject Host { get; init; }
    public required AvaloniaProperty PresetProperty { get; init; }
    public required AvaloniaProperty ShaderCodeProperty { get; init; }
    public required AvaloniaProperty ShaderFileProperty { get; init; }
    public required AvaloniaProperty IsAnimatedProperty { get; init; }
    public required AvaloniaProperty IntensityProperty { get; init; }
    public required AvaloniaProperty SpeedProperty { get; init; }
    public required AvaloniaProperty TransitionDurationProperty { get; init; }
    public required AvaloniaProperty ForceSoftwareRenderingProperty { get; init; }
    public required AvaloniaProperty OpacityProperty { get; init; }
}

public enum VelaProgressiveBlurEdge
{
    Top,
    Bottom,
}

/// <summary>
/// Parameters describing a borderless progressive-blur scroll edge surface whose blur
/// feathers smoothly from full intensity at the anchored edge to clear at the opposite edge.
/// </summary>
public sealed record VelaProgressiveBlurRequest
{
    public VelaProgressiveBlurEdge Edge { get; init; } = VelaProgressiveBlurEdge.Top;
    public double BlurRadius { get; init; } = 16.0;
    public double FeatherStart { get; init; } = 0.56;
    public string? TintBrushResourceKey { get; init; }
}

/// <summary>
/// Extension point implemented by optional surface packages (such as <c>Vela.Avalonia.Glass</c>)
/// to supply optical glass containers, SDF lens overlays, and SkSL shader backgrounds without
/// introducing compile-time Skia dependencies into the core <c>Vela.Avalonia</c> assembly.
/// </summary>
public interface IVelaSurfaceProvider
{
    bool CanCreateSurface(VelaSurfaceMaterial material);

    Control? CreateSurface(VelaSurfaceRequest request, Control? content);

    Control? CreateLens(VelaLensRequest request) => null;

    Control? CreateShaderBackground(VelaShaderBackgroundRequest request) => null;

    Control? CreateProgressiveBlur(VelaProgressiveBlurRequest request) => null;
}
