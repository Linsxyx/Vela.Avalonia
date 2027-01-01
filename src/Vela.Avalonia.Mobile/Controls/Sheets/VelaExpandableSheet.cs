using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

/// <summary>
/// A persistent mini player that expands over its host. The collapsed offset recedes
/// with the tab bar, so the expanded surface covers the entire available height.
/// </summary>
[PseudoClasses(":floating")]
[TemplatePart("PART_Collapsed", typeof(Control))]
[TemplatePart("PART_Expanded", typeof(Control))]
[TemplatePart("PART_Fill", typeof(Border))]
[TemplatePart("PART_Scrim", typeof(Border))]
[TemplatePart("PART_SharedElement", typeof(Border))]
[TemplatePart("PART_Sheet", typeof(Border))]
[TemplatePart("PART_Surface", typeof(Border))]
public partial class VelaExpandableSheet : TemplatedControl
{
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, bool>(nameof(IsExpanded), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsSheetVisibleProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, bool>(nameof(IsSheetVisible), true);

    public static readonly StyledProperty<double> CollapsedHeightProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(CollapsedHeight), 64,
            validate: NonNegative);

    public static readonly StyledProperty<double> BottomOffsetProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(BottomOffset),
            validate: NonNegative);

    public static readonly StyledProperty<object?> CollapsedContentProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, object?>(nameof(CollapsedContent));

    public static readonly StyledProperty<object?> ExpandedContentProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, object?>(nameof(ExpandedContent));

    public static readonly DirectProperty<VelaExpandableSheet, double> ExpansionProgressProperty =
        AvaloniaProperty.RegisterDirect<VelaExpandableSheet, double>(nameof(ExpansionProgress), o => o.ExpansionProgress);

    public static readonly StyledProperty<VelaSurfaceMaterial> SurfaceMaterialProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, VelaSurfaceMaterial>(nameof(SurfaceMaterial));

    public static readonly StyledProperty<bool> IsFloatingCollapsedProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, bool>(nameof(IsFloatingCollapsed));

    public static readonly StyledProperty<double> CollapsedHorizontalMarginProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(CollapsedHorizontalMargin), 0, validate: NonNegative);

    public static readonly StyledProperty<CornerRadius> CollapsedCornerRadiusProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, CornerRadius>(nameof(CollapsedCornerRadius), new CornerRadius(24));

    public static readonly StyledProperty<CornerRadius> ExpandedCornerRadiusProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, CornerRadius>(nameof(ExpandedCornerRadius));

    public static readonly StyledProperty<double> MinimizeProgressProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(MinimizeProgress), 0,
            validate: double.IsFinite, coerce: (_, value) => Math.Clamp(value, 0, 1));

    public static readonly StyledProperty<double> MinimizedLeadingOffsetProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(MinimizedLeadingOffset), 76, validate: NonNegative);

    public static readonly StyledProperty<double> MinimizedTrailingOffsetProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(MinimizedTrailingOffset), 0, validate: NonNegative);

    public static readonly StyledProperty<double> MinimizedBottomOffsetProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(MinimizedBottomOffset), 12, validate: NonNegative);

    public static readonly StyledProperty<Control?> BackdropTargetProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, Control?>(nameof(BackdropTarget));

    public static readonly StyledProperty<double> BackdropScaleDepthProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(BackdropScaleDepth), 0.06,
            validate: double.IsFinite, coerce: (_, value) => Math.Clamp(value, 0, 1));

    public static readonly StyledProperty<double> BackdropDimOpacityProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(BackdropDimOpacity), 0.18,
            validate: double.IsFinite, coerce: (_, value) => Math.Clamp(value, 0, 1));

    // Retained for custom themes. The default depth effect leaves the host clip untouched.
    public static readonly StyledProperty<double> BackdropCornerRadiusProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(BackdropCornerRadius), 26, validate: NonNegative);

    public static readonly StyledProperty<object?> SharedElementContentProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, object?>(nameof(SharedElementContent));

    public static readonly StyledProperty<CornerRadius> CollapsedSharedCornerRadiusProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, CornerRadius>(nameof(CollapsedSharedCornerRadius), new CornerRadius(11));

    public static readonly StyledProperty<CornerRadius> ExpandedSharedCornerRadiusProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, CornerRadius>(nameof(ExpandedSharedCornerRadius), new CornerRadius(28));

    public static readonly AttachedProperty<bool> IsSharedAnchorProperty =
        AvaloniaProperty.RegisterAttached<VelaExpandableSheet, Control, bool>("IsSharedAnchor");

    public static bool GetIsSharedAnchor(Control anchor) => anchor.GetValue(IsSharedAnchorProperty);
    public static void SetIsSharedAnchor(Control anchor, bool value) => anchor.SetValue(IsSharedAnchorProperty, value);

    private static bool NonNegative(double value) => double.IsFinite(value) && value >= 0;

    public bool IsFloatingCollapsed { get => GetValue(IsFloatingCollapsedProperty); set => SetValue(IsFloatingCollapsedProperty, value); }
    public double CollapsedHorizontalMargin { get => GetValue(CollapsedHorizontalMarginProperty); set => SetValue(CollapsedHorizontalMarginProperty, value); }
    public CornerRadius CollapsedCornerRadius { get => GetValue(CollapsedCornerRadiusProperty); set => SetValue(CollapsedCornerRadiusProperty, value); }
    public CornerRadius ExpandedCornerRadius { get => GetValue(ExpandedCornerRadiusProperty); set => SetValue(ExpandedCornerRadiusProperty, value); }
    public double MinimizeProgress { get => GetValue(MinimizeProgressProperty); set => SetValue(MinimizeProgressProperty, value); }
    public double MinimizedLeadingOffset { get => GetValue(MinimizedLeadingOffsetProperty); set => SetValue(MinimizedLeadingOffsetProperty, value); }
    public double MinimizedTrailingOffset { get => GetValue(MinimizedTrailingOffsetProperty); set => SetValue(MinimizedTrailingOffsetProperty, value); }
    public double MinimizedBottomOffset { get => GetValue(MinimizedBottomOffsetProperty); set => SetValue(MinimizedBottomOffsetProperty, value); }
    public Control? BackdropTarget { get => GetValue(BackdropTargetProperty); set => SetValue(BackdropTargetProperty, value); }
    public double BackdropScaleDepth { get => GetValue(BackdropScaleDepthProperty); set => SetValue(BackdropScaleDepthProperty, value); }
    public double BackdropDimOpacity { get => GetValue(BackdropDimOpacityProperty); set => SetValue(BackdropDimOpacityProperty, value); }
    public double BackdropCornerRadius { get => GetValue(BackdropCornerRadiusProperty); set => SetValue(BackdropCornerRadiusProperty, value); }
    public object? SharedElementContent { get => GetValue(SharedElementContentProperty); set => SetValue(SharedElementContentProperty, value); }
    public CornerRadius CollapsedSharedCornerRadius { get => GetValue(CollapsedSharedCornerRadiusProperty); set => SetValue(CollapsedSharedCornerRadiusProperty, value); }
    public CornerRadius ExpandedSharedCornerRadius { get => GetValue(ExpandedSharedCornerRadiusProperty); set => SetValue(ExpandedSharedCornerRadiusProperty, value); }

    public bool IsExpanded { get => GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }
    public bool IsSheetVisible { get => GetValue(IsSheetVisibleProperty); set => SetValue(IsSheetVisibleProperty, value); }
    public double CollapsedHeight { get => GetValue(CollapsedHeightProperty); set => SetValue(CollapsedHeightProperty, value); }
    public double BottomOffset { get => GetValue(BottomOffsetProperty); set => SetValue(BottomOffsetProperty, value); }
    public object? CollapsedContent { get => GetValue(CollapsedContentProperty); set => SetValue(CollapsedContentProperty, value); }
    public object? ExpandedContent { get => GetValue(ExpandedContentProperty); set => SetValue(ExpandedContentProperty, value); }
    public double ExpansionProgress => _progress;
    public VelaSurfaceMaterial SurfaceMaterial { get => GetValue(SurfaceMaterialProperty); set => SetValue(SurfaceMaterialProperty, value); }

    private const double PillFadeEnd = 0.3;
    private readonly MobileSpring _spring;
    private readonly MobileDrag _drag;
    private readonly TranslateTransform _pull = new();
    private readonly TranslateTransform _slide = new();
    private readonly ScaleTransform _stretch = new(1, 1);
    private Border? _sheet;
    private Border? _fill;
    private Border? _scrim;
    private Border? _shared;
    private Border? _surface;
    private Control? _collapsed;
    private Control? _expanded;
    private double _progress;
    private double _dragStart;
    private double _releaseVelocity;
    private bool _attached;

    public VelaExpandableSheet()
    {
        _spring = new MobileSpring(this, ApplyProgress);
        _drag = new MobileDrag(this, false, BeginDrag,
            distance => _spring.Jump(_dragStart - distance / Travel), EndDrag);
        MobileBackHandler.Register(this);
    }

    public void Expand() => SetCurrentValue(IsExpandedProperty, true);
    public void Collapse() => SetCurrentValue(IsExpandedProperty, false);
    public void Toggle() => SetCurrentValue(IsExpandedProperty, !IsExpanded);

    private double Leading => double.Lerp(CollapsedHorizontalMargin, MinimizedLeadingOffset, MinimizeProgress);
    private double Trailing => double.Lerp(CollapsedHorizontalMargin, MinimizedTrailingOffset, MinimizeProgress);
    private double EffectiveBottom => double.Lerp(BottomOffset, MinimizedBottomOffset, MinimizeProgress);
    private double Travel => Math.Max(1, Bounds.Height - CollapsedHeight - EffectiveBottom);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        ApplyProgress(_spring.Value);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // The spring publishes one last frame during detachment while the old
        // visual root is still reachable. It must not reapply the overrides.
        _attached = false;
        ResetBackdrop();
        EndFlight();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_collapsed is not null)
            _collapsed.Tapped -= OnCollapsedTapped;
        EndFlight();
        _preparedSize = default;
        _sheet = e.NameScope.Find<Border>("PART_Sheet");
        if (_sheet is not null)
            _sheet.RenderTransform = _pull;
        _fill = e.NameScope.Find<Border>("PART_Fill");
        _scrim = e.NameScope.Find<Border>("PART_Scrim");
        _shared = e.NameScope.Find<Border>("PART_SharedElement");
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _collapsed = e.NameScope.Find<Control>("PART_Collapsed");
        _expanded = e.NameScope.Find<Control>("PART_Expanded");
        if (_collapsed is not null)
            _collapsed.Tapped += OnCollapsedTapped;
        var motion = new TransformGroup { Children = { _stretch, _slide } };
        if (_fill is not null)
            _fill.RenderTransform = motion;
        if (_expanded is not null)
            _expanded.RenderTransform = motion;
        if (_shared is not null)
            _shared.RenderTransform = new TransformGroup { Children = { _artworkScale, _artworkOffset } };
        MobileChrome.ApplySurface(_surface, SurfaceMaterial, CollapsedCornerRadius, MobileChrome.IsMobile, suppressShadow: true);
        UpdateDocking();
        ApplyProgress(_spring.Value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == IsExpandedProperty)
        {
            _spring.Animate(IsExpanded ? 1 : 0, _releaseVelocity);
            return;
        }
        if (property == SurfaceMaterialProperty)
        {
            MobileChrome.ApplySurface(_surface, SurfaceMaterial, CollapsedCornerRadius, MobileChrome.IsMobile, suppressShadow: true);
            return;
        }
        if (property == CollapsedCornerRadiusProperty)
            MobileChrome.SetRadius(_surface, CollapsedCornerRadius);
        if (property == IsSheetVisibleProperty)
        {
            if (!IsSheetVisible)
                _drag.Cancel();
            else if (_preparedSize == default && SharedElementContent is not null)
                InvalidateArrange();
        }
        if (property == IsFloatingCollapsedProperty)
            PseudoClasses.Set(":floating", IsFloatingCollapsed);
        if (property == BottomOffsetProperty || property == CollapsedHorizontalMarginProperty ||
            property == MinimizeProgressProperty || property == MinimizedLeadingOffsetProperty ||
            property == MinimizedTrailingOffsetProperty || property == MinimizedBottomOffsetProperty)
        {
            UpdateDocking();
            if (_spring.Value is > 0 and < 1)
                ApplyProgress(_spring.Value);
            return;
        }
        if (property == CollapsedContentProperty || property == ExpandedContentProperty ||
            property == SharedElementContentProperty)
        {
            EndFlight();
            _preparedSize = default;
            if (SharedElementContent is not null)
                InvalidateArrange();
            return;
        }
        if (property == CollapsedSharedCornerRadiusProperty || property == ExpandedSharedCornerRadiusProperty)
        {
            if (_hideFrom is not null)
                UpdateArtworkRadius();
            return;
        }
        if (property == BoundsProperty || property == IsSheetVisibleProperty || property == CollapsedHeightProperty ||
            property == BackdropTargetProperty || property == BackdropScaleDepthProperty ||
            property == BackdropDimOpacityProperty)
            ApplyProgress(_spring.Value);
    }

    private void OnCollapsedTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(includeSelf: true) is not null)
            return;

        Expand();
        e.Handled = true;
    }

    private bool BeginDrag(Point origin, Visual? source, double distance)
    {
        if (!IsSheetVisible || source is null || _sheet is null || _expanded is null ||
            (source != _sheet && !_sheet.IsVisualAncestorOf(source) &&
             source != _expanded && !_expanded.IsVisualAncestorOf(source)))
            return false;
        _dragStart = _spring.Value;
        return true;
    }

    private void EndDrag(double velocity, bool cancelled)
    {
        var expand = cancelled ? IsExpanded : velocity < -650 || (velocity < 650 && ExpansionProgress >= 0.5);
        _releaseVelocity = cancelled ? 0 : -velocity / Travel;
        try
        {
            if (expand != IsExpanded)
                SetCurrentValue(IsExpandedProperty, expand);
            else
                _spring.Animate(expand ? 1 : 0, _releaseVelocity);
        }
        finally
        {
            _releaseVelocity = 0;
        }
    }

    private void UpdateDocking()
    {
        if (_sheet is not null)
            MobileChrome.SetMargin(_sheet, new Thickness(Leading, 0, Trailing, EffectiveBottom));
    }

    private void ApplyProgress(double progress)
    {
        var p = Math.Clamp(progress, 0, 1);
        SetAndRaise(ExpansionProgressProperty, ref _progress, p);
        if (_sheet is null || _collapsed is null || _expanded is null)
            return;

        if (!IsSheetVisible)
        {
            if (_surface is { IsVisible: true })
                _surface.IsVisible = false;
            ResetBackdrop();
            EndFlight();
            return;
        }

        // The spring can overshoot either stop without changing any layout bounds.
        var overshoot = progress == p ? 0 : 24 * Math.Tanh((progress - p) * Travel / 120);
        var fade = Math.Min(1, p / PillFadeEnd);
        fade = fade * fade * (3 - 2 * fade);
        _pull.Y = Math.Max(0, -overshoot) - 16 * fade;
        _sheet.Opacity = 1 - fade;
        SetInteractive(_sheet, p < PillFadeEnd);
        if (_surface is not null && _surface.IsVisible != (p < PillFadeEnd))
            _surface.IsVisible = p < PillFadeEnd;

        var stretch = Math.Max(0, overshoot);
        _slide.Y = Travel * (1 - p) - stretch;
        _stretch.ScaleX = double.Lerp(0.96, 1, p);
        _stretch.ScaleY = _stretch.ScaleX + stretch / Math.Max(1, Bounds.Height);
        if (_fill is not null)
            _fill.Opacity = fade;
        _expanded.Opacity = 1 - (1 - p) * (1 - p) * (1 - p);
        SetInteractive(_expanded, p >= PillFadeEnd);

        UpdateBackdrop(_attached ? p : 0);
        UpdateFlight();
    }

    private static void SetInteractive(Control layer, bool active)
    {
        if (layer.IsHitTestVisible == active)
            return;
        layer.IsHitTestVisible = active;
        KeyboardNavigation.SetTabNavigation(layer, active ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
    }
}
