using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Threading;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Motion;

namespace Vela.Avalonia.Gallery.Showcase;

/// <summary>
/// Event arguments raised when a card inside <see cref="VelaMorphCollection"/> is clicked / invoked.
/// </summary>
public sealed class VelaMorphItemInvokedEventArgs : EventArgs
{
    public object Item { get; }
    public int Index { get; }
    public VelaCollectionLayoutMode LayoutMode { get; }

    /// <summary>
    /// Set to <see langword="true"/> to suppress the built-in detail preview overlay when <see cref="VelaMorphCollection.EnableItemPreview"/> is enabled.
    /// </summary>
    public bool Handled { get; set; }

    public VelaMorphItemInvokedEventArgs(object item, int index, VelaCollectionLayoutMode layoutMode)
    {
        Item = item;
        Index = index;
        LayoutMode = layoutMode;
    }
}

/// <summary>
/// High-performance multi-layout collection control with compositor-only FLIP analytical spring morphing
/// across five presentation modes: Grid, Masonry, List, Carousel (3D perspective), and 3D Helix.
/// </summary>
public class VelaMorphCollection : TemplatedControl
{
    private static readonly SpringSpec MorphSpring = SpringSpec.FromVisualDuration(0.42, bounce: 0.04, restDelta: 0.12, restSpeed: 0.6);
    private static readonly SpringSpec HoverSpring = SpringSpec.FromVisualDuration(0.20, bounce: 0.0, restDelta: 0.05, restSpeed: 0.25);
    private static readonly SpringSpec InteractiveFocusSpring = SpringSpec.FromVisualDuration(0.40, bounce: 0.04, restDelta: 0.002, restSpeed: 0.01);
    private static readonly SpringSpec PillSpring = SpringSpec.FromVisualDuration(0.20, bounce: 0.0, restDelta: 0.01, restSpeed: 0.05);
    private static readonly SpringSpec OverlaySpring = SpringSpec.FromVisualDuration(0.26, bounce: 0.0, restDelta: 0.004, restSpeed: 0.02);

    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<VelaMorphCollection, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<VelaCollectionLayoutMode> LayoutModeProperty =
        AvaloniaProperty.Register<VelaMorphCollection, VelaCollectionLayoutMode>(
            nameof(LayoutMode),
            VelaCollectionLayoutMode.Grid,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<VelaMorphCollection, IDataTemplate?>(nameof(ItemTemplate));

    public static readonly StyledProperty<Func<object, double>?> AspectRatioSelectorProperty =
        AvaloniaProperty.Register<VelaMorphCollection, Func<object, double>?>(nameof(AspectRatioSelector));

    public static readonly StyledProperty<bool> ShowToolbarProperty =
        AvaloniaProperty.Register<VelaMorphCollection, bool>(nameof(ShowToolbar), true);

    public static readonly StyledProperty<bool> EnableItemPreviewProperty =
        AvaloniaProperty.Register<VelaMorphCollection, bool>(nameof(EnableItemPreview), true);

    public static readonly StyledProperty<double> StageHeightProperty =
        AvaloniaProperty.Register<VelaMorphCollection, double>(nameof(StageHeight), 540.0);

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<VelaMorphCollection, object?>(
            nameof(SelectedItem),
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<int> FocusedIndexProperty =
        AvaloniaProperty.Register<VelaMorphCollection, int>(
            nameof(FocusedIndex),
            0,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<string?> HintTextProperty =
        AvaloniaProperty.Register<VelaMorphCollection, string?>(nameof(HintText));

    public static readonly DirectProperty<VelaMorphCollection, string> EffectiveHintTextProperty =
        AvaloniaProperty.RegisterDirect<VelaMorphCollection, string>(
            nameof(EffectiveHintText),
            o => o.EffectiveHintText);

    public static readonly DirectProperty<VelaMorphCollection, bool> IsPreviewOpenProperty =
        AvaloniaProperty.RegisterDirect<VelaMorphCollection, bool>(
            nameof(IsPreviewOpen),
            o => o.IsPreviewOpen);

    public static readonly DirectProperty<VelaMorphCollection, bool> ShowDeckNavigationProperty =
        AvaloniaProperty.RegisterDirect<VelaMorphCollection, bool>(
            nameof(ShowDeckNavigation),
            o => o.ShowDeckNavigation);

    public static readonly DirectProperty<VelaMorphCollection, string> DeckCounterTextProperty =
        AvaloniaProperty.RegisterDirect<VelaMorphCollection, string>(
            nameof(DeckCounterText),
            o => o.DeckCounterText);

    public event EventHandler<VelaMorphItemInvokedEventArgs>? ItemInvoked;

    private readonly List<object> _items = [];
    private readonly List<double> _aspectRatios = [];
    private readonly List<CardSlot> _slots = [];
    private readonly SpringRunner _runner;

    private readonly SpringChannel _focusSpring = new(0.0, InteractiveFocusSpring);
    private readonly SpringChannel _hoverPillOpacity = new(0.0, PillSpring);
    private readonly SpringChannel _hoverPillX = new(0.0, PillSpring);
    private readonly SpringChannel _hoverPillY = new(0.0, PillSpring);
    private readonly SpringChannel _previewProgress = new(0.0, OverlaySpring);

    private INotifyCollectionChanged? _subscribedCollection;

    // Template parts
    private VelaSegmentedControl? _modeSwitcher;
    private ScrollViewer? _stageScroller;
    private VelaMorphStagePanel? _stagePanel;
    private Border? _stageHost;
    private Border? _hoverPill;
    private TextBlock? _hoverPillTitle;
    private TextBlock? _hoverPillSubtitle;
    private TranslateTransform? _hoverPillTranslate;
    private Border? _previewBackdrop;
    private Border? _previewCard;
    private ScaleTransform? _previewScale;
    private TranslateTransform? _previewTranslate;
    private VelaMorphArtwork? _previewArtwork;
    private ContentPresenter? _previewCustomPresenter;
    private TextBlock? _previewCategory;
    private Border? _previewCategoryBadge;
    private TextBlock? _previewTitle;
    private TextBlock? _previewSubtitle;
    private TextBlock? _previewMeta;
    private TextBlock? _previewDescription;
    private Button? _previewCloseBtn;
    private Button? _previewPrevBtn;
    private Button? _previewNextBtn;
    private Button? _deckPrevBtn;
    private Button? _deckNextBtn;

    private bool _syncingSwitcher;
    private bool _syncingFocusProperty;
    private bool _hasInitialLayout;
    private double _lastStageWidth;
    private double _lastStageHeight;
    private VelaCollectionLayoutMode _lastAppliedMode = VelaCollectionLayoutMode.Grid;
    private int _hoveredIndex = -1;
    private int _previewIndex = -1;
    private bool _isPreviewOpen;
    private string _effectiveHintText = string.Empty;
    private string _deckCounterText = string.Empty;
    private bool _showDeckNavigation;

    // Pointer drag tracking
    private bool _pointerDown;
    private bool _isDragging;
    private IPointer? _capturedPointer;
    private Point _dragStartPoint;
    private Point _lastDragPoint;
    private DateTime _lastDragTime;
    private double _dragVelocityX;
    private double _dragStartFocus;
    private int _pressedCardIndex = -1;

    protected override Type StyleKeyOverride => typeof(VelaMorphCollection);

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public VelaCollectionLayoutMode LayoutMode
    {
        get => GetValue(LayoutModeProperty);
        set => SetValue(LayoutModeProperty, value);
    }

    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public Func<object, double>? AspectRatioSelector
    {
        get => GetValue(AspectRatioSelectorProperty);
        set => SetValue(AspectRatioSelectorProperty, value);
    }

    public bool ShowToolbar
    {
        get => GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    public bool EnableItemPreview
    {
        get => GetValue(EnableItemPreviewProperty);
        set => SetValue(EnableItemPreviewProperty, value);
    }

    public double StageHeight
    {
        get => GetValue(StageHeightProperty);
        set => SetValue(StageHeightProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public int FocusedIndex
    {
        get => GetValue(FocusedIndexProperty);
        set => SetValue(FocusedIndexProperty, value);
    }

    public string? HintText
    {
        get => GetValue(HintTextProperty);
        set => SetValue(HintTextProperty, value);
    }

    public string EffectiveHintText
    {
        get => _effectiveHintText;
        private set => SetAndRaise(EffectiveHintTextProperty, ref _effectiveHintText, value);
    }

    public bool IsPreviewOpen
    {
        get => _isPreviewOpen;
        private set => SetAndRaise(IsPreviewOpenProperty, ref _isPreviewOpen, value);
    }

    public bool ShowDeckNavigation
    {
        get => _showDeckNavigation;
        private set => SetAndRaise(ShowDeckNavigationProperty, ref _showDeckNavigation, value);
    }

    public string DeckCounterText
    {
        get => _deckCounterText;
        private set => SetAndRaise(DeckCounterTextProperty, ref _deckCounterText, value);
    }

    static VelaMorphCollection()
    {
        FocusableProperty.OverrideDefaultValue<VelaMorphCollection>(true);

        ItemsSourceProperty.Changed.AddClassHandler<VelaMorphCollection>((c, _) => c.OnItemsSourceChanged());
        LayoutModeProperty.Changed.AddClassHandler<VelaMorphCollection>((c, _) => c.OnLayoutModeChanged());
        ItemTemplateProperty.Changed.AddClassHandler<VelaMorphCollection>((c, _) => c.RebuildCards());
        AspectRatioSelectorProperty.Changed.AddClassHandler<VelaMorphCollection>((c, _) =>
        {
            c.RefreshAspectRatios();
            c.ApplyModeLayout(animate: true);
        });
        FocusedIndexProperty.Changed.AddClassHandler<VelaMorphCollection>((c, _) => c.OnFocusedIndexChanged());
        HintTextProperty.Changed.AddClassHandler<VelaMorphCollection>((c, _) => c.UpdateEffectiveHint());
    }

    public VelaMorphCollection()
    {
        _runner = new SpringRunner(this, OnSpringTick);
        UpdateEffectiveHint();
    }

    /// <summary>
    /// Steps the focused card by <paramref name="delta"/> in interactive 3D modes (Carousel, Helix) or when preview is open.
    /// </summary>
    public void StepFocus(int delta)
    {
        if (_items.Count == 0 || delta == 0)
            return;

        if (_isPreviewOpen)
        {
            var next = (_previewIndex + delta) % _items.Count;
            if (next < 0) next += _items.Count;
            OpenPreview(next);
            return;
        }

        var currentRounded = Math.Round(_focusSpring.Target);
        var nextTarget = _items.Count < 5
            ? Math.Clamp(currentRounded + delta, 0, _items.Count - 1)
            : currentRounded + delta;

        _focusSpring.SetTarget(nextTarget, InteractiveFocusSpring);
        SyncFocusedIndexFromTarget(nextTarget);
        if (VelaMotion.IsReducedMotionEffective(this))
            UpdateInteractivePosesDirect();
        else
            _runner.Wake();
    }

    /// <summary>
    /// Opens the inline detail preview overlay for the item at <paramref name="index"/>.
    /// </summary>
    public void OpenPreview(int index)
    {
        if (index < 0 || index >= _items.Count)
            return;

        _previewIndex = index;
        SelectedItem = _items[index];
        IsPreviewOpen = true;
        PopulatePreviewContent(_items[index]);

        if (_previewBackdrop is not null)
        {
            _previewBackdrop.IsVisible = true;
            _previewBackdrop.IsHitTestVisible = true;
        }

        _previewProgress.SetTarget(1.0, OverlaySpring);
        if (VelaMotion.IsReducedMotionEffective(this))
            ApplyPreviewVisuals();
        else
            _runner.Wake();
    }

    /// <summary>
    /// Closes the inline detail preview overlay if currently open.
    /// </summary>
    public void ClosePreview()
    {
        if (!_isPreviewOpen && _previewProgress.Value <= 0.001)
            return;

        IsPreviewOpen = false;
        _previewProgress.SetTarget(0.0, OverlaySpring);
        if (VelaMotion.IsReducedMotionEffective(this))
            ApplyPreviewVisuals();
        else
            _runner.Wake();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        UnwireTemplateParts();

        _modeSwitcher = e.NameScope.Find<VelaSegmentedControl>("PART_ModeSwitcher");
        _stageScroller = e.NameScope.Find<ScrollViewer>("PART_StageScroller");
        _stagePanel = e.NameScope.Find<VelaMorphStagePanel>("PART_StagePanel");
        _stageHost = e.NameScope.Find<Border>("PART_StageHost");
        _hoverPill = e.NameScope.Find<Border>("PART_HoverPill");
        _hoverPillTitle = e.NameScope.Find<TextBlock>("PART_HoverPillTitle");
        _hoverPillSubtitle = e.NameScope.Find<TextBlock>("PART_HoverPillSubtitle");
        _previewBackdrop = e.NameScope.Find<Border>("PART_PreviewBackdrop");
        _previewCard = e.NameScope.Find<Border>("PART_PreviewCard");
        _previewArtwork = e.NameScope.Find<VelaMorphArtwork>("PART_PreviewArtwork");
        _previewCustomPresenter = e.NameScope.Find<ContentPresenter>("PART_PreviewCustomPresenter");
        _previewCategory = e.NameScope.Find<TextBlock>("PART_PreviewCategory");
        _previewCategoryBadge = e.NameScope.Find<Border>("PART_PreviewCategoryBadge");
        _previewTitle = e.NameScope.Find<TextBlock>("PART_PreviewTitle");
        _previewSubtitle = e.NameScope.Find<TextBlock>("PART_PreviewSubtitle");
        _previewMeta = e.NameScope.Find<TextBlock>("PART_PreviewMeta");
        _previewDescription = e.NameScope.Find<TextBlock>("PART_PreviewDescription");
        _previewCloseBtn = e.NameScope.Find<Button>("PART_PreviewCloseBtn");
        _previewPrevBtn = e.NameScope.Find<Button>("PART_PreviewPrevBtn");
        _previewNextBtn = e.NameScope.Find<Button>("PART_PreviewNextBtn");
        _deckPrevBtn = e.NameScope.Find<Button>("PART_DeckPrevBtn");
        _deckNextBtn = e.NameScope.Find<Button>("PART_DeckNextBtn");

        if (_modeSwitcher is not null)
        {
            _modeSwitcher.SelectionChanged += OnModeSwitcherSelectionChanged;
            SyncModeSwitcher();
        }

        if (_stageHost is not null)
        {
            _stageHost.PropertyChanged += OnStageHostPropertyChanged;
            _stageHost.AddHandler(PointerPressedEvent, OnStagePointerPressed, RoutingStrategies.Tunnel | RoutingStrategies.Bubble, handledEventsToo: true);
            _stageHost.AddHandler(PointerMovedEvent, OnStagePointerMoved, RoutingStrategies.Tunnel | RoutingStrategies.Bubble, handledEventsToo: true);
            _stageHost.AddHandler(PointerReleasedEvent, OnStagePointerReleased, RoutingStrategies.Tunnel | RoutingStrategies.Bubble, handledEventsToo: true);
            _stageHost.AddHandler(PointerCaptureLostEvent, OnStagePointerCaptureLost, RoutingStrategies.Bubble, handledEventsToo: true);
            _stageHost.AddHandler(PointerWheelChangedEvent, OnStagePointerWheelChanged, RoutingStrategies.Tunnel, handledEventsToo: false);
            _stageHost.PointerExited += OnStagePointerExited;
        }

        if (_hoverPill is not null)
        {
            _hoverPillTranslate = new TranslateTransform();
            _hoverPill.RenderTransform = _hoverPillTranslate;
            _hoverPill.Opacity = 0.0;
            _hoverPill.IsVisible = false;
        }

        if (_previewCard is not null)
        {
            _previewScale = new ScaleTransform(0.94, 0.94);
            _previewTranslate = new TranslateTransform(0, 10);
            _previewCard.RenderTransformOrigin = RelativePoint.Center;
            _previewCard.RenderTransform = new TransformGroup { Children = { _previewScale, _previewTranslate } };
        }

        if (_previewBackdrop is not null)
        {
            _previewBackdrop.PointerPressed += OnPreviewBackdropPointerPressed;
            _previewBackdrop.Opacity = 0.0;
            _previewBackdrop.IsVisible = false;
            _previewBackdrop.IsHitTestVisible = false;
        }

        if (_previewCloseBtn is not null)
            _previewCloseBtn.Click += OnPreviewCloseClick;
        if (_previewPrevBtn is not null)
            _previewPrevBtn.Click += OnPreviewPrevClick;
        if (_previewNextBtn is not null)
            _previewNextBtn.Click += OnPreviewNextClick;
        if (_deckPrevBtn is not null)
            _deckPrevBtn.Click += OnDeckPrevClick;
        if (_deckNextBtn is not null)
            _deckNextBtn.Click += OnDeckNextClick;

        UpdateModeVisualState();
        RebuildCards();
        Dispatcher.UIThread.Post(() => ApplyModeLayout(animate: false), DispatcherPriority.Loaded);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        SubscribeCollectionIfNeeded();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _runner.Stop();
        UnsubscribeCollection();
        ReleasePointerDrag();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Escape && _isPreviewOpen)
        {
            ClosePreview();
            e.Handled = true;
            return;
        }

        if (_isPreviewOpen || IsInteractive3DMode(LayoutMode))
        {
            if (e.Key == Key.Left)
            {
                StepFocus(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Right)
            {
                StepFocus(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && !_isPreviewOpen && _items.Count > 0)
            {
                InvokeCard(VelaMorphLayoutEngine.NormalizeFocusIndex(_focusSpring.Target, _items.Count));
                e.Handled = true;
            }
        }
    }

    private void UnwireTemplateParts()
    {
        if (_modeSwitcher is not null)
            _modeSwitcher.SelectionChanged -= OnModeSwitcherSelectionChanged;

        if (_stageHost is not null)
        {
            _stageHost.PropertyChanged -= OnStageHostPropertyChanged;
            _stageHost.RemoveHandler(PointerPressedEvent, OnStagePointerPressed);
            _stageHost.RemoveHandler(PointerMovedEvent, OnStagePointerMoved);
            _stageHost.RemoveHandler(PointerReleasedEvent, OnStagePointerReleased);
            _stageHost.RemoveHandler(PointerCaptureLostEvent, OnStagePointerCaptureLost);
            _stageHost.RemoveHandler(PointerWheelChangedEvent, OnStagePointerWheelChanged);
            _stageHost.PointerExited -= OnStagePointerExited;
        }

        if (_previewBackdrop is not null)
            _previewBackdrop.PointerPressed -= OnPreviewBackdropPointerPressed;
        if (_previewCloseBtn is not null)
            _previewCloseBtn.Click -= OnPreviewCloseClick;
        if (_previewPrevBtn is not null)
            _previewPrevBtn.Click -= OnPreviewPrevClick;
        if (_previewNextBtn is not null)
            _previewNextBtn.Click -= OnPreviewNextClick;
        if (_deckPrevBtn is not null)
            _deckPrevBtn.Click -= OnDeckPrevClick;
        if (_deckNextBtn is not null)
            _deckNextBtn.Click -= OnDeckNextClick;
    }

    private void OnModeSwitcherSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncingSwitcher || _modeSwitcher is null)
            return;

        var idx = _modeSwitcher.SelectedIndex;
        if (idx >= 0 && idx <= (int)VelaCollectionLayoutMode.Helix)
            LayoutMode = (VelaCollectionLayoutMode)idx;
    }

    private void SyncModeSwitcher()
    {
        if (_modeSwitcher is null)
            return;

        _syncingSwitcher = true;
        try
        {
            _modeSwitcher.SelectedIndex = (int)LayoutMode;
        }
        finally
        {
            _syncingSwitcher = false;
        }
    }

    private void OnItemsSourceChanged()
    {
        UnsubscribeCollection();
        SubscribeCollectionIfNeeded();
        RebuildCards();
    }

    private void SubscribeCollectionIfNeeded()
    {
        if (_subscribedCollection is null && ItemsSource is INotifyCollectionChanged ncc)
        {
            _subscribedCollection = ncc;
            _subscribedCollection.CollectionChanged += OnItemsCollectionChanged;
        }
    }

    private void UnsubscribeCollection()
    {
        if (_subscribedCollection is not null)
        {
            _subscribedCollection.CollectionChanged -= OnItemsCollectionChanged;
            _subscribedCollection = null;
        }
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => RebuildCards();

    private void OnLayoutModeChanged()
    {
        SyncModeSwitcher();
        UpdateModeVisualState();
        UpdateEffectiveHint();
        _hoveredIndex = -1;
        HideHoverPill();

        if (_stageScroller is not null && IsInteractive3DMode(LayoutMode))
            _stageScroller.Offset = Vector.Zero;

        // Start Carousel slightly into the collection so both left and right perspective neighbors are visible immediately
        if (LayoutMode == VelaCollectionLayoutMode.Carousel && _items.Count >= 9 && Math.Abs(_focusSpring.Target) < 0.01)
        {
            var initial = Math.Min(8, _items.Count / 3);
            _focusSpring.Jump(initial);
            SyncFocusedIndexFromTarget(initial);
        }

        ApplyModeLayout(animate: _hasInitialLayout, applyModeStagger: true);
    }

    private void OnFocusedIndexChanged()
    {
        if (_syncingFocusProperty || _items.Count == 0)
            return;

        var clamped = Math.Clamp(FocusedIndex, 0, _items.Count - 1);
        _focusSpring.SetTarget(clamped, InteractiveFocusSpring);
        UpdateDeckCounter();

        if (IsInteractive3DMode(LayoutMode))
        {
            if (VelaMotion.IsReducedMotionEffective(this))
                UpdateInteractivePosesDirect();
            else
                _runner.Wake();
        }
    }

    private void UpdateModeVisualState()
    {
        var interactive = IsInteractive3DMode(LayoutMode);
        ShowDeckNavigation = interactive && _items.Count > 1;
        PseudoClasses.Set(":interactive-stage", interactive);

        if (_stageScroller is not null)
        {
            _stageScroller.VerticalScrollBarVisibility = interactive
                ? ScrollBarVisibility.Disabled
                : ScrollBarVisibility.Auto;
        }

        UpdateDeckCounter();
    }

    private void UpdateEffectiveHint()
    {
        if (!string.IsNullOrWhiteSpace(HintText))
        {
            EffectiveHintText = HintText!;
            return;
        }

        EffectiveHintText = LayoutMode switch
        {
            VelaCollectionLayoutMode.Grid => "Click a card to open it",
            VelaCollectionLayoutMode.Masonry => "Every piece keeps its own proportions",
            VelaCollectionLayoutMode.List => "Each piece with its maker and price",
            VelaCollectionLayoutMode.Carousel => "Drag or swipe, it settles on the nearest card",
            VelaCollectionLayoutMode.Helix => "Drag or scroll to spin the 3D helix",
            _ => "Click a card to open it",
        };
    }

    private void UpdateDeckCounter()
    {
        if (_items.Count == 0)
        {
            DeckCounterText = string.Empty;
            return;
        }

        var idx = VelaMorphLayoutEngine.NormalizeFocusIndex(_focusSpring.Target, _items.Count);
        DeckCounterText = $"{idx + 1} / {_items.Count}";
    }

    private void RebuildCards()
    {
        _items.Clear();
        _aspectRatios.Clear();

        if (ItemsSource is not null)
        {
            foreach (var item in ItemsSource)
            {
                if (item is not null)
                    _items.Add(item);
            }
        }

        RefreshAspectRatios();

        if (_stagePanel is null)
            return;

        foreach (var slot in _slots)
        {
            slot.Card.PointerEntered -= OnCardPointerEntered;
            slot.Card.PointerExited -= OnCardPointerExited;
        }

        _slots.Clear();
        _stagePanel.Children.Clear();

        for (var i = 0; i < _items.Count; i++)
        {
            var card = new VelaMorphCard
            {
                Index = i,
                ItemData = _items[i],
                CustomTemplate = ItemTemplate,
            };
            card.PointerEntered += OnCardPointerEntered;
            card.PointerExited += OnCardPointerExited;

            var slot = new CardSlot(card);
            _slots.Add(slot);
            _stagePanel.Children.Add(card);
        }

        _hoveredIndex = -1;
        _hasInitialLayout = false;
        HideHoverPill();
        UpdateModeVisualState();
        ApplyModeLayout(animate: false);
    }

    private void RefreshAspectRatios()
    {
        _aspectRatios.Clear();
        var selector = AspectRatioSelector;
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            double ratio;
            if (selector is not null)
                ratio = selector(item);
            else if (item is VelaMorphItem morphItem)
                ratio = morphItem.AspectRatio;
            else
                ratio = 1.0;

            _aspectRatios.Add(ratio);
        }
    }

    private void OnStageHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != BoundsProperty || _stageHost is null)
            return;

        var w = _stageHost.Bounds.Width;
        var h = _stageHost.Bounds.Height;
        if (w < 40.0 || h < 40.0)
            return;

        if (Math.Abs(w - _lastStageWidth) > 2.0 || Math.Abs(h - _lastStageHeight) > 2.0)
        {
            // Keep window resize snappy without compounding layout transitions
            ApplyModeLayout(animate: false);
        }
    }

    private (double Width, double Height) GetStageViewportSize()
    {
        var w = _stageHost?.Bounds.Width ?? Bounds.Width;
        if (double.IsNaN(w) || w < 60.0)
            w = 960.0;

        var h = _stageHost?.Bounds.Height ?? StageHeight;
        if (double.IsNaN(h) || h < 60.0)
            h = Math.Max(360.0, StageHeight);

        return (w, h);
    }

    /// <summary>
    /// True FLIP (First-Last-Invert-Play) layout transition:
    /// settles every card's final layout box in a single Arrange pass, then animates strictly via
    /// GPU compositor transforms (Translate, Scale, Rotate3D, Opacity) with zero per-frame layout work.
    /// </summary>
    private void ApplyModeLayout(bool animate, bool applyModeStagger = false)
    {
        if (_stagePanel is null || _slots.Count == 0)
            return;

        var (stageW, stageH) = GetStageViewportSize();
        _lastStageWidth = stageW;
        _lastStageHeight = stageH;

        var result = VelaMorphLayoutEngine.Compute(
            LayoutMode,
            _aspectRatios,
            stageW,
            stageH,
            focusOffset: _focusSpring.Value,
            hoveredIndex: _hoveredIndex);

        var targetContentH = IsInteractive3DMode(LayoutMode)
            ? stageH
            : Math.Max(stageH, result.ContentHeight);

        if (Math.Abs(_stagePanel.MinHeight - targetContentH) > 0.5)
            _stagePanel.MinHeight = targetContentH;

        var shouldSnap = !animate || VelaMotion.IsReducedMotionEffective(this) || !_hasInitialLayout;
        var crossedListBoundary = _hasInitialLayout &&
                                  ((_lastAppliedMode == VelaCollectionLayoutMode.List) != (LayoutMode == VelaCollectionLayoutMode.List));
        _lastAppliedMode = LayoutMode;

        var anyLayoutSizeChanged = false;
        var anySpringStarted = false;

        for (var i = 0; i < _slots.Count && i < result.Poses.Length; i++)
        {
            var slot = _slots[i];
            var pose = result.Poses[i];
            var prevCenterX = slot.CurrentX + slot.Card.LayoutWidth * 0.5;
            var prevCenterY = slot.CurrentY + slot.Card.LayoutHeight * 0.5;
            var prevVisualW = slot.Card.LayoutWidth * slot.CurrentScaleX;
            var prevVisualH = slot.Card.LayoutHeight * slot.CurrentScaleY;
            var prevOpacity = slot.CurrentOpacity;

            slot.BasePose = pose;
            slot.TargetPose = pose;
            slot.Card.ZIndex = pose.ZIndex;
            slot.Card.IsHitTestVisible = pose.IsInteractive;

            // Settle final layout geometry ONCE (zero Arrange calls during flight!)
            if (slot.Card.ApplyLayoutTarget(
                    pose.Width,
                    pose.Height,
                    pose.CornerRadius,
                    pose.ListBlend > 0.5,
                    pose.FooterBlend > 0.5))
            {
                anyLayoutSizeChanged = true;
            }

            if (shouldSnap)
            {
                slot.JumpTo(pose);
                slot.ApplyTransformVisuals();
            }
            else
            {
                var spec = applyModeStagger ? CreateStaggeredMorphSpec(i, _slots.Count) : MorphSpring;
                slot.StartFlipTransition(
                    pose,
                    prevCenterX,
                    prevCenterY,
                    prevVisualW,
                    prevVisualH,
                    prevOpacity,
                    crossedListBoundary,
                    spec);
                slot.ApplyTransformVisuals();
                if (slot.IsAnimating)
                    anySpringStarted = true;
            }
        }

        if (anyLayoutSizeChanged || !_hasInitialLayout)
            _stagePanel.InvalidateArrange();

        _hasInitialLayout = true;

        if (anySpringStarted)
            _runner.Wake();
    }

    private static SpringSpec CreateStaggeredMorphSpec(int index, int count)
    {
        var t = count > 1 ? (double)index / (count - 1) : 0.0;
        var duration = 0.38 + t * 0.09;
        return SpringSpec.FromVisualDuration(duration, bounce: 0.04, restDelta: 0.12, restSpeed: 0.6);
    }

    private bool OnSpringTick(double dt)
    {
        var anyActive = false;

        if (_focusSpring.Step(dt))
        {
            anyActive = true;
            if (IsInteractive3DMode(LayoutMode))
                UpdateInteractivePosesDirect();
        }

        for (var i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (!slot.IsAnimating)
                continue;

            if (slot.Step(dt))
                anyActive = true;

            slot.ApplyTransformVisuals();
        }

        var pillActive = _hoverPillOpacity.Step(dt) | _hoverPillX.Step(dt) | _hoverPillY.Step(dt);
        if (pillActive)
        {
            anyActive = true;
            ApplyHoverPillVisuals();
        }

        if (_previewProgress.Step(dt))
        {
            anyActive = true;
            ApplyPreviewVisuals();
        }
        else if (_previewBackdrop is not null && _previewBackdrop.IsVisible && _previewProgress.Value <= 0.002 && !_isPreviewOpen)
        {
            ApplyPreviewVisuals();
        }

        return anyActive;
    }

    private void UpdateInteractivePosesDirect()
    {
        if (_slots.Count == 0)
            return;

        var (stageW, stageH) = GetStageViewportSize();
        var result = VelaMorphLayoutEngine.Compute(
            LayoutMode,
            _aspectRatios,
            stageW,
            stageH,
            focusOffset: _focusSpring.Value,
            hoveredIndex: _hoveredIndex);

        for (var i = 0; i < _slots.Count && i < result.Poses.Length; i++)
        {
            var slot = _slots[i];
            var pose = result.Poses[i];
            slot.BasePose = pose;
            slot.TargetPose = pose;
            slot.Card.ZIndex = pose.ZIndex;
            slot.Card.IsHitTestVisible = pose.IsInteractive;

            if (!slot.IsModeFlightActive)
            {
                slot.JumpTo(pose);
                slot.ApplyTransformVisuals();
            }
            else
            {
                slot.RetargetTransform(pose, MorphSpring);
            }
        }

        UpdateDeckCounter();
    }

    #region Hover & Masonry Tooltip Pill (Surgical 1-2 card update)

    private void OnCardPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is not VelaMorphCard card || _isDragging || _isPreviewOpen)
            return;

        if (_hoveredIndex == card.Index)
            return;

        var prev = _hoveredIndex;
        _hoveredIndex = card.Index;
        ApplyHoverForIndex(prev, isHovered: false);
        ApplyHoverForIndex(_hoveredIndex, isHovered: true);
        UpdateHoverPillTarget();
    }

    private void OnCardPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is not VelaMorphCard card)
            return;

        if (_hoveredIndex == card.Index)
        {
            var prev = _hoveredIndex;
            _hoveredIndex = -1;
            ApplyHoverForIndex(prev, isHovered: false);
            UpdateHoverPillTarget();
        }
    }

    private void OnStagePointerExited(object? sender, PointerEventArgs e)
    {
        if (_hoveredIndex != -1 && !_isDragging)
        {
            var prev = _hoveredIndex;
            _hoveredIndex = -1;
            ApplyHoverForIndex(prev, isHovered: false);
            HideHoverPill();
        }
    }

    private void ApplyHoverForIndex(int index, bool isHovered)
    {
        if (index < 0 || index >= _slots.Count)
            return;

        var slot = _slots[index];
        if (slot.IsModeFlightActive)
            return;

        var basePose = slot.BasePose;
        var yDelta = LayoutMode switch
        {
            VelaCollectionLayoutMode.Grid => isHovered ? -3.0 : 0.0,
            VelaCollectionLayoutMode.Masonry => isHovered ? -2.5 : 0.0,
            VelaCollectionLayoutMode.List => isHovered ? -1.5 : 0.0,
            VelaCollectionLayoutMode.Carousel => isHovered ? -4.0 : 0.0,
            _ => 0.0,
        };
        var scaleDelta = LayoutMode switch
        {
            VelaCollectionLayoutMode.Grid => isHovered ? 0.015 : 0.0,
            VelaCollectionLayoutMode.Masonry => isHovered ? 0.018 : 0.0,
            VelaCollectionLayoutMode.Carousel => isHovered ? 0.014 : 0.0,
            VelaCollectionLayoutMode.Helix => isHovered ? 0.04 : 0.0,
            _ => 0.0,
        };

        var target = basePose with
        {
            Y = basePose.Y + yDelta,
            ScaleX = basePose.ScaleX + scaleDelta,
            ScaleY = basePose.ScaleY + scaleDelta,
            ZIndex = isHovered && !IsInteractive3DMode(LayoutMode) ? 45 : basePose.ZIndex,
        };

        slot.TargetPose = target;
        slot.Card.ZIndex = target.ZIndex;

        if (VelaMotion.IsReducedMotionEffective(this))
        {
            slot.JumpTo(target);
            slot.ApplyTransformVisuals();
        }
        else
        {
            slot.RetargetTransform(target, HoverSpring);
            _runner.Wake();
        }
    }

    private void UpdateHoverPillTarget()
    {
        if (_hoverPill is null)
            return;

        if (LayoutMode != VelaCollectionLayoutMode.Masonry ||
            _hoveredIndex < 0 ||
            _hoveredIndex >= _slots.Count ||
            _isPreviewOpen)
        {
            HideHoverPill();
            return;
        }

        var item = _items[_hoveredIndex];
        var (title, subtitle) = ExtractHoverText(item);
        if (string.IsNullOrEmpty(title))
        {
            HideHoverPill();
            return;
        }

        if (_hoverPillTitle is not null)
            _hoverPillTitle.Text = title;
        if (_hoverPillSubtitle is not null)
        {
            _hoverPillSubtitle.Text = subtitle;
            _hoverPillSubtitle.IsVisible = !string.IsNullOrEmpty(subtitle);
        }

        var pose = _slots[_hoveredIndex].BasePose;
        var scrollY = _stageScroller?.Offset.Y ?? 0.0;
        var (stageW, _) = GetStageViewportSize();

        _hoverPill.IsVisible = true;
        _hoverPill.Measure(new Size(260, 80));
        var pillW = Math.Max(110, _hoverPill.DesiredSize.Width);
        var pillH = Math.Max(40, _hoverPill.DesiredSize.Height);

        var targetX = Math.Clamp(pose.X + (pose.Width - pillW) * 0.5, 10.0, Math.Max(10.0, stageW - pillW - 10.0));
        var rawY = pose.Y - scrollY - pillH - 6.0;
        var targetY = rawY < 8.0 ? Math.Max(8.0, pose.Y - scrollY + 6.0) : rawY;

        if (_hoverPillOpacity.Value < 0.05)
        {
            _hoverPillX.Jump(targetX);
            _hoverPillY.Jump(targetY + 5.0);
        }

        _hoverPillX.SetTarget(targetX, PillSpring);
        _hoverPillY.SetTarget(targetY, PillSpring);
        _hoverPillOpacity.SetTarget(1.0, PillSpring);

        if (VelaMotion.IsReducedMotionEffective(this))
            ApplyHoverPillVisuals();
        else
            _runner.Wake();
    }

    private void HideHoverPill()
    {
        if (_hoverPill is null)
            return;

        _hoverPillOpacity.SetTarget(0.0, PillSpring);
        if (VelaMotion.IsReducedMotionEffective(this))
            ApplyHoverPillVisuals();
        else if (_hoverPill.IsVisible)
            _runner.Wake();
    }

    private void ApplyHoverPillVisuals()
    {
        if (_hoverPill is null)
            return;

        var op = Math.Clamp(_hoverPillOpacity.Value, 0.0, 1.0);
        _hoverPill.Opacity = op;
        _hoverPill.IsVisible = op > 0.01;
        if (_hoverPillTranslate is not null)
        {
            _hoverPillTranslate.X = _hoverPillX.Value;
            _hoverPillTranslate.Y = _hoverPillY.Value;
        }
    }

    private static (string Title, string Subtitle) ExtractHoverText(object item)
    {
        if (item is VelaMorphItem m)
        {
            var sub = !string.IsNullOrWhiteSpace(m.DetailLine) ? m.DetailLine : m.Subtitle;
            return (m.Title, sub);
        }

        return (item.ToString() ?? string.Empty, string.Empty);
    }

    #endregion

    #region Pointer Drag, Swipe, Wheel & Click

    private void OnStagePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_stageHost is null || _isPreviewOpen || _items.Count == 0)
            return;

        var point = e.GetCurrentPoint(_stageHost);
        if (!point.Properties.IsLeftButtonPressed)
            return;

        if (IsInsideControl(e.Source as Visual, _deckPrevBtn) || IsInsideControl(e.Source as Visual, _deckNextBtn))
            return;

        Focus();

        _pointerDown = true;
        _isDragging = false;
        _dragStartPoint = point.Position;
        _lastDragPoint = point.Position;
        _lastDragTime = DateTime.UtcNow;
        _dragVelocityX = 0.0;
        _dragStartFocus = _focusSpring.Value;
        _pressedCardIndex = FindCardIndexFromSource(e.Source as Visual);

        if (IsInteractive3DMode(LayoutMode))
        {
            _capturedPointer = e.Pointer;
            e.Pointer.Capture(_stageHost);
            _focusSpring.Jump(_focusSpring.Value);
        }
    }

    private void OnStagePointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_pointerDown || _stageHost is null || !IsInteractive3DMode(LayoutMode))
            return;

        var pt = e.GetPosition(_stageHost);
        var dx = pt.X - _dragStartPoint.X;
        var dy = pt.Y - _dragStartPoint.Y;

        if (!_isDragging && (Math.Abs(dx) > 6.0 || Math.Abs(dy) > 6.0))
        {
            _isDragging = true;
            _hoveredIndex = -1;
            HideHoverPill();
        }

        if (!_isDragging)
            return;

        var now = DateTime.UtcNow;
        var dt = Math.Max(0.004, (now - _lastDragTime).TotalSeconds);
        var instantVx = (pt.X - _lastDragPoint.X) / dt;
        _dragVelocityX = _dragVelocityX * 0.65 + instantVx * 0.35;
        _lastDragPoint = pt;
        _lastDragTime = now;

        var pixelsPerCard = LayoutMode == VelaCollectionLayoutMode.Carousel ? 260.0 : 120.0;
        var newFocus = _dragStartFocus - dx / pixelsPerCard;
        if (LayoutMode == VelaCollectionLayoutMode.Helix)
            newFocus -= dy / 220.0;

        if (_items.Count < 5)
        {
            if (newFocus < 0)
                newFocus *= 0.35;
            else if (newFocus > _items.Count - 1)
                newFocus = (_items.Count - 1) + (newFocus - (_items.Count - 1)) * 0.35;
        }

        _focusSpring.Jump(newFocus);
        UpdateInteractivePosesDirect();
    }

    private void OnStagePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_pointerDown)
            return;

        var wasDragging = _isDragging;
        var pressedIdx = _pressedCardIndex;

        ReleasePointerDrag();

        if (!wasDragging)
        {
            if (pressedIdx >= 0 && pressedIdx < _items.Count)
                HandleCardClick(pressedIdx);
            return;
        }

        if (IsInteractive3DMode(LayoutMode))
        {
            var pixelsPerCard = LayoutMode == VelaCollectionLayoutMode.Carousel ? 260.0 : 120.0;
            var velCardsPerSec = -_dragVelocityX / pixelsPerCard;
            var projected = _focusSpring.Value + velCardsPerSec * 0.22;
            var snapped = Math.Round(projected);
            if (_items.Count < 5)
                snapped = Math.Clamp(snapped, 0, _items.Count - 1);

            _focusSpring.SetTarget(snapped, InteractiveFocusSpring, initialVelocity: Math.Clamp(velCardsPerSec, -12.0, 12.0));
            SyncFocusedIndexFromTarget(snapped);
            _runner.Wake();
        }
    }

    private void OnStagePointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (!_pointerDown)
            return;

        ReleasePointerDrag();

        if (IsInteractive3DMode(LayoutMode))
        {
            var snapped = Math.Round(_focusSpring.Value);
            if (_items.Count < 5)
                snapped = Math.Clamp(snapped, 0, _items.Count - 1);

            _focusSpring.SetTarget(snapped, InteractiveFocusSpring);
            SyncFocusedIndexFromTarget(snapped);
            _runner.Wake();
        }
    }

    private void OnStagePointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_isPreviewOpen || !IsInteractive3DMode(LayoutMode) || _items.Count <= 1)
            return;

        var primary = Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y) ? -e.Delta.X : -e.Delta.Y;
        if (Math.Abs(primary) < 0.05)
            return;

        StepFocus(primary > 0 ? 1 : -1);
        e.Handled = true;
    }

    private void ReleasePointerDrag()
    {
        _pointerDown = false;
        _isDragging = false;
        _pressedCardIndex = -1;
        if (_capturedPointer is not null)
        {
            _capturedPointer.Capture(null);
            _capturedPointer = null;
        }
    }

    private void HandleCardClick(int index)
    {
        if (index < 0 || index >= _items.Count)
            return;

        if (IsInteractive3DMode(LayoutMode))
        {
            var delta = VelaMorphLayoutEngine.SignedCircularDelta(index, _focusSpring.Target, _items.Count);
            if (Math.Abs(delta) > 0.35)
            {
                var target = _focusSpring.Target + delta;
                _focusSpring.SetTarget(target, InteractiveFocusSpring);
                SyncFocusedIndexFromTarget(target);
                _runner.Wake();
                return;
            }
        }

        InvokeCard(index);
    }

    private void InvokeCard(int index)
    {
        if (index < 0 || index >= _items.Count)
            return;

        var item = _items[index];
        SelectedItem = item;
        var args = new VelaMorphItemInvokedEventArgs(item, index, LayoutMode);
        ItemInvoked?.Invoke(this, args);

        if (!args.Handled && EnableItemPreview)
            OpenPreview(index);
    }

    private void SyncFocusedIndexFromTarget(double target)
    {
        var normalized = VelaMorphLayoutEngine.NormalizeFocusIndex(target, _items.Count);
        _syncingFocusProperty = true;
        try
        {
            FocusedIndex = normalized;
        }
        finally
        {
            _syncingFocusProperty = false;
        }
        UpdateDeckCounter();
    }

    private static int FindCardIndexFromSource(Visual? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is VelaMorphCard card)
                return card.Index;
            current = current.Parent as Visual;
        }
        return -1;
    }

    private static bool IsInsideControl(Visual? source, Visual? target)
    {
        if (target is null)
            return false;
        var current = source;
        while (current is not null)
        {
            if (ReferenceEquals(current, target))
                return true;
            current = current.Parent as Visual;
        }
        return false;
    }

    private static bool IsInteractive3DMode(VelaCollectionLayoutMode mode)
        => mode is VelaCollectionLayoutMode.Carousel or VelaCollectionLayoutMode.Helix;

    #endregion

    #region Detail Preview Overlay & Deck Buttons

    private void PopulatePreviewContent(object item)
    {
        if (item is VelaMorphItem morph)
        {
            if (_previewArtwork is not null)
            {
                _previewArtwork.Item = morph;
                _previewArtwork.IsVisible = true;
            }
            if (_previewCustomPresenter is not null)
            {
                _previewCustomPresenter.Content = null;
                _previewCustomPresenter.IsVisible = false;
            }
            if (_previewCategory is not null)
                _previewCategory.Text = string.IsNullOrWhiteSpace(morph.Category) ? morph.Kind.ToString() : morph.Category;
            if (_previewCategoryBadge is not null)
                _previewCategoryBadge.IsVisible = !string.IsNullOrWhiteSpace(morph.Category);
            if (_previewTitle is not null)
                _previewTitle.Text = morph.Title;
            if (_previewSubtitle is not null)
                _previewSubtitle.Text = !string.IsNullOrWhiteSpace(morph.DetailLine) ? morph.DetailLine : morph.Subtitle;
            if (_previewMeta is not null)
                _previewMeta.Text = morph.MetaText;
            if (_previewDescription is not null)
                _previewDescription.Text = string.IsNullOrWhiteSpace(morph.Description)
                    ? $"{morph.Title} — {morph.DetailLine}"
                    : morph.Description;
        }
        else
        {
            if (_previewArtwork is not null)
                _previewArtwork.IsVisible = false;
            if (_previewCustomPresenter is not null)
            {
                _previewCustomPresenter.Content = item;
                _previewCustomPresenter.ContentTemplate = ItemTemplate;
                _previewCustomPresenter.IsVisible = true;
            }
            if (_previewCategoryBadge is not null)
                _previewCategoryBadge.IsVisible = false;
            if (_previewTitle is not null)
                _previewTitle.Text = item.ToString() ?? string.Empty;
            if (_previewSubtitle is not null)
                _previewSubtitle.Text = string.Empty;
            if (_previewMeta is not null)
                _previewMeta.Text = string.Empty;
            if (_previewDescription is not null)
                _previewDescription.Text = string.Empty;
        }
    }

    private void ApplyPreviewVisuals()
    {
        if (_previewBackdrop is null)
            return;

        var p = Math.Clamp(_previewProgress.Value, 0.0, 1.0);
        _previewBackdrop.Opacity = p;
        var visible = p > 0.005 || _isPreviewOpen;
        _previewBackdrop.IsVisible = visible;
        _previewBackdrop.IsHitTestVisible = _isPreviewOpen;

        if (_previewScale is not null)
        {
            var s = 0.92 + 0.08 * p;
            _previewScale.ScaleX = s;
            _previewScale.ScaleY = s;
        }

        if (_previewTranslate is not null)
            _previewTranslate.Y = (1.0 - p) * 14.0;
    }

    private void OnPreviewBackdropPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_previewCard is not null && IsInsideControl(e.Source as Visual, _previewCard))
            return;

        ClosePreview();
        e.Handled = true;
    }

    private void OnPreviewCloseClick(object? sender, RoutedEventArgs e) => ClosePreview();
    private void OnPreviewPrevClick(object? sender, RoutedEventArgs e) => StepFocus(-1);
    private void OnPreviewNextClick(object? sender, RoutedEventArgs e) => StepFocus(1);
    private void OnDeckPrevClick(object? sender, RoutedEventArgs e) => StepFocus(-1);
    private void OnDeckNextClick(object? sender, RoutedEventArgs e) => StepFocus(1);

    #endregion

    /// <summary>
    /// Compositor-only FLIP spring state for a single card (zero layout springs).
    /// </summary>
    private sealed class CardSlot
    {
        public VelaMorphCard Card { get; }
        public VelaMorphCardPose BasePose { get; set; }
        public VelaMorphCardPose TargetPose { get; set; }

        private readonly SpringChannel _x = new(0.0, MorphSpring);
        private readonly SpringChannel _y = new(0.0, MorphSpring);
        private readonly SpringChannel _scaleX = new(1.0, MorphSpring);
        private readonly SpringChannel _scaleY = new(1.0, MorphSpring);
        private readonly SpringChannel _rotX = new(0.0, MorphSpring);
        private readonly SpringChannel _rotY = new(0.0, MorphSpring);
        private readonly SpringChannel _rotZ = new(0.0, MorphSpring);
        private readonly SpringChannel _opacity = new(1.0, MorphSpring);
        private readonly SpringChannel _textReveal = new(1.0, MorphSpring);

        public double CurrentX => _x.Value;
        public double CurrentY => _y.Value;
        public double CurrentScaleX => _scaleX.Value;
        public double CurrentScaleY => _scaleY.Value;
        public double CurrentOpacity => _opacity.Value;

        public bool IsModeFlightActive { get; private set; }

        public bool IsAnimating =>
            _x.IsAnimating ||
            _y.IsAnimating ||
            _scaleX.IsAnimating ||
            _scaleY.IsAnimating ||
            _rotX.IsAnimating ||
            _rotY.IsAnimating ||
            _rotZ.IsAnimating ||
            _opacity.IsAnimating ||
            _textReveal.IsAnimating;

        public CardSlot(VelaMorphCard card)
        {
            Card = card;
        }

        public void JumpTo(VelaMorphCardPose p)
        {
            IsModeFlightActive = false;
            _x.Jump(p.X);
            _y.Jump(p.Y);
            _scaleX.Jump(p.ScaleX);
            _scaleY.Jump(p.ScaleY);
            _rotX.Jump(p.RotateX);
            _rotY.Jump(p.RotateY);
            _rotZ.Jump(p.RotateZ);
            _opacity.Jump(p.Opacity);
            _textReveal.Jump(1.0);
        }

        public void StartFlipTransition(
            VelaMorphCardPose target,
            double prevCenterX,
            double prevCenterY,
            double prevVisualW,
            double prevVisualH,
            double prevOpacity,
            bool fadeTextOnMorph,
            SpringSpec spec)
        {
            var unitSpec = new SpringSpec(spec.Stiffness, spec.Damping, spec.Mass, RestDelta: 0.004, RestSpeed: 0.02);
            var angleSpec = new SpringSpec(spec.Stiffness, spec.Damping, spec.Mass, RestDelta: 0.08, RestSpeed: 0.35);

            // Both previously invisible and staying invisible -> skip flight completely
            if (prevOpacity <= 0.01 && target.Opacity <= 0.01)
            {
                JumpTo(target);
                return;
            }

            // Entering from off-stage (e.g. Carousel hidden card returning to Grid)
            if (prevOpacity <= 0.05 && target.Opacity > 0.05)
            {
                _x.Jump(target.X);
                _y.Jump(target.Y + 12.0);
                _scaleX.Jump(target.ScaleX * 0.90);
                _scaleY.Jump(target.ScaleY * 0.90);
                _rotX.Jump(0.0);
                _rotY.Jump(0.0);
                _rotZ.Jump(0.0);
                _opacity.Jump(0.0);
                _textReveal.Jump(1.0);

                _x.SetTarget(target.X, spec);
                _y.SetTarget(target.Y, spec);
                _scaleX.SetTarget(target.ScaleX, unitSpec);
                _scaleY.SetTarget(target.ScaleY, unitSpec);
                _rotX.SetTarget(target.RotateX, angleSpec);
                _rotY.SetTarget(target.RotateY, angleSpec);
                _rotZ.SetTarget(target.RotateZ, angleSpec);
                _opacity.SetTarget(target.Opacity, unitSpec);
                IsModeFlightActive = IsAnimating;
                return;
            }

            // True FLIP inversion: match exact previous visual center & visual size with new layout box
            var startX = prevCenterX - target.Width * 0.5;
            var startY = prevCenterY - target.Height * 0.5;
            var startScaleX = Math.Clamp(prevVisualW / Math.Max(1.0, target.Width), 0.35, 2.2);
            var startScaleY = Math.Clamp(prevVisualH / Math.Max(1.0, target.Height), 0.35, 2.2);

            var vx = _x.Velocity;
            var vy = _y.Velocity;

            _x.Jump(startX);
            _y.Jump(startY);
            _scaleX.Jump(startScaleX);
            _scaleY.Jump(startScaleY);

            _x.SetTarget(target.X, spec, initialVelocity: vx);
            _y.SetTarget(target.Y, spec, initialVelocity: vy);
            _scaleX.SetTarget(target.ScaleX, unitSpec);
            _scaleY.SetTarget(target.ScaleY, unitSpec);
            _rotX.SetTarget(target.RotateX, angleSpec);
            _rotY.SetTarget(target.RotateY, angleSpec);
            _rotZ.SetTarget(target.RotateZ, angleSpec);
            _opacity.SetTarget(target.Opacity, unitSpec);

            if (fadeTextOnMorph && target.Opacity > 0.05)
            {
                _textReveal.Jump(0.0);
                _textReveal.SetTarget(1.0, unitSpec);
            }
            else
            {
                _textReveal.Jump(1.0);
            }

            IsModeFlightActive = IsAnimating;
        }

        public void RetargetTransform(VelaMorphCardPose target, SpringSpec spec)
        {
            var unitSpec = new SpringSpec(spec.Stiffness, spec.Damping, spec.Mass, RestDelta: 0.004, RestSpeed: 0.02);
            var angleSpec = new SpringSpec(spec.Stiffness, spec.Damping, spec.Mass, RestDelta: 0.08, RestSpeed: 0.35);

            _x.SetTarget(target.X, spec);
            _y.SetTarget(target.Y, spec);
            _scaleX.SetTarget(target.ScaleX, unitSpec);
            _scaleY.SetTarget(target.ScaleY, unitSpec);
            _rotX.SetTarget(target.RotateX, angleSpec);
            _rotY.SetTarget(target.RotateY, angleSpec);
            _rotZ.SetTarget(target.RotateZ, angleSpec);
            _opacity.SetTarget(target.Opacity, unitSpec);
        }

        public bool Step(double dt)
        {
            var active =
                _x.Step(dt) |
                _y.Step(dt) |
                _scaleX.Step(dt) |
                _scaleY.Step(dt) |
                _rotX.Step(dt) |
                _rotY.Step(dt) |
                _rotZ.Step(dt) |
                _opacity.Step(dt) |
                _textReveal.Step(dt);

            if (!active)
                IsModeFlightActive = false;

            return active;
        }

        public void ApplyTransformVisuals()
        {
            Card.ApplyTransformPose(
                x: _x.Value,
                y: _y.Value,
                scaleX: _scaleX.Value,
                scaleY: _scaleY.Value,
                rotX: _rotX.Value,
                rotY: _rotY.Value,
                rotZ: _rotZ.Value,
                opacity: Math.Clamp(_opacity.Value, 0.0, 1.0),
                textReveal: Math.Clamp(_textReveal.Value, 0.0, 1.0));
        }
    }
}

/// <summary>
/// Custom stage panel that arranges each <see cref="VelaMorphCard"/> at its settled target layout size
/// once per mode change, leaving per-frame animation strictly on compositor transforms.
/// </summary>
public sealed class VelaMorphStagePanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var w = double.IsInfinity(availableSize.Width) ? 960.0 : availableSize.Width;
        var h = Math.Max(MinHeight, double.IsInfinity(availableSize.Height) ? 540.0 : availableSize.Height);

        foreach (var child in Children)
        {
            if (child is VelaMorphCard card)
                card.Measure(new Size(card.LayoutWidth, card.LayoutHeight));
            else
                child.Measure(availableSize);
        }

        return new Size(w, h);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (child is VelaMorphCard card)
                child.Arrange(new Rect(0, 0, card.LayoutWidth, card.LayoutHeight));
            else
                child.Arrange(new Rect(finalSize));
        }

        return finalSize;
    }
}

/// <summary>
/// Individual morphing card container inside <see cref="VelaMorphCollection"/>.
/// Separates one-time layout settling from zero-layout per-frame compositor transforms.
/// </summary>
public sealed class VelaMorphCard : Border
{
    private readonly ScaleTransform _scaleTransform = new(1.0, 1.0);
    private readonly Rotate3DTransform _rotate3D = new(0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 960.0);
    private readonly TranslateTransform _translateTransform = new(0.0, 0.0);

    private readonly VelaMorphCardBody _body;
    private double _lastCornerRadius = -1.0;

    protected override Type StyleKeyOverride => typeof(VelaMorphCard);

    internal int Index { get; set; }
    internal double LayoutWidth { get; private set; } = 120.0;
    internal double LayoutHeight { get; private set; } = 150.0;

    internal object? ItemData
    {
        get => _body.ItemData;
        set => _body.ItemData = value;
    }

    internal IDataTemplate? CustomTemplate
    {
        get => _body.CustomTemplate;
        set => _body.CustomTemplate = value;
    }

    public VelaMorphCard()
    {
        Classes.Add("vela-morph-card");
        Cursor = new Cursor(StandardCursorType.Hand);
        ClipToBounds = false;
        RenderTransformOrigin = RelativePoint.Center;
        RenderTransform = new TransformGroup
        {
            Children =
            {
                _scaleTransform,
                _rotate3D,
                _translateTransform,
            },
        };

        _body = new VelaMorphCardBody();
        Child = _body;
    }

    internal bool ApplyLayoutTarget(double width, double height, double cornerRadius, bool isList, bool showFooter)
    {
        var w = Math.Max(24.0, width);
        var h = Math.Max(24.0, height);
        var sizeChanged = Math.Abs(LayoutWidth - w) > 0.25 || Math.Abs(LayoutHeight - h) > 0.25;
        LayoutWidth = w;
        LayoutHeight = h;

        if (Math.Abs(_lastCornerRadius - cornerRadius) > 0.2)
        {
            _lastCornerRadius = cornerRadius;
            CornerRadius = new CornerRadius(cornerRadius);
        }

        var isMasonry = !isList && !showFooter;
        PseudoClasses.Set(":masonry", isMasonry);
        PseudoClasses.Set(":list", isList);
        PseudoClasses.Set(":elevated", !isList && showFooter && w >= 205.0);

        var bodyChanged = _body.SetPresentation(w, h, cornerRadius, isList, showFooter);
        return sizeChanged || bodyChanged;
    }

    internal void ApplyTransformPose(
        double x,
        double y,
        double scaleX,
        double scaleY,
        double rotX,
        double rotY,
        double rotZ,
        double opacity,
        double textReveal)
    {
        _translateTransform.X = x;
        _translateTransform.Y = y;
        _scaleTransform.ScaleX = scaleX;
        _scaleTransform.ScaleY = scaleY;
        _rotate3D.AngleX = rotX;
        _rotate3D.AngleY = rotY;
        _rotate3D.AngleZ = rotZ;

        Opacity = opacity;
        IsVisible = opacity > 0.008;
        _body.SetTextReveal(textReveal);
    }
}

/// <summary>
/// Internal card body laid out once per mode change (zero per-frame Measure/Arrange work).
/// </summary>
internal sealed class VelaMorphCardBody : Panel
{
    private readonly VelaMorphArtwork _artwork;
    private readonly ContentPresenter _customPresenter;

    private readonly Grid _footerGrid;
    private readonly TextBlock _footerTitle;
    private readonly TextBlock _footerSub;
    private readonly TextBlock _footerRightMeta;

    private readonly Grid _listGrid;
    private readonly TextBlock _listTitle;
    private readonly TextBlock _listDetail;
    private readonly TextBlock _listMeta;

    private object? _itemData;
    private IDataTemplate? _customTemplate;
    private bool _isList;
    private bool _showFooter = true;
    private bool _isLargeCard;
    private double _cardRadius = 14.0;
    private double _lastTextReveal = 1.0;

    public object? ItemData
    {
        get => _itemData;
        set
        {
            _itemData = value;
            SyncContent();
        }
    }

    public IDataTemplate? CustomTemplate
    {
        get => _customTemplate;
        set
        {
            _customTemplate = value;
            SyncContent();
        }
    }

    public VelaMorphCardBody()
    {
        ClipToBounds = true;

        _artwork = new VelaMorphArtwork
        {
            IsHitTestVisible = false,
        };
        _artwork.Classes.Add("vela-morph-artwork");

        _customPresenter = new ContentPresenter
        {
            IsVisible = false,
            IsHitTestVisible = false,
        };

        _footerTitle = new TextBlock
        {
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
        };
        _footerTitle[!TextBlock.ForegroundProperty] = new DynamicResourceExtension("VelaForegroundBrush");

        _footerSub = new TextBlock
        {
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
        };
        _footerSub[!TextBlock.ForegroundProperty] = new DynamicResourceExtension("VelaTextMutedBrush");

        _footerRightMeta = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            FontWeight = FontWeight.Medium,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
        };
        _footerRightMeta[!TextBlock.ForegroundProperty] = new DynamicResourceExtension("VelaTextSecondaryBrush");

        var footerLeft = new StackPanel
        {
            Spacing = 1,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _footerTitle, _footerSub },
        };

        _footerGrid = new Grid
        {
            IsHitTestVisible = false,
            ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"),
            ColumnSpacing = 8,
            Children = { footerLeft, _footerRightMeta },
        };
        Grid.SetColumn(_footerRightMeta, 1);

        _listTitle = new TextBlock
        {
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
        };
        _listTitle[!TextBlock.ForegroundProperty] = new DynamicResourceExtension("VelaForegroundBrush");

        _listDetail = new TextBlock
        {
            FontSize = 11.5,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
        };
        _listDetail[!TextBlock.ForegroundProperty] = new DynamicResourceExtension("VelaTextMutedBrush");

        _listMeta = new TextBlock
        {
            FontSize = 12.5,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        _listMeta[!TextBlock.ForegroundProperty] = new DynamicResourceExtension("VelaTextSecondaryBrush");

        var listLeft = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _listTitle, _listDetail },
        };

        _listGrid = new Grid
        {
            IsHitTestVisible = false,
            IsVisible = false,
            ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"),
            ColumnSpacing = 10,
            Children = { listLeft, _listMeta },
        };
        Grid.SetColumn(_listMeta, 1);

        Children.Add(_artwork);
        Children.Add(_customPresenter);
        Children.Add(_footerGrid);
        Children.Add(_listGrid);
    }

    private void SyncContent()
    {
        if (_customTemplate is not null || (_itemData is not null && _itemData is not VelaMorphItem))
        {
            _artwork.IsVisible = false;
            _customPresenter.IsVisible = true;
            _customPresenter.Content = _itemData;
            _customPresenter.ContentTemplate = _customTemplate;
            _footerGrid.IsVisible = false;
            _listGrid.IsVisible = false;
            return;
        }

        _customPresenter.IsVisible = false;
        _artwork.IsVisible = true;

        var morph = _itemData as VelaMorphItem;
        _artwork.Item = morph;

        if (morph is not null)
        {
            _footerTitle.Text = morph.Title;
            _footerSub.Text = !string.IsNullOrEmpty(morph.Subtitle) ? morph.Subtitle : morph.MetaText;
            _footerRightMeta.Text = morph.MetaText;

            _listTitle.Text = morph.Title;
            _listDetail.Text = !string.IsNullOrEmpty(morph.DetailLine) ? morph.DetailLine : morph.Subtitle;
            _listMeta.Text = morph.MetaText;
        }
    }

    public bool SetPresentation(double width, double height, double cardRadius, bool isList, bool showFooter)
    {
        var isLarge = !isList && showFooter && width >= 205.0;
        var changed = _isList != isList ||
                      _showFooter != showFooter ||
                      _isLargeCard != isLarge ||
                      Math.Abs(_cardRadius - cardRadius) > 0.2;

        _isList = isList;
        _showFooter = showFooter;
        _isLargeCard = isLarge;
        _cardRadius = cardRadius;

        if (!_customPresenter.IsVisible)
        {
            _listGrid.IsVisible = isList;
            _footerGrid.IsVisible = !isList && showFooter;

            if (_footerGrid.IsVisible && _itemData is VelaMorphItem morph)
            {
                if (isLarge)
                {
                    _footerTitle.FontSize = 14.5;
                    _footerSub.FontSize = 12.0;
                    _footerRightMeta.FontSize = 14.5;
                    _footerRightMeta.IsVisible = !string.IsNullOrEmpty(morph.MetaText);
                    _footerSub.Text = !string.IsNullOrEmpty(morph.DetailLine) ? morph.DetailLine : morph.Subtitle;
                }
                else
                {
                    _footerTitle.FontSize = width >= 120 ? 11.5 : 10.5;
                    _footerSub.FontSize = width >= 120 ? 10.5 : 9.8;
                    _footerRightMeta.IsVisible = false;
                    _footerSub.Text = morph.Kind == VelaMorphArtworkKind.MeshGradient
                        ? morph.Subtitle
                        : (!string.IsNullOrEmpty(morph.MetaText) ? morph.MetaText : morph.Subtitle);
                }
            }

            var pad = isList ? 8.0 : (showFooter ? (isLarge ? 10.0 : 5.5) : 0.0);
            _artwork.CornerRadiusValue = isList ? 9.0 : Math.Max(6.0, cardRadius - pad * 0.5);
        }

        if (changed)
            InvalidateMeasure();

        return changed;
    }

    public void SetTextReveal(double reveal)
    {
        if (Math.Abs(_lastTextReveal - reveal) < 0.01)
            return;

        _lastTextReveal = reveal;
        var eased = reveal <= 0.35 ? 0.0 : Math.Clamp((reveal - 0.35) / 0.65, 0.0, 1.0);
        if (_listGrid.IsVisible)
            _listGrid.Opacity = eased;
        if (_footerGrid.IsVisible)
            _footerGrid.Opacity = eased;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var w = double.IsInfinity(availableSize.Width) ? 120.0 : availableSize.Width;
        var h = double.IsInfinity(availableSize.Height) ? 150.0 : availableSize.Height;

        if (_customPresenter.IsVisible)
        {
            _customPresenter.Measure(new Size(w, h));
            return new Size(w, h);
        }

        if (_isList)
        {
            var thumb = Math.Clamp(h - 14.0, 32.0, 42.0);
            _artwork.Measure(new Size(thumb, thumb));
            if (_listGrid.IsVisible)
                _listGrid.Measure(new Size(Math.Max(20.0, w - thumb - 34.0), Math.Max(20.0, h - 10.0)));
        }
        else
        {
            var pad = _showFooter ? (_isLargeCard ? 10.0 : 5.5) : 0.0;
            var footerH = _showFooter ? (_isLargeCard ? 54.0 : 38.0) : 0.0;
            var artW = Math.Max(8.0, w - pad * 2.0);
            var artH = Math.Max(8.0, h - pad * 2.0 - footerH);
            _artwork.Measure(new Size(artW, artH));

            if (_footerGrid.IsVisible)
            {
                var fPadX = _isLargeCard ? 14.0 : 8.0;
                _footerGrid.Measure(new Size(Math.Max(10.0, w - fPadX * 2.0), Math.Max(16.0, footerH)));
            }
        }

        return new Size(w, h);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var w = finalSize.Width;
        var h = finalSize.Height;

        if (_customPresenter.IsVisible)
        {
            _customPresenter.Arrange(new Rect(0, 0, w, h));
            return finalSize;
        }

        if (_isList)
        {
            var thumb = Math.Clamp(h - 14.0, 32.0, 42.0);
            var artRect = new Rect(8.0, (h - thumb) * 0.5, thumb, thumb);
            _artwork.Arrange(artRect);

            if (_listGrid.IsVisible)
            {
                var left = artRect.Right + 12.0;
                _listGrid.Arrange(new Rect(left, 5.0, Math.Max(20.0, w - left - 14.0), Math.Max(20.0, h - 10.0)));
            }
        }
        else
        {
            var pad = _showFooter ? (_isLargeCard ? 10.0 : 5.5) : 0.0;
            var footerH = _showFooter ? (_isLargeCard ? 54.0 : 38.0) : 0.0;
            var artW = Math.Max(8.0, w - pad * 2.0);
            var artH = Math.Max(8.0, h - pad * 2.0 - footerH);
            var artRect = new Rect(pad, pad, artW, artH);
            _artwork.Arrange(artRect);

            if (_footerGrid.IsVisible)
            {
                var fPadX = _isLargeCard ? 14.0 : 8.0;
                var fTop = artRect.Bottom + (_isLargeCard ? 4.0 : 2.0);
                _footerGrid.Arrange(new Rect(fPadX, fTop, Math.Max(10.0, w - fPadX * 2.0), Math.Max(16.0, h - fTop - 4.0)));
            }
        }

        return finalSize;
    }
}
