using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

/// <summary>
/// A persistent mini player that expands over its host. The collapsed offset recedes
/// with the tab bar, so the expanded surface covers the entire available height.
/// </summary>
public class VelaExpandableSheet : TemplatedControl
{
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, bool>(nameof(IsExpanded), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsSheetVisibleProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, bool>(nameof(IsSheetVisible), true);

    public static readonly StyledProperty<double> CollapsedHeightProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(CollapsedHeight), 64,
            validate: value => double.IsFinite(value) && value >= 0);

    public static readonly StyledProperty<double> BottomOffsetProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, double>(nameof(BottomOffset),
            validate: value => double.IsFinite(value) && value >= 0);

    public static readonly StyledProperty<object?> CollapsedContentProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, object?>(nameof(CollapsedContent));

    public static readonly StyledProperty<object?> ExpandedContentProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, object?>(nameof(ExpandedContent));

    public static readonly DirectProperty<VelaExpandableSheet, double> ExpansionProgressProperty =
        AvaloniaProperty.RegisterDirect<VelaExpandableSheet, double>(nameof(ExpansionProgress), o => o.ExpansionProgress);

    public static readonly StyledProperty<VelaSurfaceMaterial> SurfaceMaterialProperty =
        AvaloniaProperty.Register<VelaExpandableSheet, VelaSurfaceMaterial>(nameof(SurfaceMaterial));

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
    private Border? _sheet;
    private Border? _surface;
    private Control? _collapsed;
    private Control? _expanded;
    private double _progress;
    private double _dragStart;

    public VelaExpandableSheet()
    {
        _spring = new MobileSpring(this, ApplyProgress);
        _drag = new MobileDrag(this, false, BeginDrag,
            distance => _spring.Jump(Math.Clamp(_dragStart - distance / Travel, 0, 1)), EndDrag);
        MobileBackHandler.Register(this);
    }

    public void Expand() => SetCurrentValue(IsExpandedProperty, true);
    public void Collapse() => SetCurrentValue(IsExpandedProperty, false);
    public void Toggle() => SetCurrentValue(IsExpandedProperty, !IsExpanded);

    private double Travel => Math.Max(1, Bounds.Height - CollapsedHeight - BottomOffset);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_collapsed is not null)
            _collapsed.Tapped -= OnCollapsedTapped;
        _sheet = e.NameScope.Find<Border>("PART_Sheet");
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _collapsed = e.NameScope.Find<Control>("PART_Collapsed");
        _expanded = e.NameScope.Find<Control>("PART_Expanded");
        if (_collapsed is not null)
            _collapsed.Tapped += OnCollapsedTapped;
        MobileChrome.ApplySurface(_surface, SurfaceMaterial);
        ApplyProgress(ExpansionProgress);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsExpandedProperty)
            _spring.Animate(IsExpanded ? 1 : 0);
        else if (change.Property == BoundsProperty || change.Property == CollapsedHeightProperty || change.Property == BottomOffsetProperty)
            ApplyProgress(ExpansionProgress);
        else if (change.Property == SurfaceMaterialProperty)
            MobileChrome.ApplySurface(_surface, SurfaceMaterial);
        else if (change.Property == IsSheetVisibleProperty && !IsSheetVisible)
            _drag.Cancel();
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
        _dragStart = ExpansionProgress;
        return true;
    }

    private void EndDrag(double velocity, bool cancelled)
    {
        var expand = cancelled ? IsExpanded : velocity < -650 || (velocity < 650 && ExpansionProgress >= 0.5);
        if (expand != IsExpanded)
            SetCurrentValue(IsExpandedProperty, expand);
        else
            _spring.Animate(expand ? 1 : 0);
    }

    private void ApplyProgress(double progress)
    {
        var p = Math.Clamp(progress, 0, 1);
        SetAndRaise(ExpansionProgressProperty, ref _progress, p);
        if (_sheet is null || _collapsed is null || _expanded is null)
            return;

        _sheet.Margin = new Thickness(0, 0, 0, BottomOffset * (1 - p));
        _sheet.Height = CollapsedHeight + Math.Max(0, Bounds.Height - CollapsedHeight) * p;
        _sheet.CornerRadius = new CornerRadius(20 * (1 - p));
        _collapsed.Opacity = 1 - p;
        _expanded.Opacity = p;
        _collapsed.IsVisible = p < 1;
        _expanded.IsVisible = p > 0;
        _collapsed.IsHitTestVisible = p < 0.5;
        _expanded.IsHitTestVisible = p >= 0.5;
    }
}
