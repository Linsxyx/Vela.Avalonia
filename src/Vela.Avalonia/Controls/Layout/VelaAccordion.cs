using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Motion;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Measures its child at unconstrained vertical height while smoothly springing its own
/// reported height between 0 and natural height (for Accordion / collapsible disclosure).
/// </summary>
public sealed class VelaCollapsePanel : Panel
{
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<VelaCollapsePanel, bool>(nameof(IsExpanded));

    public bool IsExpanded { get => GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }

    private readonly SpringChannel _heightSpring = new(0.0, VelaMotionTokens.Springs.Smooth);
    private readonly SpringChannel _opacitySpring = new(0.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringRunner _runner;
    private readonly Dictionary<Control, IDisposable> _collapsedVisibilityOverrides = new();
    private double _naturalHeight;
    private bool _hasMeasured;
    private bool _childrenCollapsed;
    private bool _pendingExpandAnimation;

    static VelaCollapsePanel()
    {
        IsExpandedProperty.Changed.AddClassHandler<VelaCollapsePanel>((p, _) => p.OnExpandedChanged());
    }

    public VelaCollapsePanel()
    {
        ClipToBounds = true;
        _runner = new SpringRunner(this, OnTick);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _runner.Stop();
    }

    protected override void ChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        base.ChildrenChanged(sender, e);

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            RestoreAllChildVisibilityOverrides();
            if (_childrenCollapsed)
            {
                foreach (var child in Children)
                    ApplyChildCollapsedOverride(child);
            }
            return;
        }

        if (e.OldItems is not null)
        {
            foreach (var item in e.OldItems)
            {
                if (item is Control removed)
                    RestoreChildVisibilityOverride(removed);
            }
        }

        if (_childrenCollapsed && e.NewItems is not null)
        {
            foreach (var item in e.NewItems)
            {
                if (item is Control added)
                    ApplyChildCollapsedOverride(added);
            }
        }
    }

    private void SetChildrenCollapsed(bool collapsed)
    {
        if (_childrenCollapsed == collapsed)
            return;

        _childrenCollapsed = collapsed;
        if (collapsed)
        {
            foreach (var child in Children)
                ApplyChildCollapsedOverride(child);
        }
        else
        {
            RestoreAllChildVisibilityOverrides();
        }
    }

    private void ApplyChildCollapsedOverride(Control child)
    {
        if (_collapsedVisibilityOverrides.ContainsKey(child))
            return;

        var handle = child.SetValue(IsVisibleProperty, false, BindingPriority.Animation);
        if (handle is not null)
            _collapsedVisibilityOverrides[child] = handle;
    }

    private void RestoreChildVisibilityOverride(Control child)
    {
        if (_collapsedVisibilityOverrides.Remove(child, out var handle))
            handle.Dispose();
    }

    private void RestoreAllChildVisibilityOverrides()
    {
        if (_collapsedVisibilityOverrides.Count == 0)
            return;

        foreach (var handle in _collapsedVisibilityOverrides.Values)
            handle.Dispose();
        _collapsedVisibilityOverrides.Clear();
    }

    private void OnExpandedChanged()
    {
        if (IsExpanded)
        {
            SetChildrenCollapsed(false);
            if (!_hasMeasured || _naturalHeight <= 0.0)
            {
                var reduced = VelaMotion.IsReducedMotionEffective(this);
                _pendingExpandAnimation = !reduced;
                if (reduced)
                {
                    _opacitySpring.Jump(1.0);
                    Opacity = 1.0;
                }
                InvalidateMeasure();
                return;
            }
        }

        var targetH = IsExpanded ? _naturalHeight : 0.0;
        var targetO = IsExpanded ? 1.0 : 0.0;

        if (!_hasMeasured || VelaMotion.IsReducedMotionEffective(this))
        {
            _heightSpring.Jump(targetH);
            _opacitySpring.Jump(targetO);
            Opacity = targetO;
            if (!IsExpanded)
                SetChildrenCollapsed(true);
            InvalidateMeasure();
            return;
        }

        _pendingExpandAnimation = false;
        _heightSpring.SetTarget(targetH, VelaMotionTokens.Springs.Smooth);
        _opacitySpring.SetTarget(targetO, VelaMotionTokens.Springs.Snappy);
        _runner.Wake();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // When collapsed and settled, skip measuring/arranging children so heavy subtrees
        // (such as virtualized lists and images inside collapsed accordion items) are not
        // realized until the user actually expands the section.
        if (!IsExpanded && !_heightSpring.IsAnimating && _heightSpring.Value <= 0.01)
        {
            _hasMeasured = true;
            _heightSpring.Jump(0.0);
            _opacitySpring.Jump(0.0);
            Opacity = 0.0;
            SetChildrenCollapsed(true);
            return default;
        }

        SetChildrenCollapsed(false);

        double maxW = 0;
        double maxH = 0;

        foreach (var child in Children)
        {
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            maxW = Math.Max(maxW, child.DesiredSize.Width);
            maxH = Math.Max(maxH, child.DesiredSize.Height);
        }

        _naturalHeight = maxH;
        if (!_hasMeasured)
        {
            _hasMeasured = true;
            _heightSpring.Jump(IsExpanded ? maxH : 0.0);
            _opacitySpring.Jump(IsExpanded ? 1.0 : 0.0);
            Opacity = IsExpanded ? 1.0 : 0.0;
        }
        else if (_pendingExpandAnimation && IsExpanded)
        {
            _pendingExpandAnimation = false;
            _heightSpring.SetTarget(maxH, VelaMotionTokens.Springs.Smooth);
            _opacitySpring.SetTarget(1.0, VelaMotionTokens.Springs.Snappy);
            _runner.Wake();
        }
        else if (IsExpanded && Math.Abs(_heightSpring.Target - maxH) > 0.5)
        {
            if (_heightSpring.IsAnimating)
                _heightSpring.SetTarget(maxH, VelaMotionTokens.Springs.Smooth);
            else
                _heightSpring.Jump(maxH);
        }

        var reportedH = Math.Max(0.0, _heightSpring.Value);
        return new Size(Math.Min(maxW, availableSize.Width), reportedH);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_childrenCollapsed)
            return finalSize;

        foreach (var child in Children)
            child.Arrange(new Rect(0, 0, finalSize.Width, _naturalHeight));
        return finalSize;
    }

    private bool OnTick(double dt)
    {
        var active = _heightSpring.Step(dt);
        active |= _opacitySpring.Step(dt);
        Opacity = Math.Clamp(_opacitySpring.Value, 0.0, 1.0);
        if (!active && !IsExpanded && _heightSpring.Value <= 0.01)
            SetChildrenCollapsed(true);
        InvalidateMeasure();
        return active;
    }
}

/// <summary>
/// Port of Arc UI's Accordion item: hairline divider, spring-rotating chevron, and spring height disclosure.
/// </summary>
[PseudoClasses(":expanded")]
[TemplatePart("PART_Chevron", typeof(PathIcon))]
[TemplatePart("PART_Trigger", typeof(Button))]
public class VelaAccordionItem : HeaderedContentControl
{
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<VelaAccordionItem, bool>(nameof(IsExpanded), false, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<Thickness> HeaderPaddingProperty =
        AvaloniaProperty.Register<VelaAccordionItem, Thickness>(nameof(HeaderPadding), new Thickness(0, 13));

    public bool IsExpanded { get => GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }
    public Thickness HeaderPadding { get => GetValue(HeaderPaddingProperty); set => SetValue(HeaderPaddingProperty, value); }

    protected override Type StyleKeyOverride => typeof(VelaAccordionItem);

    private readonly SpringChannel _chevronAngle = new(0.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringRunner _runner;
    private Button? _trigger;
    private RotateTransform? _chevronRotate;
    private bool _triggerHandlersAttached;

    static VelaAccordionItem()
    {
        IsExpandedProperty.Changed.AddClassHandler<VelaAccordionItem>((item, _) => item.OnExpandedChanged());
    }

    public VelaAccordionItem()
    {
        _runner = new SpringRunner(this, OnTick);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        DetachTriggerHandlers();

        _trigger = e.NameScope.Find<Button>("PART_Trigger");
        var chevron = e.NameScope.Find<PathIcon>("PART_Chevron");

        if (chevron is not null)
        {
            _chevronRotate = new RotateTransform(IsExpanded ? 180.0 : 0.0);
            chevron.RenderTransformOrigin = RelativePoint.Center;
            chevron.RenderTransform = _chevronRotate;
        }

        AttachTriggerHandlers();

        _chevronAngle.Jump(IsExpanded ? 180.0 : 0.0);
        PseudoClasses.Set(":expanded", IsExpanded);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AttachTriggerHandlers();
        var target = IsExpanded ? 180.0 : 0.0;
        _chevronAngle.Jump(target);
        if (_chevronRotate is not null)
            _chevronRotate.Angle = target;
        PseudoClasses.Set(":expanded", IsExpanded);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _runner.Stop();
        DetachTriggerHandlers();
    }

    private void AttachTriggerHandlers()
    {
        if (_triggerHandlersAttached || _trigger is null)
            return;

        _trigger.Click += OnTriggerClick;
        _triggerHandlersAttached = true;
    }

    private void DetachTriggerHandlers()
    {
        if (!_triggerHandlersAttached || _trigger is null)
        {
            _triggerHandlersAttached = false;
            return;
        }

        _trigger.Click -= OnTriggerClick;
        _triggerHandlersAttached = false;
    }

    private void OnTriggerClick(object? sender, RoutedEventArgs e)
    {
        IsExpanded = !IsExpanded;
    }

    private void OnExpandedChanged()
    {
        PseudoClasses.Set(":expanded", IsExpanded);

        if (IsExpanded && this.FindAncestorOfType<VelaAccordion>() is { AllowMultiple: false } accordion)
        {
            accordion.CollapseOthers(this);
        }

        var target = IsExpanded ? 180.0 : 0.0;
        if (VelaMotion.IsReducedMotionEffective(this))
        {
            _chevronAngle.Jump(target);
            if (_chevronRotate is not null) _chevronRotate.Angle = target;
            return;
        }

        _chevronAngle.SetTarget(target, VelaMotionTokens.Springs.Snappy);
        _runner.Wake();
    }

    private bool OnTick(double dt)
    {
        var active = _chevronAngle.Step(dt);
        if (_chevronRotate is not null)
            _chevronRotate.Angle = _chevronAngle.Value;
        return active;
    }
}

/// <summary>
/// Groups <see cref="VelaAccordionItem"/> instances with optional single-open enforcement.
/// </summary>
public class VelaAccordion : ItemsControl
{
    public static readonly StyledProperty<bool> AllowMultipleProperty =
        AvaloniaProperty.Register<VelaAccordion, bool>(nameof(AllowMultiple), false);

    public bool AllowMultiple { get => GetValue(AllowMultipleProperty); set => SetValue(AllowMultipleProperty, value); }

    protected override Type StyleKeyOverride => typeof(VelaAccordion);

    internal void CollapseOthers(VelaAccordionItem active)
    {
        for (var i = 0; i < ItemCount; i++)
        {
            if (ContainerFromIndex(i) is VelaAccordionItem item && !ReferenceEquals(item, active) && item.IsExpanded)
                item.IsExpanded = false;
            else if (Items[i] is VelaAccordionItem directItem && !ReferenceEquals(directItem, active) && directItem.IsExpanded)
                directItem.IsExpanded = false;
        }
    }
}
