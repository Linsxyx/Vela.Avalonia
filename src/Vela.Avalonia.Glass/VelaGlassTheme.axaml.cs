using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Vela.Avalonia.Controls;

namespace Vela.Avalonia.Glass;

/// <summary>
/// Theme entry point for <c>Vela.Avalonia.Glass</c> (LiquidGlass, GlassCard, GlassMenu, SkSL shaders).
/// Loading this theme automatically registers <see cref="VelaGlassSurfaceProvider"/> with
/// <see cref="Vela.Avalonia.Primitives.VelaSurfaceRegistry"/> so core overlay controls can render optical glass.
/// </summary>
public class VelaGlassTheme : Styles
{
    static VelaGlassTheme()
    {
        VelaGlassSurfaceProvider.EnsureRegistered();
    }

    public VelaGlassTheme(IServiceProvider? sp = null)
    {
        VelaGlassSurfaceProvider.EnsureRegistered();
        AvaloniaXamlLoader.Load(sp, this);
    }
}
