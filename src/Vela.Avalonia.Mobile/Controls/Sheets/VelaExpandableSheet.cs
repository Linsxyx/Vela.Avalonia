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

    private readonly MobileSpring _spring;
    private readonly MobileDrag _drag;
    private readonly TranslateTransform _pull = new();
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
        _sheet = e.NameScope.Find<Border>("PART_Sheet");
        if (_sheet is not null)
            _sheet.RenderTransform = new TransformGroup { Children = { _stretch, _pull } };
        _fill = e.NameScope.Find<Border>("PART_Fill");
        _scrim = e.NameScope.Find<Border>("PART_Scrim");
        _shared = e.NameScope.Find<Border>("PART_SharedElement");
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _collapsed = e.NameScope.Find<Control>("PART_Collapsed");
        _expanded = e.NameScope.Find<Control>("PART_Expanded");
        if (_collapsed is not null)
            _collapsed.Tapped += OnCollapsedTapped;
        MobileChrome.ApplySurface(_surface, SurfaceMaterial, reduceBlur: MobileChrome.IsMobile);
        ApplyProgress(ExpansionProgress);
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
            MobileChrome.ApplySurface(_surface, SurfaceMaterial, _sheet?.CornerRadius ?? default, MobileChrome.IsMobile);
            ApplyProgress(_spring.Value);
            return;
        }
        if (property == IsSheetVisibleProperty && !IsSheetVisible)
            _drag.Cancel();
        if (property == IsFloatingCollapsedProperty)
            PseudoClasses.Set(":floating", IsFloatingCollapsed);
        // At either stop a tab-bar spring can only move the collapsed player.
        if (property == MinimizeProgressProperty && _spring.Value is 0 or 1)
        {
            if (IsSheetVisible && _spring.Value == 0)
                UpdateDocking(0);
            return;
        }
        if (property == BoundsProperty || property == IsSheetVisibleProperty || property == CollapsedHeightProperty ||
            property == BottomOffsetProperty || property == IsFloatingCollapsedProperty || property == CollapsedHorizontalMarginProperty ||
            property == CollapsedCornerRadiusProperty || property == ExpandedCornerRadiusProperty ||
            property == MinimizeProgressProperty || property == MinimizedLeadingOffsetProperty ||
            property == MinimizedTrailingOffsetProperty || property == MinimizedBottomOffsetProperty ||
            property == BackdropTargetProperty || property == BackdropScaleDepthProperty ||
            property == BackdropDimOpacityProperty || property == BackdropCornerRadiusProperty ||
            property == SharedElementContentProperty || property == CollapsedSharedCornerRadiusProperty ||
            property == ExpandedSharedCornerRadiusProperty || property == CollapsedContentProperty || property == ExpandedContentProperty)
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
        if (!IsSheetVisible || _sheet is null || source is null || (source != _sheet && !_sheet.IsVisualAncestorOf(source)))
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

    private void UpdateDocking(double p)
    {
        if (_sheet is null || _collapsed is null)
            return;

        var leading = Leading;
        var trailing = Trailing;
        var left = leading * (1 - p);
        MobileChrome.SetMargin(_sheet, new Thickness(left, 0, trailing * (1 - p), EffectiveBottom * (1 - p)));
        if (p < 1)
            MobileChrome.SetWidth(_collapsed, Math.Max(0, Bounds.Width - leading - trailing));
        if (p > 0 && _expanded is not null && MobileChrome.Changed(Canvas.GetLeft(_expanded), -left))
            Canvas.SetLeft(_expanded, -left);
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

        UpdateDocking(p);
        MobileChrome.SetHeight(_sheet, double.Lerp(CollapsedHeight, Bounds.Height, p));
        var modal = new CornerRadius(36, 36, 0, 0);
        var radius = p < 0.5
            ? Interpolate(CollapsedCornerRadius, modal, 2 * p)
            : Interpolate(modal, ExpandedCornerRadius, 2 * p - 1);
        if (MobileChrome.Changed(_sheet.CornerRadius, radius))
        {
            _sheet.CornerRadius = radius;
            MobileChrome.SetRadius(_surface, radius);
        }
        if (_fill is not null)
            _fill.Opacity = double.Lerp(SurfaceMaterial == VelaSurfaceMaterial.LiquidGlass ? 0.5 : 0, 1, p);
        if (_surface is not null)
        {
            _surface.Opacity = SurfaceMaterial == VelaSurfaceMaterial.Solid ? 1 : 1 - p * p;
            if (_surface.IsVisible != (_surface.Opacity > 0.01))
                _surface.IsVisible = _surface.Opacity > 0.01;
        }

        // Beyond either stop only the physical card yields, never the public progress.
        var overshoot = progress == p ? 0 : 24 * Math.Tanh((progress - p) * Travel / 120);
        _pull.Y = Math.Max(0, -overshoot);
        _stretch.ScaleY = 1 + Math.Max(0, overshoot) / Math.Max(1, Bounds.Height);

        if (p > 0)
        {
            MobileChrome.SetWidth(_expanded, Bounds.Width);
            MobileChrome.SetHeight(_expanded, Bounds.Height);
        }
        _collapsed.Opacity = Math.Max(0, 1 - p * 2);
        _expanded.Opacity = p;
        if (_collapsed.IsVisible != (p < 1))
            _collapsed.IsVisible = p < 1;
        if (_expanded.IsVisible != (p > 0))
            _expanded.IsVisible = p > 0;
        if (_collapsed.IsHitTestVisible != (p < 0.5))
            _collapsed.IsHitTestVisible = p < 0.5;
        if (_expanded.IsHitTestVisible != (p >= 0.5))
            _expanded.IsHitTestVisible = p >= 0.5;

        UpdateBackdrop(_attached ? p : 0);
        if (_attached && SharedElementContent is not null && _shared is not null && p is > 0.005 and < 0.995)
            BeginFlight();
        else
            EndFlight();
    }

    private static CornerRadius Interpolate(CornerRadius from, CornerRadius to, double p) => new(
        double.Lerp(from.TopLeft, to.TopLeft, p), double.Lerp(from.TopRight, to.TopRight, p),
        double.Lerp(from.BottomRight, to.BottomRight, p), double.Lerp(from.BottomLeft, to.BottomLeft, p));
}
