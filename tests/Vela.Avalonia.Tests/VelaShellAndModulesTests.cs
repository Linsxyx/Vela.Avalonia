using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using SkiaSharp;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Data;
using Vela.Avalonia.Glass;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.Tests;

public class VelaShellAndModulesTests
{
    private sealed class DummyCommand : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { }
    }

    private static bool HasResourceKey(IResourceDictionary dict, object key)
    {
        if (dict is ResourceDictionary rd && rd.ContainsKey(key))
            return true;

        foreach (var merged in dict.MergedDictionaries)
        {
            if (merged is IResourceDictionary child && HasResourceKey(child, key))
                return true;
        }

        return false;
    }

    [Fact]
    public void VelaTheme_ProvidesStandaloneNativeAndCoreThemes_WithoutDataOrGlass()
    {
        var theme = new VelaTheme { Accent = VelaAccent.Blue };

        Assert.True(HasResourceKey(theme.Resources, typeof(Button)));
        Assert.True(HasResourceKey(theme.Resources, typeof(TextBox)));
        Assert.True(HasResourceKey(theme.Resources, typeof(CheckBox)));
        Assert.True(HasResourceKey(theme.Resources, typeof(ToggleSwitch)));
        Assert.True(HasResourceKey(theme.Resources, typeof(ComboBox)));
        Assert.True(HasResourceKey(theme.Resources, typeof(ListBox)));
        Assert.True(HasResourceKey(theme.Resources, typeof(TabControl)));
        Assert.True(HasResourceKey(theme.Resources, typeof(VelaWindow)));
        Assert.True(HasResourceKey(theme.Resources, typeof(VelaStatusBar)));
        Assert.True(HasResourceKey(theme.Resources, typeof(VelaToolBar)));
        Assert.True(HasResourceKey(theme.Resources, typeof(VelaMenuBar)));

        // Optional packages are decoupled from core VelaTheme
        Assert.False(HasResourceKey(theme.Resources, typeof(VelaDataGrid)));
        Assert.False(HasResourceKey(theme.Resources, typeof(VelaGlassCard)));
    }

    [Fact]
    public void OptionalPackageThemes_LoadDataAndGlassControlThemesIndependently()
    {
        var dataTheme = new VelaDataTheme();
        Assert.True(HasResourceKey(dataTheme.Resources, typeof(VelaDataGrid)));
        Assert.True(HasResourceKey(dataTheme.Resources, typeof(VelaTreeView)));
        Assert.True(HasResourceKey(dataTheme.Resources, typeof(VelaTreeTable)));
        Assert.True(HasResourceKey(dataTheme.Resources, typeof(VelaDragList)));

        var glassTheme = new VelaGlassTheme();
        Assert.True(HasResourceKey(glassTheme.Resources, typeof(VelaLiquidGlass)));
        Assert.True(HasResourceKey(glassTheme.Resources, typeof(VelaGlassCard)));
        Assert.True(HasResourceKey(glassTheme.Resources, typeof(VelaGlassMenu)));
    }

    [Fact]
    public void VelaNavigationView_TracksBottomBarAndBackgroundState()
    {
        var nav = new VelaNavigationView();
        Assert.False(nav.EffectiveBottomBarVisible);
        Assert.DoesNotContain(":has-background-content", nav.Classes);

        nav.BottomBarLeftContent = "Ready";
        Assert.True(nav.EffectiveBottomBarVisible);

        nav.IsBottomBarVisible = false;
        Assert.False(nav.EffectiveBottomBarVisible);

        nav.IsBottomBarVisible = true;
        nav.BottomBarLeftContent = null;
        nav.BottomBarContent = new VelaStatusBar();
        Assert.True(nav.EffectiveBottomBarVisible);

        nav.BackgroundContent = new VelaBackgroundLayer();
        Assert.Contains(":has-background-content", nav.Classes);

        nav.ShowTopBarDivider = false;
        nav.ShowBottomBarDivider = false;
        Assert.Contains(":no-topbar-divider", nav.Classes);
        Assert.Contains(":no-bottombar-divider", nav.Classes);
    }

    [Fact]
    public void VelaStatusBarItem_SyncsInteractiveAndTonePseudoClasses()
    {
        var item = new VelaStatusBarItem { Text = "Connected", ShowIndicatorDot = true, Tone = VelaStatusTone.Success };
        Assert.DoesNotContain(":interactive", item.Classes);
        Assert.Contains(":has-dot", item.Classes);
        Assert.Contains(":success", item.Classes);

        item.Command = new DummyCommand();
        Assert.Contains(":interactive", item.Classes);

        item.Tone = VelaStatusTone.Warning;
        Assert.DoesNotContain(":success", item.Classes);
        Assert.Contains(":warning", item.Classes);
    }

    [Fact]
    public void VelaToolBar_PropagatesOrientationAndCompactStateToChildren()
    {
        var toolbar = new VelaToolBar();
        var btn = new VelaToolBarButton { Label = "Save" };
        var toggle = new VelaToolBarToggleButton { Label = "Grid" };
        var sep = new VelaToolBarSeparator();

        toolbar.Items.Add(btn);
        toolbar.Items.Add(sep);
        toolbar.TrailingItems.Add(toggle);

        toolbar.Orientation = Orientation.Vertical;
        toolbar.IsCompact = true;

        Assert.Equal(Orientation.Vertical, sep.Orientation);
        Assert.True(btn.IsCompact);
        Assert.True(toggle.IsCompact);
        Assert.Contains(":vertical", toolbar.Classes);
        Assert.Contains(":compact", toolbar.Classes);
    }

    [Fact]
    public void VelaMenuBar_SwitchesActiveItemExclusively_AndClosesAll()
    {
        var bar = new VelaMenuBar();
        var file = new VelaMenuBarItem { Header = "File" };
        var edit = new VelaMenuBarItem { Header = "Edit" };
        bar.Items.Add(file);
        bar.Items.Add(edit);

        bar.OpenItem(file);
        Assert.Same(file, bar.ActiveItem);
        Assert.True(file.IsOpen);
        Assert.False(edit.IsOpen);

        bar.OpenItem(edit);
        Assert.Same(edit, bar.ActiveItem);
        Assert.False(file.IsOpen);
        Assert.True(edit.IsOpen);

        bar.CloseAll();
        Assert.Null(bar.ActiveItem);
        Assert.False(file.IsOpen);
        Assert.False(edit.IsOpen);
    }

    [Fact]
    public void VelaShaderBackground_AndBackgroundLayer_HavePerformanceFriendlyDefaults()
    {
        var shader = new VelaShaderBackground();
        Assert.Equal(30.0, shader.MaxFrameRate);
        Assert.True(shader.PauseWhenWindowInactive);
        Assert.False(shader.IsHitTestVisible);

        var layer = new VelaBackgroundLayer();
        Assert.Equal(Stretch.UniformToFill, layer.Stretch);
        Assert.Equal(0.0, layer.OverlayOpacity);
        Assert.False(layer.IsHitTestVisible);
    }

    [Fact]
    public void VelaLiquidGlassLens_ClampsSnapshotRegionToDeviceClipBounds()
    {
        var fullDeviceRect = new SKRect(40, 448, 360, 516);

        // Full window redraw: keeps complete control bounds
        var fullClip = new SKRectI(0, 0, 2000, 1400);
        Assert.Equal(new SKRectI(40, 448, 360, 516), VelaLiquidGlassLens.ComputeSnapshotRegion(fullDeviceRect, fullClip));

        // Partial dirty-rect redraw overlapping only the right endcap: never reads stale pixels left of clip.Left
        var partialClip = new SKRectI(326, 400, 700, 600);
        Assert.Equal(new SKRectI(326, 448, 360, 516), VelaLiquidGlassLens.ComputeSnapshotRegion(fullDeviceRect, partialClip));

        // Disjoint dirty-rect: returns empty
        var disjointClip = new SKRectI(400, 400, 700, 600);
        Assert.True(VelaLiquidGlassLens.ComputeSnapshotRegion(fullDeviceRect, disjointClip).IsEmpty);
    }

    [Fact]
    public void VelaShaderEffect_CompilesCachesAndInjectsStandardUniforms()
    {
        Assert.NotNull(VelaShaderEffect.BuiltInAmbient);

        const string customSksl = """
            half4 main(float2 fragCoord) {
                float2 uv = fragCoord / max(iResolution, float2(1.0));
                return half4(uv.x, uv.y, 0.5, iAlpha);
            }
            """;

        var first = VelaShaderEffect.FromString(customSksl);
        var second = VelaShaderEffect.FromString(customSksl);
        Assert.Same(first, second);

        var preparedWithExisting = VelaShaderEffect.PrepareSourceWithStandardUniforms(
            "uniform float iTime;\nhalf4 main(float2 p) { return half4(1.0); }");
        Assert.Equal(1, preparedWithExisting.Split("uniform float iTime;").Length - 1);

        Assert.False(VelaShaderEffect.TryFromString("invalid sksl {{{", out var invalidEffect, out var error));
        Assert.Null(invalidEffect);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void VelaShaderBackground_ResolveEffect_PrioritizesCustomCodeAndFallsBack()
    {
        var shader = new VelaShaderBackground();
        Assert.Equal(0.65, shader.TransitionDuration);
        Assert.False(shader.ForceSoftwareRendering);
        Assert.Same(VelaShaderEffect.BuiltInAmbient, shader.ResolveEffect());

        const string customCode = "half4 main(float2 p) { return half4(iBase, iAlpha); }";
        shader.ShaderCode = customCode;
        var resolvedCustom = shader.ResolveEffect();
        Assert.NotNull(resolvedCustom);
        Assert.NotSame(VelaShaderEffect.BuiltInAmbient, resolvedCustom);

        shader.ShaderCode = "not valid sksl";
        Assert.Same(VelaShaderEffect.BuiltInAmbient, shader.ResolveEffect());
    }

    [Fact]
    public void VelaWindow_MaterialBackground_AndChromeStates_ResolveCorrectly()
    {
        // Verify registered AvaloniaProperty metadata defaults without requiring a native windowing backend
        Assert.Equal(VelaWindowMaterial.Solid, VelaWindow.BackgroundMaterialProperty.GetDefaultValue(typeof(VelaWindow)));
        Assert.Equal(VelaShaderBackgroundPreset.Mesh, VelaWindow.BackgroundPresetProperty.GetDefaultValue(typeof(VelaWindow)));
        Assert.False(VelaWindow.BackgroundAnimatedProperty.GetDefaultValue(typeof(VelaWindow)));
        Assert.True(VelaWindow.ShowTitleBarBackgroundProperty.GetDefaultValue(typeof(VelaWindow)));
        Assert.Equal(VelaWindowChromeMode.Auto, VelaWindow.WindowChromeModeProperty.GetDefaultValue(typeof(VelaWindow)));
        Assert.Equal(VelaTitleBarVisibilityMode.AutoHidden, VelaWindow.TitleBarVisibilityOnFullScreenProperty.GetDefaultValue(typeof(VelaWindow)));

        // Transparency level fallback chains
        Assert.Equal([WindowTransparencyLevel.None], VelaWindow.ResolveTransparencyLevels(VelaWindowMaterial.Solid));
        Assert.Equal([WindowTransparencyLevel.None], VelaWindow.ResolveTransparencyLevels(VelaWindowMaterial.Shader));
        Assert.Equal(WindowTransparencyLevel.Mica, VelaWindow.ResolveTransparencyLevels(VelaWindowMaterial.Mica)[0]);
        Assert.Equal(WindowTransparencyLevel.AcrylicBlur, VelaWindow.ResolveTransparencyLevels(VelaWindowMaterial.AcrylicBlur)[0]);

        // Root corner radius collapses to 0 when maximized or fullscreen
        var radius = new CornerRadius(14);
        Assert.Equal(radius, VelaWindow.ResolveEffectiveCornerRadius(radius, WindowState.Normal));
        Assert.Equal(new CornerRadius(0), VelaWindow.ResolveEffectiveCornerRadius(radius, WindowState.Maximized));
        Assert.Equal(new CornerRadius(0), VelaWindow.ResolveEffectiveCornerRadius(radius, WindowState.FullScreen));

        // Fullscreen title bar visibility modes
        Assert.True(VelaWindow.ResolveEffectiveTitleBarVisible(true, true, WindowState.Normal, VelaTitleBarVisibilityMode.AutoHidden, false));
        Assert.False(VelaWindow.ResolveEffectiveTitleBarVisible(false, true, WindowState.Normal, VelaTitleBarVisibilityMode.Visible, true));
        Assert.False(VelaWindow.ResolveEffectiveTitleBarVisible(true, true, WindowState.FullScreen, VelaTitleBarVisibilityMode.AutoHidden, false));
        Assert.True(VelaWindow.ResolveEffectiveTitleBarVisible(true, true, WindowState.FullScreen, VelaTitleBarVisibilityMode.AutoHidden, true));
        Assert.True(VelaWindow.ResolveEffectiveTitleBarVisible(true, false, WindowState.FullScreen, VelaTitleBarVisibilityMode.Visible, false));
        Assert.False(VelaWindow.ResolveEffectiveTitleBarVisible(true, true, WindowState.FullScreen, VelaTitleBarVisibilityMode.Hidden, true));

        // Cross-platform caption button visibility
        Assert.False(VelaWindow.ResolveCustomCaptionButtonsVisible(true, VelaWindowChromeMode.Auto, isMacOs: true));
        Assert.True(VelaWindow.ResolveCustomCaptionButtonsVisible(true, VelaWindowChromeMode.Auto, isMacOs: false));
        Assert.True(VelaWindow.ResolveCustomCaptionButtonsVisible(true, VelaWindowChromeMode.Windows, isMacOs: true));
        Assert.False(VelaWindow.ResolveCustomCaptionButtonsVisible(false, VelaWindowChromeMode.Windows, isMacOs: false));
    }
}
