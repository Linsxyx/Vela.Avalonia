using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Start a downward pull at the top of the view to run <see cref="RefreshCommand"/>
/// once on release. Set <see cref="IsRefreshing"/> to false when the operation finishes.
/// </summary>
[TemplatePart("PART_ContentPresenter", typeof(Control))]
[TemplatePart("PART_Spinner", typeof(VelaSpinnerRing))]
public class VelaPullToRefresh : ContentControl
{
    public static readonly StyledProperty<bool> IsRefreshingProperty =
        AvaloniaProperty.Register<VelaPullToRefresh, bool>(nameof(IsRefreshing), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<ICommand?> RefreshCommandProperty =
        AvaloniaProperty.Register<VelaPullToRefresh, ICommand?>(nameof(RefreshCommand));

    public static readonly StyledProperty<double> RefreshThresholdProperty =
        AvaloniaProperty.Register<VelaPullToRefresh, double>(nameof(RefreshThreshold), 72,
            validate: value => double.IsFinite(value) && value > 0);

    public bool IsRefreshing { get => GetValue(IsRefreshingProperty); set => SetValue(IsRefreshingProperty, value); }
    public ICommand? RefreshCommand { get => GetValue(RefreshCommandProperty); set => SetValue(RefreshCommandProperty, value); }
    public double RefreshThreshold { get => GetValue(RefreshThresholdProperty); set => SetValue(RefreshThresholdProperty, value); }

    private readonly MobileSpring _offset;
    private readonly TranslateTransform _translate = new();
    private VelaSpinnerRing? _spinner;
    private bool _startedAtTop;

    public VelaPullToRefresh()
    {
        _offset = new MobileSpring(this, ApplyOffset);
        AddHandler(PointerPressedEvent, OnPress, RoutingStrategies.Tunnel);
        _ = new MobileDrag(this, false, BeginDrag, Pull, Release);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _spinner = e.NameScope.Find<VelaSpinnerRing>("PART_Spinner");
        if (e.NameScope.Find<Control>("PART_ContentPresenter") is { } content)
            content.RenderTransform = _translate;
        ApplyOffset(_offset.Value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsRefreshingProperty || change.Property == RefreshThresholdProperty)
            Settle();
    }

    private void OnPress(object? sender, PointerPressedEventArgs e)
    {
        // MobileDrag allows sheets to take over mid-scroll. Refresh requires a fresh press at the top.
        if (e.Pointer.IsPrimary && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            _startedAtTop = CanPullFrom(e.Source as Visual);
    }

    private bool BeginDrag(Point origin, Visual? source, double distance) =>
        _startedAtTop && distance > 0 && CanPullFrom(source);

    private bool CanPullFrom(Visual? source)
    {
        if (IsRefreshing || RefreshCommand is null)
            return false;

        ScrollViewer? viewer = null;
        for (var visual = source; visual is not null && visual != this; visual = visual.GetVisualParent())
        {
            if (visual is not ScrollViewer scroll)
                continue;
            // A horizontal shelf owns gestures that start inside it, even at the top of the page.
            if (scroll.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled)
                return false;
            viewer ??= scroll;
        }

        // A header or overlay may receive the press outside the main viewer.
        viewer ??= this.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(
            scroll => scroll.IsEffectivelyVisible && scroll.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled);
        return viewer is null || viewer.Offset.Y <= 0.5;
    }

    private void Pull(double distance)
    {
        if (!IsRefreshing)
            _offset.Jump(Math.Clamp(distance, 0, RefreshThreshold) + Math.Max(0, distance - RefreshThreshold) * 0.25);
    }

    private void Release(double velocity, bool cancelled)
    {
        var command = RefreshCommand;
        if (!cancelled && !IsRefreshing && _offset.Value >= RefreshThreshold && command?.CanExecute(null) == true)
        {
            SetCurrentValue(IsRefreshingProperty, true);
            command.Execute(null);
        }
        else
            Settle();
    }

    private void Settle() => _offset.Animate(IsRefreshing ? Math.Min(RefreshThreshold, 52) : 0);

    private void ApplyOffset(double offset)
    {
        _translate.Y = Math.Max(0, offset);
        if (_spinner is null)
            return;

        _spinner.IsVisible = offset > 0.5;
        _spinner.IsActive = _spinner.IsVisible;
        _spinner.Opacity = Math.Clamp(offset / Math.Min(RefreshThreshold, 52), 0, 1);
    }
}
