namespace Vela.Avalonia.Tokens;

/// <summary>
/// Controls the global surface chrome profile applied by <see cref="VelaTheme"/>.
/// </summary>
public enum VelaSurfaceProfile
{
    /// <summary>Clean opaque surface palette (default, 100% backward compatible).</summary>
    Opaque,

    /// <summary>Translucent ambient control, hover, track, and border palette tuned for ambient shader or wallpaper backdrops.</summary>
    Ambient,
}

/// <summary>
/// Unified surface material mode supported across Vela overlay and chrome controls.
/// </summary>
public enum VelaSurfaceMaterial
{
    /// <summary>Clean opaque surface (highest legibility &amp; performance, default).</summary>
    Solid,

    /// <summary>Translucent frosted surface backed by Avalonia native GPU BackdropEffect blur.</summary>
    Frosted,

    /// <summary>Full optical Liquid Glass surface with SkSL SDF bevel refraction, dispersion, and specular rim (requires Vela.Avalonia.Glass).</summary>
    LiquidGlass,

    /// <summary>Deep frosted glass card with high-radius GPU blur and luminous rim border (requires Vela.Avalonia.Glass).</summary>
    GlassCard,
}

/// <summary>
/// Contrast tint strength applied on frosted glass surfaces.
/// </summary>
public enum VelaGlassTintLevel
{
    /// <summary>Pure backdrop blur with only the translucent sheen and luminous rim.</summary>
    None,

    /// <summary>Balanced frosted veil suitable for general cards and floating panels.</summary>
    Standard,

    /// <summary>Higher-contrast smoky/milky veil tuned for crisp typography in modal dialogs.</summary>
    HighContrast,
}

/// <summary>
/// Built-in SkSL ambient shader presets supported by VelaShaderBackground.
/// </summary>
public enum VelaShaderBackgroundPreset
{
    Mesh,
    Aurora,
    Silk,
    Gradient,
    Glow,
}

/// <summary>
/// Standardized control sizing preset across Vela controls and native ControlThemes.
/// </summary>
public enum VelaControlSize
{
    Small,
    Medium,
    Large,
}

/// <summary>
/// Vertical density preset controlling row height and padding across lists and data views.
/// </summary>
public enum VelaDataDensity
{
    Compact,
    Standard,
    Comfortable,
}

/// <summary>
/// Visual emphasis variant for buttons and action controls.
/// </summary>
public enum VelaButtonVariant
{
    Primary,
    Secondary,
    Ghost,
    Danger,
}

/// <summary>
/// Visual surface style for <see cref="Avalonia.Controls.ListBox"/> when styled with Vela.
/// </summary>
public enum VelaListBoxVariant
{
    Card,
    Plain,
    Inset,
}
