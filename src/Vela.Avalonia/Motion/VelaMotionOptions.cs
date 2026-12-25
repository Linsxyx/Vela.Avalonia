namespace Vela.Avalonia.Motion;

/// <summary>
/// Global motion preferences shared across all Vela.Avalonia controls.
/// </summary>
public static class VelaMotionOptions
{
    private static bool _reducedMotion;
    private static bool _enableBrushTransitions = true;

    /// <summary>
    /// When true, spring physics snap immediately or fall back to minimal crossfades.
    /// </summary>
    public static bool ReducedMotion
    {
        get => _reducedMotion;
        set
        {
            if (_reducedMotion == value) return;
            _reducedMotion = value;
            ReducedMotionChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    /// <summary>
    /// When true (default), Vela themes animate surface and border brush state changes using
    /// premultiplied-alpha <see cref="VelaBrushTransition"/>. Set to false to disable brush
    /// transitions globally across Vela-themed controls without template overrides.
    /// </summary>
    public static bool EnableBrushTransitions
    {
        get => _enableBrushTransitions;
        set
        {
            if (_enableBrushTransitions == value) return;
            _enableBrushTransitions = value;
            EnableBrushTransitionsChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static event EventHandler? ReducedMotionChanged;
    public static event EventHandler? EnableBrushTransitionsChanged;
}
