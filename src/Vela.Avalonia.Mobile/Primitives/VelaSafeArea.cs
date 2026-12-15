using Avalonia;
using Avalonia.Controls;

namespace Vela.Avalonia.Controls;

[Flags]
public enum VelaSafeAreaEdges
{
    None = 0,
    Top = 1,
    Bottom = 2,
    Left = 4,
    Right = 8,
    Horizontal = Left | Right,
    Vertical = Top | Bottom,
    All = Horizontal | Vertical,
}

/// <summary>
/// Pads the selected edges for system bars and the on-screen keyboard. Set the inherited
/// simulation properties on a preview root to supply geometry without a mobile platform.
/// </summary>
public class VelaSafeArea : ContentControl
{
    public static readonly StyledProperty<VelaSafeAreaEdges> EdgesProperty =
        AvaloniaProperty.Register<VelaSafeArea, VelaSafeAreaEdges>(nameof(Edges), VelaSafeAreaEdges.All);

    public static readonly StyledProperty<bool> AvoidKeyboardProperty =
        AvaloniaProperty.Register<VelaSafeArea, bool>(nameof(AvoidKeyboard));

    public static readonly AttachedProperty<Thickness?> SimulatedInsetsProperty =
        AvaloniaProperty.RegisterAttached<VelaSafeArea, StyledElement, Thickness?>("SimulatedInsets", inherits: true);

    public static readonly AttachedProperty<double> SimulatedKeyboardHeightProperty =
        AvaloniaProperty.RegisterAttached<VelaSafeArea, StyledElement, double>("SimulatedKeyboardHeight", inherits: true,
            validate: value => double.IsFinite(value) && value >= 0);

    public VelaSafeAreaEdges Edges { get => GetValue(EdgesProperty); set => SetValue(EdgesProperty, value); }
    public bool AvoidKeyboard { get => GetValue(AvoidKeyboardProperty); set => SetValue(AvoidKeyboardProperty, value); }

    public static Thickness? GetSimulatedInsets(StyledElement element) => element.GetValue(SimulatedInsetsProperty);
    public static void SetSimulatedInsets(StyledElement element, Thickness? value) => element.SetValue(SimulatedInsetsProperty, value);
    public static double GetSimulatedKeyboardHeight(StyledElement element) => element.GetValue(SimulatedKeyboardHeightProperty);
    public static void SetSimulatedKeyboardHeight(StyledElement element, double value) => element.SetValue(SimulatedKeyboardHeightProperty, value);

    private TopLevel? _topLevel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel?.InsetsManager is { } insets)
            insets.SafeAreaChanged += OnGeometryChanged;
        if (_topLevel?.InputPane is { } pane)
            pane.StateChanged += OnGeometryChanged;
        UpdatePadding();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel?.InsetsManager is { } insets)
            insets.SafeAreaChanged -= OnGeometryChanged;
        if (_topLevel?.InputPane is { } pane)
            pane.StateChanged -= OnGeometryChanged;
        _topLevel = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == EdgesProperty || change.Property == AvoidKeyboardProperty ||
            change.Property == SimulatedInsetsProperty || change.Property == SimulatedKeyboardHeightProperty)
            UpdatePadding();
    }

    private void OnGeometryChanged(object? sender, EventArgs e) => UpdatePadding();

    private void UpdatePadding()
    {
        var simulated = GetSimulatedInsets(this);
        var insets = simulated ?? _topLevel?.InsetsManager?.SafeAreaPadding ?? default;
        var keyboard = GetSimulatedKeyboardHeight(this);
        if (keyboard == 0 && simulated is null)
            keyboard = _topLevel?.InputPane?.OccludedRect.Height ?? 0;

        // The home indicator lies inside the keyboard's occluded rectangle.
        var bottom = AvoidKeyboard ? Math.Max(insets.Bottom, keyboard) : insets.Bottom;
        var edges = Edges;
        SetCurrentValue(PaddingProperty, new Thickness(
            edges.HasFlag(VelaSafeAreaEdges.Left) ? insets.Left : 0,
            edges.HasFlag(VelaSafeAreaEdges.Top) ? insets.Top : 0,
            edges.HasFlag(VelaSafeAreaEdges.Right) ? insets.Right : 0,
            edges.HasFlag(VelaSafeAreaEdges.Bottom) ? bottom : 0));
    }
}
