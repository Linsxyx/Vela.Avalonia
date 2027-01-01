using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;

namespace Vela.Avalonia.Controls;

/// <summary>
/// A horizontally draggable row. Swiping reveals a command button on either side;
/// tapping the revealed action invokes its command and closes the row.
/// </summary>
[TemplatePart("PART_ContentPresenter", typeof(Control))]
[TemplatePart("PART_Leading", typeof(Button))]
[TemplatePart("PART_Trailing", typeof(Button))]
public class VelaSwipeActionItem : ContentControl
{
    public static readonly StyledProperty<object?> LeadingActionContentProperty =
        AvaloniaProperty.Register<VelaSwipeActionItem, object?>(nameof(LeadingActionContent));

    public static readonly StyledProperty<object?> TrailingActionContentProperty =
        AvaloniaProperty.Register<VelaSwipeActionItem, object?>(nameof(TrailingActionContent));

    public static readonly StyledProperty<ICommand?> LeadingCommandProperty =
        AvaloniaProperty.Register<VelaSwipeActionItem, ICommand?>(nameof(LeadingCommand));

    public static readonly StyledProperty<ICommand?> TrailingCommandProperty =
        AvaloniaProperty.Register<VelaSwipeActionItem, ICommand?>(nameof(TrailingCommand));

    public static readonly StyledProperty<double> SwipeThresholdProperty =
        AvaloniaProperty.Register<VelaSwipeActionItem, double>(nameof(SwipeThreshold), 64,
            validate: value => double.IsFinite(value) && value > 0);

    public object? LeadingActionContent { get => GetValue(LeadingActionContentProperty); set => SetValue(LeadingActionContentProperty, value); }
    public object? TrailingActionContent { get => GetValue(TrailingActionContentProperty); set => SetValue(TrailingActionContentProperty, value); }
    public ICommand? LeadingCommand { get => GetValue(LeadingCommandProperty); set => SetValue(LeadingCommandProperty, value); }
    public ICommand? TrailingCommand { get => GetValue(TrailingCommandProperty); set => SetValue(TrailingCommandProperty, value); }
    public double SwipeThreshold { get => GetValue(SwipeThresholdProperty); set => SetValue(SwipeThresholdProperty, value); }

    private readonly MobileSpring _offset;
    private readonly TranslateTransform _translate = new();
    private Button? _leading;
    private Button? _trailing;
    private double _start;
    private double _rest;

    public VelaSwipeActionItem()
    {
        _offset = new MobileSpring(this, ApplyOffset);
        _ = new MobileDrag(this, true, BeginDrag, Drag, Release);
    }

    public void Close()
    {
        if (_offset.Value == 0 && _offset.Target == 0)
            return;
        _offset.Animate(0);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_leading is not null)
            _leading.Click -= OnAction;
        if (_trailing is not null)
            _trailing.Click -= OnAction;
        _leading = e.NameScope.Find<Button>("PART_Leading");
        _trailing = e.NameScope.Find<Button>("PART_Trailing");
        if (_leading is not null)
            _leading.Click += OnAction;
        if (_trailing is not null)
            _trailing.Click += OnAction;
        if (e.NameScope.Find<Control>("PART_ContentPresenter") is { } content)
            content.RenderTransform = _translate;
        ApplyOffset(_offset.Value);
    }

    private void OnAction(object? sender, RoutedEventArgs e) => Close();

    private bool BeginDrag(Point origin, Visual? source, double distance)
    {
        if (source is not null && (_leading?.IsVisualAncestorOf(source) == true || _trailing?.IsVisualAncestorOf(source) == true))
            return false;
        _start = _offset.Value;
        _rest = _offset.Target;
        var canDrag = _start != 0 || (distance > 0 ? LeadingActionContent : TrailingActionContent) is not null;
        if (canDrag)
        {
            if (_leading is not null && LeadingActionContent is not null && (_start > 0 || distance > 0))
                _leading.IsVisible = true;
            if (_trailing is not null && TrailingActionContent is not null && (_start < 0 || distance < 0))
                _trailing.IsVisible = true;
        }
        return canDrag;
    }

    private double WidthFor(Button? button) => Math.Max(SwipeThreshold, button?.Bounds.Width ?? 0);

    private void Drag(double distance)
    {
        _offset.Jump(Math.Clamp(_start + distance,
            TrailingActionContent is null ? 0 : -WidthFor(_trailing),
            LeadingActionContent is null ? 0 : WidthFor(_leading)));
    }

    private void Release(double velocity, bool cancelled)
    {
        var value = _offset.Value;
        var threshold = _rest == 0 ? SwipeThreshold : SwipeThreshold * 0.5;
        var target = value >= threshold ? WidthFor(_leading) : value <= -threshold ? -WidthFor(_trailing) : 0;
        _offset.Animate(cancelled ? _rest : target);
    }

    private void ApplyOffset(double offset)
    {
        _translate.X = offset;
        if (_leading is not null)
        {
            var showLeading = offset > 0 && LeadingActionContent is not null;
            if (_leading.IsVisible != showLeading)
                _leading.IsVisible = showLeading;
            _leading.IsHitTestVisible = _leading.IsTabStop = showLeading;
        }
        if (_trailing is not null)
        {
            var showTrailing = offset < 0 && TrailingActionContent is not null;
            if (_trailing.IsVisible != showTrailing)
                _trailing.IsVisible = showTrailing;
            _trailing.IsHitTestVisible = _trailing.IsTabStop = showTrailing;
        }
    }
}
