using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia;

/// <summary>
/// Standalone theme entry point for <c>Vela.Avalonia</c>.
/// Add <c>&lt;vela:VelaTheme Accent="Violet" /&gt;</c> directly inside <c>Application.Styles</c>
/// without requiring <c>FluentTheme</c>. Optional package themes (<c>VelaDataTheme</c>,
/// <c>VelaGlassTheme</c>) can be appended after <c>VelaTheme</c> as needed.
/// </summary>
public class VelaTheme : Styles
{
    public static readonly StyledProperty<VelaAccent> AccentProperty =
        AvaloniaProperty.Register<VelaTheme, VelaAccent>(nameof(Accent), VelaAccent.Neutral);

    public static readonly StyledProperty<VelaSurfaceProfile> SurfaceProfileProperty =
        AvaloniaProperty.Register<VelaTheme, VelaSurfaceProfile>(nameof(SurfaceProfile), VelaSurfaceProfile.Opaque);

    public static event EventHandler<VelaAccent>? AccentChanged;
    public static event EventHandler<VelaSurfaceProfile>? SurfaceProfileChanged;

    private static readonly object ReducedMotionThemesGate = new();
    private static readonly List<WeakReference<VelaTheme>> LiveThemes = [];

    private readonly ResourceDictionary _lightAccentDict = new();
    private readonly ResourceDictionary _darkAccentDict = new();
    private readonly ResourceDictionary _accentOverlay = new();

    private readonly ResourceDictionary _lightSurfaceDict = new();
    private readonly ResourceDictionary _darkSurfaceDict = new();
    private readonly ResourceDictionary _surfaceOverlay = new();

    public VelaAccent Accent
    {
        get => GetValue(AccentProperty);
        set => SetValue(AccentProperty, value);
    }

    public VelaSurfaceProfile SurfaceProfile
    {
        get => GetValue(SurfaceProfileProperty);
        set => SetValue(SurfaceProfileProperty, value);
    }

    static VelaTheme()
    {
        // Ensure ListBox TemplateApplied class handler and inheritable IsReducedMotion property are registered early.
        _ = VelaListAssist.VariantProperty;
        _ = VelaMotion.IsReducedMotionProperty;
        VelaMotionOptions.ReducedMotionChanged += OnGlobalReducedMotionChanged;

        AccentProperty.Changed.AddClassHandler<VelaTheme>((theme, e) =>
        {
            if (e.NewValue is VelaAccent next)
                theme.ApplyAccent(next);
        });

        SurfaceProfileProperty.Changed.AddClassHandler<VelaTheme>((theme, e) =>
        {
            if (e.NewValue is VelaSurfaceProfile next)
                theme.ApplySurfaceProfile(next);
        });
    }

    public VelaTheme(IServiceProvider? sp = null)
    {
        AvaloniaXamlLoader.Load(sp, this);

        _surfaceOverlay.ThemeDictionaries[ThemeVariant.Light] = _lightSurfaceDict;
        _surfaceOverlay.ThemeDictionaries[ThemeVariant.Dark] = _darkSurfaceDict;
        InitAmbientSurfaceDictionaries(_lightSurfaceDict, _darkSurfaceDict);

        _accentOverlay.ThemeDictionaries[ThemeVariant.Light] = _lightAccentDict;
        _accentOverlay.ThemeDictionaries[ThemeVariant.Dark] = _darkAccentDict;

        InitAccentDictionary(_lightAccentDict, VelaAccentPalettes.Get(Accent, isDark: false));
        InitAccentDictionary(_darkAccentDict, VelaAccentPalettes.Get(Accent, isDark: true));

        if (SurfaceProfile == VelaSurfaceProfile.Ambient)
            Resources.MergedDictionaries.Add(_surfaceOverlay);

        Resources.MergedDictionaries.Add(_accentOverlay);
        Resources["VelaReducedMotion"] = VelaMotionOptions.ReducedMotion;
        RegisterLiveTheme(this);
    }

    private static void RegisterLiveTheme(VelaTheme theme)
    {
        lock (ReducedMotionThemesGate)
        {
            if (LiveThemes.Count >= 16)
            {
                for (var i = LiveThemes.Count - 1; i >= 0; i--)
                {
                    if (!LiveThemes[i].TryGetTarget(out _))
                        LiveThemes.RemoveAt(i);
                }
            }

            LiveThemes.Add(new WeakReference<VelaTheme>(theme));
        }
    }

    private static void OnGlobalReducedMotionChanged(object? sender, EventArgs e)
    {
        var reduced = VelaMotionOptions.ReducedMotion;
        List<VelaTheme> snapshot;
        lock (ReducedMotionThemesGate)
        {
            snapshot = new List<VelaTheme>(LiveThemes.Count);
            for (var i = LiveThemes.Count - 1; i >= 0; i--)
            {
                if (LiveThemes[i].TryGetTarget(out var theme))
                    snapshot.Add(theme);
                else
                    LiveThemes.RemoveAt(i);
            }
        }

        if (snapshot.Count == 0)
            return;

        if (Dispatcher.UIThread.CheckAccess())
        {
            ApplyReducedMotionResource(snapshot, reduced);
        }
        else
        {
            Dispatcher.UIThread.Post(() => ApplyReducedMotionResource(snapshot, reduced), DispatcherPriority.Normal);
        }
    }

    private static void ApplyReducedMotionResource(List<VelaTheme> themes, bool reduced)
    {
        for (var i = 0; i < themes.Count; i++)
            themes[i].Resources["VelaReducedMotion"] = reduced;
    }

    private void ApplySurfaceProfile(VelaSurfaceProfile profile)
    {
        var merged = Resources.MergedDictionaries;
        var existingIndex = merged.IndexOf(_surfaceOverlay);

        if (profile == VelaSurfaceProfile.Ambient)
        {
            if (existingIndex < 0)
            {
                var accentIndex = merged.IndexOf(_accentOverlay);
                if (accentIndex >= 0)
                    merged.Insert(accentIndex, _surfaceOverlay);
                else
                    merged.Add(_surfaceOverlay);
            }
        }
        else if (existingIndex >= 0)
        {
            merged.RemoveAt(existingIndex);
        }

        SurfaceProfileChanged?.Invoke(this, profile);
    }

    private void ApplyAccent(VelaAccent accent)
    {
        // Detach _accentOverlay while batch-updating keys so Avalonia performs a single
        // NotifyHostedResourcesChanged sweep on re-attach.
        var merged = Resources.MergedDictionaries;
        var overlayIndex = merged.IndexOf(_accentOverlay);
        if (overlayIndex >= 0)
            merged.RemoveAt(overlayIndex);

        try
        {
            UpdateAccentDictionary(_lightAccentDict, VelaAccentPalettes.Get(accent, isDark: false));
            UpdateAccentDictionary(_darkAccentDict, VelaAccentPalettes.Get(accent, isDark: true));
        }
        finally
        {
            if (overlayIndex >= 0)
                merged.Add(_accentOverlay);
        }

        AccentChanged?.Invoke(this, accent);
    }

    private static void InitAmbientSurfaceDictionaries(ResourceDictionary light, ResourceDictionary dark)
    {
        // Ambient Light: crisp milky translucent controls + subtle dark mist hovers and hairlines
        SetPair(light, "VelaSurface", Color.Parse("#B3FFFFFF"));
        SetPair(light, "VelaSurfaceRaised", Color.Parse("#F0FFFFFF"));
        SetPair(light, "VelaSurfaceMuted", Color.Parse("#100B0B0B"));
        SetPair(light, "VelaSidebarBackground", Color.Parse("#7AFEFEFE"));
        SetPair(light, "VelaTransparent", Color.Parse("#000B0B0B"));
        SetPair(light, "VelaBorder", Color.Parse("#220F172A"));
        SetPair(light, "VelaBorderSubtle", Color.Parse("#120F172A"));
        SetPair(light, "VelaBorderStrong", Color.Parse("#320F172A"));
        SetPair(light, "VelaControlSurface", Color.Parse("#9EFFFFFF"));
        SetPair(light, "VelaControlHover", Color.Parse("#D6FFFFFF"));
        SetPair(light, "VelaControlSelected", Color.Parse("#EBFFFFFF"));
        SetPair(light, "VelaControlBorder", Color.Parse("#220F172A"));
        SetPair(light, "VelaControlBorderHover", Color.Parse("#320F172A"));
        SetPair(light, "VelaControlTrack", Color.Parse("#220F172A"));
        SetPair(light, "VelaControlTrackHover", Color.Parse("#300F172A"));
        SetPair(light, "VelaControlTrackSurface", Color.Parse("#9EFFFFFF"));
        SetPair(light, "VelaInputSurface", Color.Parse("#9EFFFFFF"));
        SetPair(light, "VelaInputHover", Color.Parse("#D6FFFFFF"));
        SetPair(light, "VelaSkeleton", Color.Parse("#220F172A"));

        // Ambient Dark: luminous white translucent mist controls, tracks, borders, and premultiplied-safe #00FFFFFF rest
        SetPair(dark, "VelaSurface", Color.Parse("#12FFFFFF"));
        SetPair(dark, "VelaSurfaceRaised", Color.Parse("#EB1E1E22"));
        SetPair(dark, "VelaSurfaceMuted", Color.Parse("#18FFFFFF"));
        SetPair(dark, "VelaSidebarBackground", Color.Parse("#10E8E8F2"));
        SetPair(dark, "VelaTransparent", Color.Parse("#00FFFFFF"));
        SetPair(dark, "VelaBorder", Color.Parse("#18FFFFFF"));
        SetPair(dark, "VelaBorderSubtle", Color.Parse("#12FFFFFF"));
        SetPair(dark, "VelaBorderStrong", Color.Parse("#32FFFFFF"));
        SetPair(dark, "VelaControlSurface", Color.Parse("#16FFFFFF"));
        SetPair(dark, "VelaControlHover", Color.Parse("#22FFFFFF"));
        SetPair(dark, "VelaControlSelected", Color.Parse("#26FFFFFF"));
        SetPair(dark, "VelaControlBorder", Color.Parse("#18FFFFFF"));
        SetPair(dark, "VelaControlBorderHover", Color.Parse("#32FFFFFF"));
        SetPair(dark, "VelaControlTrack", Color.Parse("#26FFFFFF"));
        SetPair(dark, "VelaControlTrackHover", Color.Parse("#34FFFFFF"));
        SetPair(dark, "VelaControlTrackSurface", Color.Parse("#16FFFFFF"));
        SetPair(dark, "VelaInputSurface", Color.Parse("#16FFFFFF"));
        SetPair(dark, "VelaInputHover", Color.Parse("#22FFFFFF"));
        SetPair(dark, "VelaSkeleton", Color.Parse("#26FFFFFF"));
    }

    private static void InitAccentDictionary(ResourceDictionary dict, VelaAccentPalette p)
    {
        SetPair(dict, "VelaAccent", p.Accent);
        SetPair(dict, "VelaAccentStrong", p.AccentStrong);
        SetPair(dict, "VelaAccentSubtle", p.AccentSubtle);
        SetPair(dict, "VelaAccentForeground", p.AccentForeground);
        SetPair(dict, "VelaControlOn", p.ControlOn);
        SetPair(dict, "VelaControlThumbOn", p.ControlThumbOn);
        SetPair(dict, "VelaControlGlyph", p.ControlGlyph);
        SetPair(dict, "VelaControlFill", p.ControlFill);
        SetPair(dict, "VelaControlOnSubtle", p.ControlOnSubtle);
        SetPair(dict, "VelaSeries1", p.Series1);
        SetPair(dict, "VelaSeries2", p.Series2);
        SetPair(dict, "VelaSeries3", p.Series3);
        SetPair(dict, "VelaSeries4", p.Series4);
    }

    private static void UpdateAccentDictionary(ResourceDictionary dict, VelaAccentPalette p)
    {
        UpdatePair(dict, "VelaAccent", p.Accent);
        UpdatePair(dict, "VelaAccentStrong", p.AccentStrong);
        UpdatePair(dict, "VelaAccentSubtle", p.AccentSubtle);
        UpdatePair(dict, "VelaAccentForeground", p.AccentForeground);
        UpdatePair(dict, "VelaControlOn", p.ControlOn);
        UpdatePair(dict, "VelaControlThumbOn", p.ControlThumbOn);
        UpdatePair(dict, "VelaControlGlyph", p.ControlGlyph);
        UpdatePair(dict, "VelaControlFill", p.ControlFill);
        UpdatePair(dict, "VelaControlOnSubtle", p.ControlOnSubtle);
        UpdatePair(dict, "VelaSeries1", p.Series1);
        UpdatePair(dict, "VelaSeries2", p.Series2);
        UpdatePair(dict, "VelaSeries3", p.Series3);
        UpdatePair(dict, "VelaSeries4", p.Series4);
    }

    private static void SetPair(ResourceDictionary dict, string prefix, Color color)
    {
        dict[prefix + "Color"] = color;
        dict[prefix + "Brush"] = new SolidColorBrush(color);
    }

    private static void UpdatePair(ResourceDictionary dict, string prefix, Color color)
    {
        dict[prefix + "Color"] = color;
        if (dict.TryGetValue(prefix + "Brush", out var existing) && existing is SolidColorBrush brush)
            brush.Color = color;
        else
            dict[prefix + "Brush"] = new SolidColorBrush(color);
    }
}
