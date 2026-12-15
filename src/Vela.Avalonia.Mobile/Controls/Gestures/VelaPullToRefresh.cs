using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Media;
using Vela.Avalonia.Mobile;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Pull down at the top of a scrollable view to refresh. The command starts once
/// on release. Set <see cref="IsRefreshing"/> to false when the operation finishes.
/// </summary>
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

    public VelaPullToRefresh()
    {
        _offset = new MobileSpring(this, ApplyOffset);
        _ = new MobileDrag(this, false, (_, _, distance) => !IsRefreshing && distance > 0, Pull, Release);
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

    private void Pull(double distance)
    {
        if (!IsRefreshing)
            _offset.Jump(Math.Clamp(distance, 0, RefreshThreshold) + Math.Max(0, distance - RefreshThreshold) * 0.25);
    }

    private void Release(double velocity, bool cancelled)
    {
        var command = RefreshCommand;
        if (!cancelled && !IsRefreshing && _offset.Value >= RefreshThreshold && command?.CanExecute(null) != false)
        {
            SetCurrentValue(IsRefreshingProperty, true);
            command?.Execute(null);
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
