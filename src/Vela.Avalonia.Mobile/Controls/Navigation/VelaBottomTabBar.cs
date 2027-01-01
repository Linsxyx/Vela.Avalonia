using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

public enum VelaBottomTabBarVariant
{
    Docked,
    Floating,
}

/// <summary>A touch destination with an optional selected glyph and notification badge.</summary>
[PseudoClasses(":selected")]
[TemplatePart("PART_Badge", typeof(Control))]
[TemplatePart("PART_Icon", typeof(Control))]
[TemplatePart("PART_Item", typeof(Control))]
[TemplatePart("PART_Label", typeof(Control))]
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
    private Control? _item;
    private Control? _icon;
    private Control? _label;
    private Control? _badge;
    private readonly TranslateTransform _iconOffset = new();
    private double _minimize;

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

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _item = e.NameScope.Find<Control>("PART_Item");
        _label = e.NameScope.Find<Control>("PART_Label");
        _badge = e.NameScope.Find<Control>("PART_Badge");
        _icon = e.NameScope.Find<Control>("PART_Icon");
        if (_icon is not null)
            _icon.RenderTransform = _iconOffset;
        ApplyMinimize(_minimize);
    }

    private void UpdateIcon()
    {
        SetAndRaise(EffectiveIconProperty, ref _effectiveIcon, IsSelected ? SelectedIcon ?? Icon : Icon);
        ApplyMinimize(_minimize);
    }

    internal double IconCenterX(Visual track) =>
        _icon is { IsVisible: true } && _icon.TranslatePoint(new Rect(_icon.Bounds.Size).Center, track) is { } center
            ? center.X : Bounds.Center.X;

    internal void ApplyMinimize(double progress)
    {
        _minimize = progress;
        var fade = Math.Max(0, 1 - progress * 1.8);
        if (_item is not null)
        {
            var itemOpacity = IsSelected ? 1 : fade;
            if (_item.Opacity != itemOpacity)
                _item.Opacity = itemOpacity;
        }
        if (_label is not null)
        {
            var labelOpacity = EffectiveIcon is null ? 1 : fade;
            if (_label.Opacity != labelOpacity)
                _label.Opacity = labelOpacity;
            var offsetY = progress * (_label.Bounds.Height * 0.5 + 1);
            if (_iconOffset.Y != offsetY)
                _iconOffset.Y = offsetY;
        }
        if (_badge is not null && _badge.Opacity != fade)
            _badge.Opacity = fade;
    }
}

/// <summary>
/// Equal-width bottom destinations with a shared spring indicator. Bind
/// <see cref="HideProgress"/> to the expansion progress of a persistent sheet.
/// </summary>
[PseudoClasses(":floating")]
[TemplatePart("PART_Clip", typeof(Border))]
[TemplatePart("PART_Expand", typeof(Button))]
[TemplatePart("PART_Indicator", typeof(Border))]
[TemplatePart("PART_Items", typeof(Panel))]
[TemplatePart("PART_Lens", typeof(Border))]
[TemplatePart("PART_OrbSurface", typeof(Border))]
[TemplatePart("PART_Pill", typeof(Control))]
[TemplatePart("PART_Rim", typeof(Border))]
[TemplatePart("PART_Root", typeof(Control))]
[TemplatePart("PART_Row", typeof(Control))]
[TemplatePart("PART_SafeArea", typeof(VelaSafeArea))]
[TemplatePart("PART_Surface", typeof(Border))]
[TemplatePart("PART_Track", typeof(Control))]
[TemplatePart("PART_TrailingOrb", typeof(Control))]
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

    public static readonly StyledProperty<bool> IsMinimizedProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, bool>(nameof(IsMinimized), defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<VelaBottomTabBar, double> MinimizeProgressProperty =
        AvaloniaProperty.RegisterDirect<VelaBottomTabBar, double>(nameof(MinimizeProgress), bar => bar.MinimizeProgress);

    public static readonly StyledProperty<object?> TrailingOrbContentProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, object?>(nameof(TrailingOrbContent));

    public static readonly StyledProperty<bool> IsTrailingOrbVisibleProperty =
        AvaloniaProperty.Register<VelaBottomTabBar, bool>(nameof(IsTrailingOrbVisible), true);

    public bool IsMinimized { get => GetValue(IsMinimizedProperty); set => SetValue(IsMinimizedProperty, value); }
    public double MinimizeProgress => _minimizeProgress;
    public object? TrailingOrbContent { get => GetValue(TrailingOrbContentProperty); set => SetValue(TrailingOrbContentProperty, value); }
    public bool IsTrailingOrbVisible { get => GetValue(IsTrailingOrbVisibleProperty); set => SetValue(IsTrailingOrbVisibleProperty, value); }

    public VelaBottomTabBarVariant Variant { get => GetValue(VariantProperty); set => SetValue(VariantProperty, value); }
    public VelaSurfaceMaterial SurfaceMaterial { get => GetValue(SurfaceMaterialProperty); set => SetValue(SurfaceMaterialProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public VelaBottomTabItem? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public double HideProgress { get => GetValue(HideProgressProperty); set => SetValue(HideProgressProperty, value); }
    public bool ApplyBottomSafeArea { get => GetValue(ApplyBottomSafeAreaProperty); set => SetValue(ApplyBottomSafeAreaProperty, value); }

    [Content]
    public ObservableCollection<VelaBottomTabItem> Items { get; } = new();

    private readonly SpringGlideTrack _indicator;
    private readonly MobileSpring _minimize;
    private readonly MobileSpring _bloom;
    private readonly MobileDrag _scrub;
    private readonly ScaleTransform _scale = new(1, 1);
    private readonly TranslateTransform _trackOffset = new();
    private readonly TranslateTransform _translate = new();
    private Control? _row;
    private Control? _pill;
    private Control? _track;
    private Control? _orb;
    private Button? _expand;
    private Border? _orbSurface;
    private Border? _clip;
    private Border? _rim;
    private Border? _lens;
    private double _minimizeProgress;
    private double _cachedIconCenterX = double.NaN;
    private VelaBottomTabItem? _cachedIconItem;
    private double _cachedTrackWidth = double.NaN;
    private double _scrubStart;
    private VelaBottomTabItem? _priorSelection;
    private bool _scrubbing;
    private Panel? _items;
    private Border? _surface;
    private VelaSafeArea? _safeArea;
    private Control? _root;
    private bool _syncing;

    public VelaBottomTabBar()
    {
        _indicator = new SpringGlideTrack(this, VelaMotionTokens.Springs.Snappy);
        _minimize = new MobileSpring(this, ApplyMinimize);
        _bloom = new MobileSpring(this, value => _scale.ScaleX = _scale.ScaleY = 1 + 0.07 * value);
        _scrub = new MobileDrag(this, true, BeginScrub, Scrub, EndScrub);
        Items.CollectionChanged += (_, _) => RebuildItems();
        AddHandler(Button.ClickEvent, OnItemClick);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_row is not null)
            _row.SizeChanged -= OnRowSizeChanged;
        if (_expand is not null)
            _expand.Click -= Expand;
        if (_items is not null)
        {
            _items.SizeChanged -= OnItemsSizeChanged;
            _items.Children.Clear();
        }

        _root = e.NameScope.Find<Control>("PART_Root");
        if (_root is not null)
            _root.RenderTransform = _translate;
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _row = e.NameScope.Find<Control>("PART_Row");
        _pill = e.NameScope.Find<Control>("PART_Pill");
        _track = e.NameScope.Find<Control>("PART_Track");
        _clip = e.NameScope.Find<Border>("PART_Clip");
        _rim = e.NameScope.Find<Border>("PART_Rim");
        _orb = e.NameScope.Find<Control>("PART_TrailingOrb");
        _orbSurface = e.NameScope.Find<Border>("PART_OrbSurface");
        _expand = e.NameScope.Find<Button>("PART_Expand");
        _lens = e.NameScope.Find<Border>("PART_Lens");
        if (_row is not null)
            _row.SizeChanged += OnRowSizeChanged;
        if (_track is not null)
            _track.RenderTransform = _trackOffset;
        if (_expand is not null)
            _expand.Click += Expand;
        if (_lens is not null)
            _lens.RenderTransform = _scale;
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
        {
            UpdateTranslation();
            if (HideProgress > 0)
                _scrub.Cancel();
            if (change.Property == BoundsProperty)
                UpdateLayoutParts();
        }
        else if (change.Property == VariantProperty || change.Property == SurfaceMaterialProperty || change.Property == ApplyBottomSafeAreaProperty)
            UpdateChrome();
        else if (change.Property == TrailingOrbContentProperty || change.Property == IsTrailingOrbVisibleProperty)
            UpdateLayoutParts();
        else if (change.Property == IsMinimizedProperty)
        {
            _scrub.Cancel();
            _minimize.Animate(IsMinimized && Variant == VelaBottomTabBarVariant.Floating ? 1 : 0);
        }
        else if (!_syncing && change.Property == SelectedIndexProperty)
            Select(SelectedIndex, true);
        else if (!_syncing && change.Property == SelectedItemProperty)
            Select(SelectedItem is null ? -1 : Items.IndexOf(SelectedItem), true);
    }

    private void UpdateTranslation()
    {
        var progress = HideProgress;
        _translate.Y = progress * (Bounds.Height + 8);
        var visible = progress < 0.999;
        if (_root is null || _root.IsVisible == visible)
            return;

        _root.IsHitTestVisible = _root.IsVisible = visible;
        if (_surface is not null)
            _surface.IsVisible = visible;
        if (visible)
            UpdateLayoutParts();
        else if (_orbSurface is not null)
            _orbSurface.IsVisible = false;
    }

    private void UpdateChrome()
    {
        var floating = Variant == VelaBottomTabBarVariant.Floating;
        PseudoClasses.Set(":floating", floating);
        if (_safeArea is not null)
            _safeArea.Edges = ApplyBottomSafeArea ? VelaSafeAreaEdges.Bottom : VelaSafeAreaEdges.None;
        MobileChrome.ApplySurface(_surface, SurfaceMaterial, floating ? new CornerRadius(31) : default, MobileChrome.IsMobile, suppressShadow: floating);
        MobileChrome.ApplySurface(_orbSurface, SurfaceMaterial, new CornerRadius(28), MobileChrome.IsMobile, suppressShadow: true);
        if (_lens is not null)
        {
            _lens.Child = SurfaceMaterial == VelaSurfaceMaterial.LiquidGlass
                ? VelaSurfaceRegistry.CreateLens(new VelaLensRequest { CornerRadius = new CornerRadius(24) }) : null;
            if (_lens.Child is { } lens)
                lens.IsVisible = _scrubbing;
        }
        if (_rim is not null)
            _rim.IsVisible = floating;
        if (!floating)
            _minimize.Jump(0);
        else if (IsMinimized && _minimize.Target != 1)
            _minimize.Animate(1);
        UpdateLayoutParts();
    }

    private void Expand(object? sender, RoutedEventArgs e) => SetCurrentValue(IsMinimizedProperty, false);

    private void OnRowSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateLayoutParts();

    private void ApplyMinimize(double value)
    {
        if (SetAndRaise(MinimizeProgressProperty, ref _minimizeProgress, Math.Clamp(value, 0, 1)))
            UpdateLayoutParts();
    }

    private void UpdateLayoutParts()
    {
        if (HideProgress >= 0.999 || _row is null || _pill is null || _track is null || _orb is null || _clip is null || _rim is null)
            return;

        var floating = Variant == VelaBottomTabBarVariant.Floating;
        var p = MinimizeProgress;
        var showOrb = floating && IsTrailingOrbVisible && TrailingOrbContent is not null;
        if (_orb.IsVisible != showOrb)
            _orb.IsVisible = showOrb;
        if (_orbSurface is not null && _orbSurface.IsVisible != showOrb)
            _orbSurface.IsVisible = showOrb;
        var width = Math.Max(0, _row.Bounds.Width - (showOrb ? 64 : 0));
        var height = double.Lerp(_row.Bounds.Height, 56, p);
        if (showOrb)
            MobileChrome.SetMargin(_orb, new Thickness(0, 0, 0, Math.Max(0, (height - 56) / 2)));
        MobileChrome.SetWidth(_pill, double.Lerp(width, Math.Min(width, 56), p));
        MobileChrome.SetHeight(_pill, height);
        var radius = floating ? new CornerRadius(height / 2) : default;
        if (MobileChrome.Changed(_clip.CornerRadius, radius))
            _clip.CornerRadius = _rim.CornerRadius = radius;
        MobileChrome.SetRadius(_surface, _clip.CornerRadius);
        if (_surface is not null)
            MobileChrome.SetMargin(_surface, new Thickness(0, 0, 0, floating ? 0 : -(_safeArea?.Padding.Bottom ?? 0)));

        // Keep the full track laid out at its original width. Only its window
        // shrinks, bringing the selected glyph to the center of the orb.
        MobileChrome.SetWidth(_track, width);
        MobileChrome.SetHeight(_track, height);
        if (p > 0 && SelectedItem is not null)
        {
            if (!ReferenceEquals(_cachedIconItem, SelectedItem) || _cachedTrackWidth != width || double.IsNaN(_cachedIconCenterX))
            {
                _cachedIconCenterX = SelectedItem.IconCenterX(_track);
                _cachedIconItem = SelectedItem;
                _cachedTrackWidth = width;
            }
            var targetX = p * (28 - _cachedIconCenterX);
            if (_trackOffset.X != targetX)
                _trackOffset.X = targetX;
        }
        else
        {
            _cachedIconCenterX = double.NaN;
            _cachedIconItem = null;
            if (_trackOffset.X != 0)
                _trackOffset.X = 0;
        }
        if (_track.IsHitTestVisible != (p < 0.5))
        {
            _track.IsHitTestVisible = p < 0.5;
            KeyboardNavigation.SetTabNavigation(_track, p < 0.5 ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
        }
        if (_expand is not null && _expand.IsVisible != (p >= 0.5))
            _expand.IsVisible = p >= 0.5;
        if (_lens is not null)
            _lens.Opacity = 1 - p;
        for (var i = 0; i < Items.Count; i++)
            Items[i].ApplyMinimize(p);
    }

    private bool BeginScrub(Point origin, Visual? source, double distance)
    {
        if (_items is null || Items.Count < 2 || HideProgress > 0 || MinimizeProgress > 0 || _items.Bounds.Width <= 0 ||
            this.TranslatePoint(origin, _items) is not { } point || !new Rect(_items.Bounds.Size).Contains(point))
            return false;
        _scrubbing = true;
        _scrubStart = point.X;
        _priorSelection = SelectedItem;
        if (_lens?.Child is { } lens)
            lens.IsVisible = true;
        _bloom.Animate(1);
        return true;
    }

    private void Scrub(double distance)
    {
        if (_items is null || Items.Count == 0)
            return;
        var cell = _items.Bounds.Width / Items.Count;
        var width = Math.Min(72, cell - 8);
        if (width <= 0)
            return;
        var x = Math.Clamp(_scrubStart + distance, width / 2, _items.Bounds.Width - width / 2);
        var item = Items[(int)(x / cell)];
        if (item.IsEffectivelyEnabled)
            SetCurrentValue(SelectedItemProperty, item);
        _indicator.MoveTo(new Rect(x - width / 2, 0, width, 48), false);
    }

    private void EndScrub(double velocity, bool cancelled)
    {
        if (cancelled && (_priorSelection is null || Items.Contains(_priorSelection)))
            SetCurrentValue(SelectedItemProperty, _priorSelection);
        _priorSelection = null;
        _scrubbing = false;
        if (_lens?.Child is { } lens)
            lens.IsVisible = false;
        _bloom.Animate(0);
        UpdateIndicator(true);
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
        UpdateLayoutParts();
        if (!_scrubbing)
            UpdateIndicator(animate);
    }

    private void OnItemsSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateLayoutParts();
        UpdateIndicator(false);
    }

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
