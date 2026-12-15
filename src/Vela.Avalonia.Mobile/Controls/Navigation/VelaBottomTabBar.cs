using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Metadata;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

public enum VelaBottomTabBarVariant
{
    Docked,
    Floating,
}

/// <summary>A touch destination with an optional selected glyph and notification badge.</summary>
[PseudoClasses(":selected")]
public class VelaBottomTabItem : Button
{
    public static readonly StyledProperty<string?> HeaderProperty =
        AvaloniaProperty.Register<VelaBottomTabItem, string?>(nameof(Header));

    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<VelaBottomTabItem, Geometry?>(nameof(Icon));

    public static readonly StyledProperty<Geometry?> SelectedIconProperty =
        AvaloniaProperty.Register<VelaBottomTabItem, Geometry?>(nameof(SelectedIcon));

    public static readonly StyledProperty<object?> BadgeProperty =
        AvaloniaProperty.Register<VelaBottomTabItem, object?>(nameof(Badge));

    public static readonly DirectProperty<VelaBottomTabItem, bool> IsSelectedProperty =
        AvaloniaProperty.RegisterDirect<VelaBottomTabItem, bool>(nameof(IsSelected), o => o.IsSelected);

    public static readonly DirectProperty<VelaBottomTabItem, Geometry?> EffectiveIconProperty =
        AvaloniaProperty.RegisterDirect<VelaBottomTabItem, Geometry?>(nameof(EffectiveIcon), o => o.EffectiveIcon);

    public string? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public Geometry? Icon { get => GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public Geometry? SelectedIcon { get => GetValue(SelectedIconProperty); set => SetValue(SelectedIconProperty, value); }
    public object? Badge { get => GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    public Geometry? EffectiveIcon => _effectiveIcon;

    private Geometry? _effectiveIcon;
    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;
        internal set
        {
            if (SetAndRaise(IsSelectedProperty, ref _isSelected, value))
            {
                PseudoClasses.Set(":selected", value);
                UpdateIcon();
            }
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconProperty || change.Property == SelectedIconProperty)
            UpdateIcon();
    }

    private void UpdateIcon() => SetAndRaise(EffectiveIconProperty, ref _effectiveIcon, IsSelected ? SelectedIcon ?? Icon : Icon);
}

/// <summary>
/// Equal-width bottom destinations with a shared spring indicator. Bind
/// <see cref="HideProgress"/> to the expansion progress of a persistent sheet.
/// </summary>
[PseudoClasses(":floating")]
public class VelaBottomTabBar : TemplatedControl
{
    public static readonly StyledProperty<VelaBottomTabBarVariant> VariantProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, VelaBottomTabBarVariant>(nameof(Variant));

    public static readonly StyledProperty<VelaSurfaceMaterial> SurfaceMaterialProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, VelaSurfaceMaterial>(nameof(SurfaceMaterial));

    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, int>(nameof(SelectedIndex), 0, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<VelaBottomTabItem?> SelectedItemProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, VelaBottomTabItem?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> HideProgressProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, double>(nameof(HideProgress), validate: double.IsFinite,
            coerce: (_, value) => Math.Clamp(value, 0, 1));

    public static readonly StyledProperty<bool> ApplyBottomSafeAreaProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, bool>(nameof(ApplyBottomSafeArea), true);

    public VelaBottomTabBarVariant Variant { get => GetValue(VariantProperty); set => SetValue(VariantProperty, value); }
    public VelaSurfaceMaterial SurfaceMaterial { get => GetValue(SurfaceMaterialProperty); set => SetValue(SurfaceMaterialProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public VelaBottomTabItem? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public double HideProgress { get => GetValue(HideProgressProperty); set => SetValue(HideProgressProperty, value); }
    public bool ApplyBottomSafeArea { get => GetValue(ApplyBottomSafeAreaProperty); set => SetValue(ApplyBottomSafeAreaProperty, value); }

    [Content]
    public ObservableCollection<VelaBottomTabItem> Items { get; } = new();

    private readonly SpringGlideTrack _indicator;
    private readonly TranslateTransform _translate = new();
    private Panel? _items;
    private Border? _surface;
    private VelaSafeArea? _safeArea;
    private Control? _root;
    private bool _syncing;

    public VelaBottomTabBar()
    {
        _indicator = new SpringGlideTrack(this);
        Items.CollectionChanged += (_, _) => RebuildItems();
        AddHandler(Button.ClickEvent, OnItemClick);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_items is not null)
        {
            _items.SizeChanged -= OnItemsSizeChanged;
            _items.Children.Clear();
        }

        _root = e.NameScope.Find<Control>("PART_Root");
        if (_root is not null)
            _root.RenderTransform = _translate;
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _safeArea = e.NameScope.Find<VelaSafeArea>("PART_SafeArea");
        _items = e.NameScope.Find<Panel>("PART_Items");
        if (_items is not null)
            _items.SizeChanged += OnItemsSizeChanged;
        _indicator.AttachIndicator(e.NameScope.Find<Border>("PART_Indicator"));
        UpdateChrome();
        UpdateTranslation();
        RebuildItems();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateIndicator(false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _indicator.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HideProgressProperty || change.Property == BoundsProperty)
            UpdateTranslation();
        else if (change.Property == VariantProperty || change.Property == SurfaceMaterialProperty || change.Property == ApplyBottomSafeAreaProperty)
            UpdateChrome();
        else if (!_syncing && change.Property == SelectedIndexProperty)
            Select(SelectedIndex, true);
        else if (!_syncing && change.Property == SelectedItemProperty)
            Select(SelectedItem is null ? -1 : Items.IndexOf(SelectedItem), true);
    }

    private void UpdateTranslation()
    {
        _translate.Y = HideProgress * (Bounds.Height + 8);
        if (_root is not null)
            _root.IsHitTestVisible = HideProgress < 1;
    }

    private void UpdateChrome()
    {
        var floating = Variant == VelaBottomTabBarVariant.Floating;
        PseudoClasses.Set(":floating", floating);
        if (_safeArea is not null)
            _safeArea.Edges = ApplyBottomSafeArea ? VelaSafeAreaEdges.Bottom : VelaSafeAreaEdges.None;
        MobileChrome.ApplySurface(_surface, SurfaceMaterial, floating ? new CornerRadius(30) : default);
    }

    private void RebuildItems()
    {
        if (_items is not null)
        {
            _items.Children.Clear();
            foreach (var item in Items)
                _items.Children.Add(item);
        }

        var index = SelectedItem is null ? -1 : Items.IndexOf(SelectedItem);
        // Bindings can supply either selection property before XAML has added the
        // corresponding destination. Preserve it until the collection is ready.
        if (_items is null && index < 0 && (SelectedItem is { IsSelected: false } ||
            (SelectedItem is null && SelectedIndex >= Items.Count)))
            return;

        if (index < 0 && SelectedItem is { } removed)
            removed.IsSelected = false;
        Select(index >= 0 ? index : Math.Min(SelectedIndex, Items.Count - 1), false);
    }

    private void OnItemClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is VelaBottomTabItem item && Items.Contains(item))
            SetCurrentValue(SelectedItemProperty, item);
    }

    private void Select(int index, bool animate)
    {
        if (Items.Count == 0 && _items is null)
            return;

        _syncing = true;
        try
        {
            var item = index >= 0 && index < Items.Count ? Items[index] : null;
            SetCurrentValue(SelectedItemProperty, item);
            SetCurrentValue(SelectedIndexProperty, item is null ? -1 : index);
            foreach (var tab in Items)
                tab.IsSelected = tab == item;
        }
        finally
        {
            _syncing = false;
        }
        UpdateIndicator(animate);
    }

    private void OnItemsSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateIndicator(false);

    private void UpdateIndicator(bool animate)
    {
        if (_items is null || SelectedItem is null || Items.Count == 0)
        {
            _indicator.Hide(resetPosition: true, animate: false);
            return;
        }

        var cell = _items.Bounds.Width / Items.Count;
        var width = Math.Min(72, cell - 8);
        _indicator.MoveTo(new Rect(cell * (SelectedIndex + 0.5) - width / 2, 0, width, 48), animate);
    }
}
