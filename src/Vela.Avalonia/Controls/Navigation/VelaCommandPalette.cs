using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

/// <summary>
/// A searchable command entry inside <see cref="VelaCommandPalette"/>.
/// </summary>
public sealed class VelaCommandItem
{
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string Group { get; init; } = "Commands";
    public Geometry? Icon { get; init; }
    public string? Shortcut { get; init; }
    public string? Keywords { get; init; }
    public Action? Execute { get; init; }
}

/// <summary>
/// Port of Arc UI's CommandPalette (⌘K / Ctrl+K):
/// - Global ⌘K / Ctrl+K shortcut listener (configurable via <see cref="EnableGlobalShortcut"/>)
/// - Built-in grouped command filtering with keyboard navigation and spring-gliding highlight
/// - Extensible custom search mode via <see cref="SearchText"/>, <see cref="SearchCommand"/>,
///   <see cref="HeaderContent"/>, <see cref="ResultsContent"/>, <see cref="FooterContent"/>, and <see cref="SearchRightContent"/>
/// - Optional <see cref="UseLiquidGlass"/> optical glass mode
/// - Full AnimatePresence spring entrance &amp; exit lifecycle
/// </summary>
public class VelaCommandPalette : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(
            nameof(IsOpen),
            false,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> EnableGlobalShortcutProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(nameof(EnableGlobalShortcut), true);

    public static readonly StyledProperty<bool> CloseOnEscapeProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(nameof(CloseOnEscape), true);

    public static readonly StyledProperty<bool> CloseOnScrimClickProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(nameof(CloseOnScrimClick), true);

    public static readonly StyledProperty<bool> ClearSearchOnOpenProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(nameof(ClearSearchOnOpen), true);

    public static readonly StyledProperty<bool> ShowClearButtonProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(nameof(ShowClearButton), false);

    public static readonly StyledProperty<bool> ShowEscBadgeProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(nameof(ShowEscBadge), true);

    public static readonly StyledProperty<bool> UseLiquidGlassProperty =
        AvaloniaProperty.Register<VelaCommandPalette, bool>(nameof(UseLiquidGlass), false);

    public static readonly StyledProperty<string> PlaceholderTextProperty =
        AvaloniaProperty.Register<VelaCommandPalette, string>(nameof(PlaceholderText), "Type a command or search...");

    public static readonly StyledProperty<string> EmptyTextProperty =
        AvaloniaProperty.Register<VelaCommandPalette, string>(nameof(EmptyText), "No matching commands.");

    public static readonly StyledProperty<string> SearchTextProperty =
        AvaloniaProperty.Register<VelaCommandPalette, string>(
            nameof(SearchText),
            string.Empty,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<ICommand?> SearchCommandProperty =
        AvaloniaProperty.Register<VelaCommandPalette, ICommand?>(nameof(SearchCommand));

    public static readonly StyledProperty<double> PanelWidthProperty =
        AvaloniaProperty.Register<VelaCommandPalette, double>(nameof(PanelWidth), 560.0);

    public static readonly StyledProperty<double> PanelMaxHeightProperty =
        AvaloniaProperty.Register<VelaCommandPalette, double>(nameof(PanelMaxHeight), 460.0);

    public static readonly StyledProperty<Thickness> PanelMarginProperty =
        AvaloniaProperty.Register<VelaCommandPalette, Thickness>(nameof(PanelMargin), new Thickness(24, 96, 24, 24));

    public static readonly StyledProperty<CornerRadius> PanelCornerRadiusProperty =
        AvaloniaProperty.Register<VelaCommandPalette, CornerRadius>(nameof(PanelCornerRadius), new CornerRadius(20));

    public static readonly StyledProperty<object?> SearchRightContentProperty =
        AvaloniaProperty.Register<VelaCommandPalette, object?>(nameof(SearchRightContent));

    public static readonly StyledProperty<object?> HeaderContentProperty =
        AvaloniaProperty.Register<VelaCommandPalette, object?>(nameof(HeaderContent));

    public static readonly StyledProperty<object?> ResultsContentProperty =
        AvaloniaProperty.Register<VelaCommandPalette, object?>(nameof(ResultsContent));

    public static readonly StyledProperty<object?> FooterContentProperty =
        AvaloniaProperty.Register<VelaCommandPalette, object?>(nameof(FooterContent));

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public bool EnableGlobalShortcut { get => GetValue(EnableGlobalShortcutProperty); set => SetValue(EnableGlobalShortcutProperty, value); }
    public bool CloseOnEscape { get => GetValue(CloseOnEscapeProperty); set => SetValue(CloseOnEscapeProperty, value); }
    public bool CloseOnScrimClick { get => GetValue(CloseOnScrimClickProperty); set => SetValue(CloseOnScrimClickProperty, value); }
    public bool ClearSearchOnOpen { get => GetValue(ClearSearchOnOpenProperty); set => SetValue(ClearSearchOnOpenProperty, value); }
    public bool ShowClearButton { get => GetValue(ShowClearButtonProperty); set => SetValue(ShowClearButtonProperty, value); }
    public bool ShowEscBadge { get => GetValue(ShowEscBadgeProperty); set => SetValue(ShowEscBadgeProperty, value); }
    public bool UseLiquidGlass { get => GetValue(UseLiquidGlassProperty); set => SetValue(UseLiquidGlassProperty, value); }
    public string PlaceholderText { get => GetValue(PlaceholderTextProperty); set => SetValue(PlaceholderTextProperty, value); }
    public string EmptyText { get => GetValue(EmptyTextProperty); set => SetValue(EmptyTextProperty, value); }
    public string SearchText { get => GetValue(SearchTextProperty); set => SetValue(SearchTextProperty, value); }
    public ICommand? SearchCommand { get => GetValue(SearchCommandProperty); set => SetValue(SearchCommandProperty, value); }
    public double PanelWidth { get => GetValue(PanelWidthProperty); set => SetValue(PanelWidthProperty, value); }
    public double PanelMaxHeight { get => GetValue(PanelMaxHeightProperty); set => SetValue(PanelMaxHeightProperty, value); }
    public Thickness PanelMargin { get => GetValue(PanelMarginProperty); set => SetValue(PanelMarginProperty, value); }
    public CornerRadius PanelCornerRadius { get => GetValue(PanelCornerRadiusProperty); set => SetValue(PanelCornerRadiusProperty, value); }
    public object? SearchRightContent { get => GetValue(SearchRightContentProperty); set => SetValue(SearchRightContentProperty, value); }
    public object? HeaderContent { get => GetValue(HeaderContentProperty); set => SetValue(HeaderContentProperty, value); }
    public object? ResultsContent { get => GetValue(ResultsContentProperty); set => SetValue(ResultsContentProperty, value); }
    public object? FooterContent { get => GetValue(FooterContentProperty); set => SetValue(FooterContentProperty, value); }

    public ObservableCollection<VelaCommandItem> Commands { get; } = new();

    public event EventHandler? Opened;
    public event EventHandler? Closed;
    public event EventHandler<string>? SearchTextChanged;
    public event EventHandler<string>? SearchSubmitted;

    private readonly SpringChannel _scrimOpacity = new(0.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringChannel _panelOpacity = new(0.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringChannel _panelScale = new(0.97, VelaMotionTokens.Springs.Snappy);
    private readonly SpringChannel _panelY = new(-10.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringChannel _hlY = new(0.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringChannel _hlOpacity = new(0.0, VelaMotionTokens.Springs.Snappy);
    private readonly SpringRunner _runner;

    private Grid? _overlayLayer;
    private Border? _scrim;
    private Panel? _panelWrapper;
    private Border? _solidSurface;
    private Control? _glassSurface;
    private Border? _chromeClip;
    private TextBox? _searchBox;
    private Button? _clearButton;
    private Border? _escBadge;
    private ContentPresenter? _searchRightHost;
    private Border? _headerHost;
    private Border? _footerHost;
    private ScrollViewer? _defaultResultsScroll;
    private ContentPresenter? _customResultsHost;
    private Grid? _resultsTrack;
    private StackPanel? _resultsHost;
    private Border? _highlight;
    private TextBlock? _emptyState;

    private ScaleTransform? _panelScaleTransform;
    private TranslateTransform? _panelTranslateTransform;
    private TranslateTransform? _hlTranslate;

    private readonly List<(VelaCommandItem Item, Border Row)> _visibleRows = new();
    private int _activeRowIndex = -1;
    private bool _templateAssigned;
    private bool _isOpen;
    private bool _hlPlaced;
    private bool _syncingSearchText;
    private bool _syncingIsOpen;

    public bool IsPaletteOpen => _isOpen;

    static VelaCommandPalette()
    {
        IsOpenProperty.Changed.AddClassHandler<VelaCommandPalette>((p, e) => p.OnIsOpenPropertyChanged(e));
        UseLiquidGlassProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncSurfaceMode());
        SearchTextProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncSearchTextFromProperty());
        ShowClearButtonProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncClearButtonVisibility());
        ShowEscBadgeProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncSlotVisibility());
        SearchRightContentProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncSlotVisibility());
        HeaderContentProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncSlotVisibility());
        ResultsContentProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncResultsMode());
        FooterContentProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncSlotVisibility());
        PanelWidthProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncPanelLayout());
        PanelMaxHeightProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncPanelLayout());
        PanelMarginProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncPanelLayout());
        PanelCornerRadiusProperty.Changed.AddClassHandler<VelaCommandPalette>((p, _) => p.SyncPanelLayout());
    }

    public VelaCommandPalette()
    {
        _runner = new SpringRunner(this, OnTick);
    }

    private TopLevel? _attachedTopLevel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        EnsureOverlayInitialized();
        if (_attachedTopLevel is not null)
        {
            _attachedTopLevel.RemoveHandler(KeyDownEvent, OnTopLevelKeyDown);
            _attachedTopLevel = null;
        }
        if (TopLevel.GetTopLevel(this) is TopLevel topLevel)
        {
            _attachedTopLevel = topLevel;
            topLevel.AddHandler(KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel);
        }

        if (IsOpen && !_isOpen)
            OpenInternal();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (IsOpen && !_isOpen)
            OpenInternal();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _runner.Stop();
        if (_attachedTopLevel is not null)
        {
            _attachedTopLevel.RemoveHandler(KeyDownEvent, OnTopLevelKeyDown);
            _attachedTopLevel = null;
        }
    }

    public void Open()
    {
        if (IsOpen)
        {
            if (!_isOpen) OpenInternal();
            return;
        }

        _syncingIsOpen = true;
        try
        {
            SetCurrentValue(IsOpenProperty, true);
        }
        finally
        {
            _syncingIsOpen = false;
        }

        OpenInternal();
    }

    public void Close()
    {
        if (!IsOpen && !_isOpen) return;

        if (IsOpen)
        {
            _syncingIsOpen = true;
            try
            {
                SetCurrentValue(IsOpenProperty, false);
            }
            finally
            {
                _syncingIsOpen = false;
            }
        }

        CloseInternal();
    }

    public void Toggle()
    {
        if (_isOpen) Close();
        else Open();
    }

    public void FocusSearchBox(bool selectAll = false)
    {
        if (_searchBox is null) return;
        _searchBox.Focus();
        if (selectAll && !string.IsNullOrEmpty(_searchBox.Text))
            _searchBox.SelectAll();
    }

    private void OnIsOpenPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_syncingIsOpen) return;
        if (e.NewValue is true)
            OpenInternal();
        else
            CloseInternal();
    }

    private void OpenInternal()
    {
        EnsureOverlayInitialized();
        if (_overlayLayer is null) return;

        var wasOpen = _isOpen;
        _isOpen = true;
        _hlPlaced = false;
        SyncSurfaceMode();
        SyncPanelLayout();
        SyncSlotVisibility();
        SyncResultsMode();

        if (ClearSearchOnOpen)
        {
            SetSearchTextInternal(string.Empty, raiseEvent: !string.IsNullOrEmpty(SearchText));
        }
        else
        {
            SyncSearchTextFromProperty();
        }

        if (ResultsContent is null)
            RebuildResults();

        _overlayLayer.IsVisible = true;
        _overlayLayer.IsHitTestVisible = true;

        if (VelaMotion.IsReducedMotionEffective(this))
        {
            _scrimOpacity.Jump(1.0);
            _panelOpacity.Jump(1.0);
            _panelScale.Jump(1.0);
            _panelY.Jump(0.0);
            ApplyPanelVisuals();
        }
        else
        {
            _scrimOpacity.Jump(0.0);
            _panelOpacity.Jump(0.0);
            _panelScale.Jump(0.97);
            _panelY.Jump(-10.0);
            ApplyPanelVisuals();

            _scrimOpacity.SetTarget(1.0, VelaMotionTokens.Springs.Snappy);
            _panelOpacity.SetTarget(1.0, VelaMotionTokens.Springs.Snappy);
            _panelScale.SetTarget(1.0, VelaMotionTokens.Springs.Snappy);
            _panelY.SetTarget(0.0, VelaMotionTokens.Springs.Snappy);
            _runner.Wake();
        }

        if (!wasOpen)
            Opened?.Invoke(this, EventArgs.Empty);

        Dispatcher.UIThread.Post(() =>
        {
            if (!_isOpen || _searchBox is null) return;
            _searchBox.Focus();
            if (!ClearSearchOnOpen && !string.IsNullOrEmpty(_searchBox.Text))
                _searchBox.SelectAll();
            if (ResultsContent is null)
                SetActiveIndex(_visibleRows.Count > 0 ? 0 : -1, animate: false);
        }, DispatcherPriority.Input);
    }

    private void CloseInternal()
    {
        if (!_isOpen) return;
        _isOpen = false;
        if (_overlayLayer is not null)
            _overlayLayer.IsHitTestVisible = false;

        Closed?.Invoke(this, EventArgs.Empty);

        if (VelaMotion.IsReducedMotionEffective(this))
        {
            _scrimOpacity.Jump(0.0);
            _panelOpacity.Jump(0.0);
            if (_overlayLayer is not null) _overlayLayer.IsVisible = false;
            return;
        }

        _scrimOpacity.SetTarget(0.0, VelaMotionTokens.Springs.Snappy);
        _panelOpacity.SetTarget(0.0, VelaMotionTokens.Springs.Snappy);
        _panelScale.SetTarget(0.98, VelaMotionTokens.Springs.Snappy);
        _panelY.SetTarget(-6.0, VelaMotionTokens.Springs.Snappy);
        _runner.Wake();
    }

    private void EnsureOverlayInitialized()
    {
        if (_templateAssigned) return;
        _templateAssigned = true;

        Template = new FuncControlTemplate<VelaCommandPalette>((host, _) =>
        {
            var rootGrid = new Grid();

            rootGrid.Children.Add(new ContentPresenter
            {
                [!ContentPresenter.ContentProperty] = host[!ContentProperty],
                [!ContentPresenter.ContentTemplateProperty] = host[!ContentTemplateProperty],
            });

            _scrim = new Border
            {
                [!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaOverlayScrimBrush"),
                Opacity = 0,
            };
            _scrim.PointerPressed += (_, ev) =>
            {
                if (_isOpen && CloseOnScrimClick)
                {
                    Close();
                    ev.Handled = true;
                }
            };

            var innerChrome = BuildPaletteContent(host);

            _chromeClip = new Border
            {
                CornerRadius = PanelCornerRadius,
                ClipToBounds = true,
                Child = innerChrome,
            };

            _solidSurface = new Border
            {
                CornerRadius = PanelCornerRadius,
                BorderThickness = new Thickness(1),
                ClipToBounds = false,
                [!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaSurfaceRaisedBrush"),
                [!Border.BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderBrush"),
                [!Border.BoxShadowProperty] = VelaResourceBinding.Create("VelaShadowFloating"),
            };

            _glassSurface = VelaSurfaceRegistry.CreateSurfaceOrFallback(new VelaSurfaceRequest
            {
                Material = VelaSurfaceMaterial.LiquidGlass,
                CornerRadius = PanelCornerRadius,
                Padding = new Thickness(0),
                BlurRadius = 14,
                BevelWidth = 18,
                Refraction = 0.65,
                Dispersion = 0.35,
                Specular = 0.85,
                ShadowResourceKey = "VelaShadowFloating",
            }, content: null);
            _glassSurface.IsVisible = false;

            _panelScaleTransform = new ScaleTransform(0.97, 0.97);
            _panelTranslateTransform = new TranslateTransform(0, -10);

            _panelWrapper = new Panel
            {
                MaxWidth = PanelWidth,
                MaxHeight = PanelMaxHeight,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = PanelMargin,
                RenderTransformOrigin = new RelativePoint(0.5, 0.0, RelativeUnit.Relative),
                RenderTransform = new TransformGroup { Children = { _panelScaleTransform, _panelTranslateTransform } },
                Opacity = 0,
                Children = { _solidSurface, _glassSurface, _chromeClip },
            };

            _overlayLayer = new Grid
            {
                IsVisible = false,
                IsHitTestVisible = false,
                ZIndex = 1050,
                Children = { _scrim, _panelWrapper },
            };

            rootGrid.Children.Add(_overlayLayer);
            SyncSurfaceMode();
            SyncPanelLayout();
            SyncSlotVisibility();
            SyncResultsMode();
            SyncSearchTextFromProperty();
            return rootGrid;
        });
    }

    private Control BuildPaletteContent(VelaCommandPalette host)
    {
        var dock = new DockPanel();

        // Search Row
        var searchIcon = new PathIcon
        {
            Width = 16,
            Height = 16,
            [!PathIcon.DataProperty] = VelaResourceBinding.Create("VelaIconSearch"),
            [!PathIcon.ForegroundProperty] = VelaResourceBinding.Create("VelaTextMutedBrush"),
        };

        _searchBox = new TextBox
        {
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            [!TextBox.PlaceholderTextProperty] = host[!PlaceholderTextProperty],
        };
        if (this.TryFindResource("VelaBareTextBoxTheme", ActualThemeVariant, out var bareObj) && bareObj is ControlTheme bareTheme)
            _searchBox.Theme = bareTheme;
        _searchBox.TextChanged += (_, _) => OnSearchBoxTextChanged();
        _searchBox.AddHandler(KeyDownEvent, OnSearchKeyDown, RoutingStrategies.Tunnel);

        _clearButton = new Button
        {
            Width = 24,
            Height = 24,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(12),
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
            Cursor = new Cursor(StandardCursorType.Hand),
            Content = new PathIcon
            {
                Width = 11,
                Height = 11,
                [!PathIcon.DataProperty] = VelaResourceBinding.Create("VelaIconClose"),
                [!PathIcon.ForegroundProperty] = VelaResourceBinding.Create("VelaTextMutedBrush"),
            },
        };
        if (this.TryFindResource("VelaIconButtonTheme", ActualThemeVariant, out var iconBtnObj) && iconBtnObj is ControlTheme iconBtnTheme)
            _clearButton.Theme = iconBtnTheme;
        AutomationProperties.SetName(_clearButton, "Clear search");
        _clearButton.Click += (_, _) =>
        {
            SetSearchTextInternal(string.Empty, raiseEvent: true);
            _searchBox?.Focus();
        };

        _searchRightHost = new ContentPresenter
        {
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
            [!ContentPresenter.ContentProperty] = host[!SearchRightContentProperty],
        };

        _escBadge = new Border
        {
            Padding = new Thickness(6, 3),
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand),
            [!Border.BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderSubtleBrush"),
            Child = new TextBlock
            {
                Text = "ESC",
                FontSize = 10.5,
                FontWeight = FontWeight.Medium,
                [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaTextMutedBrush"),
            },
        };
        _escBadge.PointerPressed += (_, ev) =>
        {
            if (_isOpen && ev.GetCurrentPoint(_escBadge).Properties.IsLeftButtonPressed)
            {
                Close();
                ev.Handled = true;
            }
        };

        var trailingStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _clearButton, _searchRightHost, _escBadge },
        };

        var searchGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            ColumnSpacing = 10,
            MinHeight = 52,
        };
        searchGrid.Children.Add(searchIcon);
        Grid.SetColumn(_searchBox, 1);
        searchGrid.Children.Add(_searchBox);
        Grid.SetColumn(trailingStack, 2);
        searchGrid.Children.Add(trailingStack);

        var searchBar = new Border
        {
            Padding = new Thickness(16, 0),
            BorderThickness = new Thickness(0, 0, 0, 1),
            [!Border.BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderSubtleBrush"),
            Child = searchGrid,
        };
        DockPanel.SetDock(searchBar, Dock.Top);
        dock.Children.Add(searchBar);

        // Optional header slot (e.g. category filters / tabs)
        _headerHost = new Border
        {
            BorderThickness = new Thickness(0, 0, 0, 1),
            IsVisible = false,
            [!Border.BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderSubtleBrush"),
            Child = new ContentPresenter
            {
                [!ContentPresenter.ContentProperty] = host[!HeaderContentProperty],
            },
        };
        DockPanel.SetDock(_headerHost, Dock.Top);
        dock.Children.Add(_headerHost);

        // Optional footer slot
        _footerHost = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            IsVisible = false,
            [!Border.BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderSubtleBrush"),
            Child = new ContentPresenter
            {
                [!ContentPresenter.ContentProperty] = host[!FooterContentProperty],
            },
        };
        DockPanel.SetDock(_footerHost, Dock.Bottom);
        dock.Children.Add(_footerHost);

        // Results area with gliding highlight (built-in commands mode)
        _hlTranslate = new TranslateTransform();
        _highlight = new Border
        {
            Height = 38,
            CornerRadius = new CornerRadius(9),
            IsHitTestVisible = false,
            Opacity = 0,
            RenderTransform = _hlTranslate,
            [!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaSurfaceMutedBrush"),
        };

        var hlCanvas = new Canvas { IsHitTestVisible = false };
        hlCanvas.Children.Add(_highlight);

        _resultsHost = new StackPanel { Spacing = 2 };

        _emptyState = new TextBlock
        {
            FontSize = 13,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 28),
            IsVisible = false,
            [!TextBlock.TextProperty] = host[!EmptyTextProperty],
            [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaTextMutedBrush"),
        };

        _resultsTrack = new Grid
        {
            Margin = new Thickness(8, 6, 8, 8),
            Children = { hlCanvas, _resultsHost, _emptyState },
        };

        _defaultResultsScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _resultsTrack,
        };

        _customResultsHost = new ContentPresenter
        {
            IsVisible = false,
            [!ContentPresenter.ContentProperty] = host[!ResultsContentProperty],
        };

        var bodyGrid = new Grid
        {
            Children = { _defaultResultsScroll, _customResultsHost },
        };
        dock.Children.Add(bodyGrid);

        return dock;
    }

    private void SyncSurfaceMode()
    {
        if (_solidSurface is null || _glassSurface is null) return;
        _solidSurface.IsVisible = !UseLiquidGlass;
        _glassSurface.IsVisible = UseLiquidGlass;
    }

    private void SyncPanelLayout()
    {
        if (_panelWrapper is not null)
        {
            _panelWrapper.MaxWidth = PanelWidth;
            _panelWrapper.MaxHeight = PanelMaxHeight;
            _panelWrapper.Margin = PanelMargin;
        }

        if (_solidSurface is not null)
            _solidSurface.CornerRadius = PanelCornerRadius;
        if (_glassSurface is TemplatedControl glassTemplated)
            glassTemplated.CornerRadius = PanelCornerRadius;
        else if (_glassSurface is Border glassBorder)
            glassBorder.CornerRadius = PanelCornerRadius;
        if (_chromeClip is not null)
            _chromeClip.CornerRadius = PanelCornerRadius;
    }

    private void SyncSlotVisibility()
    {
        if (_searchRightHost is not null)
            _searchRightHost.IsVisible = SearchRightContent is not null;
        if (_escBadge is not null)
            _escBadge.IsVisible = ShowEscBadge;
        if (_headerHost is not null)
            _headerHost.IsVisible = HeaderContent is not null;
        if (_footerHost is not null)
            _footerHost.IsVisible = FooterContent is not null;
        SyncClearButtonVisibility();
    }

    private void SyncResultsMode()
    {
        var useCustom = ResultsContent is not null;
        if (_defaultResultsScroll is not null)
            _defaultResultsScroll.IsVisible = !useCustom;
        if (_customResultsHost is not null)
            _customResultsHost.IsVisible = useCustom;

        if (!useCustom && _isOpen)
            RebuildResults();
    }

    private void SyncClearButtonVisibility()
    {
        if (_clearButton is null) return;
        var text = _searchBox?.Text ?? SearchText;
        _clearButton.IsVisible = ShowClearButton && !string.IsNullOrEmpty(text);
    }

    private void SyncSearchTextFromProperty()
    {
        if (_syncingSearchText) return;
        var text = SearchText ?? string.Empty;
        if (_searchBox is not null && !string.Equals(_searchBox.Text ?? string.Empty, text, StringComparison.Ordinal))
        {
            _syncingSearchText = true;
            try
            {
                _searchBox.Text = text;
            }
            finally
            {
                _syncingSearchText = false;
            }
        }

        SyncClearButtonVisibility();
        if (ResultsContent is null && _isOpen)
            RebuildResults();
    }

    private void SetSearchTextInternal(string value, bool raiseEvent)
    {
        _syncingSearchText = true;
        try
        {
            if (_searchBox is not null && !string.Equals(_searchBox.Text ?? string.Empty, value, StringComparison.Ordinal))
                _searchBox.Text = value;
            if (!string.Equals(SearchText ?? string.Empty, value, StringComparison.Ordinal))
                SetCurrentValue(SearchTextProperty, value);
        }
        finally
        {
            _syncingSearchText = false;
        }

        SyncClearButtonVisibility();
        if (raiseEvent)
            SearchTextChanged?.Invoke(this, value);
        if (ResultsContent is null && _isOpen)
            RebuildResults();
    }

    private void OnSearchBoxTextChanged()
    {
        if (_syncingSearchText) return;
        var text = _searchBox?.Text ?? string.Empty;

        _syncingSearchText = true;
        try
        {
            SetCurrentValue(SearchTextProperty, text);
        }
        finally
        {
            _syncingSearchText = false;
        }

        SyncClearButtonVisibility();
        SearchTextChanged?.Invoke(this, text);

        if (ResultsContent is null)
        {
            RebuildResults();
            Dispatcher.UIThread.Post(() => SetActiveIndex(_visibleRows.Count > 0 ? 0 : -1, animate: false), DispatcherPriority.Loaded);
        }
    }

    private void SubmitSearch()
    {
        var text = SearchText ?? string.Empty;
        SearchSubmitted?.Invoke(this, text);
        var command = SearchCommand;
        if (command is not null && command.CanExecute(text))
            command.Execute(text);
    }

    private sealed class PooledCommandRow
    {
        public Border Root { get; }
        public PathIcon Icon { get; }
        public TextBlock Title { get; }
        public TextBlock Description { get; }
        public Border ShortcutBadge { get; }
        public TextBlock ShortcutText { get; }
        public int RowIndex;

        public PooledCommandRow(VelaCommandPalette owner)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                ColumnSpacing = 10,
            };

            Icon = new PathIcon
            {
                Width = 15,
                Height = 15,
                VerticalAlignment = VerticalAlignment.Center,
                [!PathIcon.ForegroundProperty] = VelaResourceBinding.Create("VelaTextSecondaryBrush"),
            };
            grid.Children.Add(Icon);

            Title = new TextBlock
            {
                FontSize = 13.5,
                FontWeight = FontWeight.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaForegroundBrush"),
            };
            Description = new TextBlock
            {
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaTextMutedBrush"),
            };

            var copyStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { Title, Description },
            };
            Grid.SetColumn(copyStack, 1);
            grid.Children.Add(copyStack);

            ShortcutText = new TextBlock
            {
                FontSize = 11,
                FontWeight = FontWeight.Medium,
                [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaTextMutedBrush"),
            };
            ShortcutBadge = new Border
            {
                Padding = new Thickness(6, 2),
                CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                [!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaSurfaceBrush"),
                [!Border.BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderBrush"),
                Child = ShortcutText,
            };
            Grid.SetColumn(ShortcutBadge, 2);
            grid.Children.Add(ShortcutBadge);

            Root = new Border
            {
                Height = 38,
                Padding = new Thickness(10, 0),
                CornerRadius = new CornerRadius(9),
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = grid,
            };

            Root.PointerEntered += (_, _) => owner.SetActiveIndex(RowIndex, animate: true);
            Root.PointerPressed += (_, ev) =>
            {
                if (ev.GetCurrentPoint(Root).Properties.IsLeftButtonPressed)
                {
                    owner.ExecuteIndex(RowIndex);
                    ev.Handled = true;
                }
            };
        }

        public void Bind(VelaCommandItem cmd, int index)
        {
            RowIndex = index;
            Icon.Data = cmd.Icon;
            Icon.IsVisible = cmd.Icon is not null;
            Title.Text = cmd.Title;
            var hasDesc = !string.IsNullOrEmpty(cmd.Description);
            Description.Text = hasDesc ? cmd.Description : string.Empty;
            Description.IsVisible = hasDesc;
            var hasShortcut = !string.IsNullOrEmpty(cmd.Shortcut);
            ShortcutText.Text = hasShortcut ? cmd.Shortcut : string.Empty;
            ShortcutBadge.IsVisible = hasShortcut;
        }
    }

    private readonly List<PooledCommandRow> _rowPool = new();
    private readonly List<TextBlock> _groupHeaderPool = new();

    private void RebuildResults()
    {
        if (_resultsHost is null || _emptyState is null) return;
        _resultsHost.Children.Clear();
        _visibleRows.Clear();
        _activeRowIndex = -1;

        var query = _searchBox?.Text?.Trim();
        var hasQuery = !string.IsNullOrEmpty(query);

        var matches = Commands.Where(c =>
            !hasQuery ||
            c.Title.Contains(query!, StringComparison.OrdinalIgnoreCase) ||
            (c.Description?.Contains(query!, StringComparison.OrdinalIgnoreCase) ?? false) ||
            c.Group.Contains(query!, StringComparison.OrdinalIgnoreCase) ||
            (c.Keywords?.Contains(query!, StringComparison.OrdinalIgnoreCase) ?? false))
            .GroupBy(c => c.Group)
            .ToList();

        _emptyState.IsVisible = matches.Count == 0;
        if (matches.Count == 0)
        {
            _hlOpacity.Jump(0);
            if (_highlight is not null) _highlight.Opacity = 0;
            return;
        }

        var groupIdx = 0;
        var rowPoolIdx = 0;
        foreach (var group in matches)
        {
            TextBlock header;
            if (groupIdx < _groupHeaderPool.Count)
            {
                header = _groupHeaderPool[groupIdx];
            }
            else
            {
                header = new TextBlock
                {
                    FontSize = 11.5,
                    FontWeight = FontWeight.Medium,
                    Margin = new Thickness(10, 8, 10, 3),
                    [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaTextMutedBrush"),
                };
                _groupHeaderPool.Add(header);
            }
            groupIdx++;
            header.Text = group.Key;
            _resultsHost.Children.Add(header);

            foreach (var cmd in group)
            {
                var rowIndex = _visibleRows.Count;
                PooledCommandRow pooled;
                if (rowPoolIdx < _rowPool.Count)
                {
                    pooled = _rowPool[rowPoolIdx];
                }
                else
                {
                    pooled = new PooledCommandRow(this);
                    _rowPool.Add(pooled);
                }
                rowPoolIdx++;
                pooled.Bind(cmd, rowIndex);
                _visibleRows.Add((cmd, pooled.Root));
                _resultsHost.Children.Add(pooled.Root);
            }
        }
    }

    private void SetActiveIndex(int index, bool animate)
    {
        if (index < 0 || index >= _visibleRows.Count || _resultsTrack is null || _highlight is null)
        {
            _activeRowIndex = -1;
            _hlOpacity.SetTarget(0.0, VelaMotionTokens.Springs.Snappy);
            _runner.Wake();
            return;
        }

        _activeRowIndex = index;
        var row = _visibleRows[index].Row;
        var origin = row.TranslatePoint(new Point(0, 0), _resultsTrack);
        if (!origin.HasValue) return;

        _highlight.Width = Math.Max(0, _resultsTrack.Bounds.Width);
        _highlight.Height = row.Bounds.Height;

        if (!_hlPlaced || !animate || VelaMotion.IsReducedMotionEffective(this))
        {
            _hlPlaced = true;
            _hlY.Jump(origin.Value.Y);
            _hlOpacity.Jump(1.0);
            ApplyHighlight();
            return;
        }

        _hlY.SetTarget(origin.Value.Y, VelaMotionTokens.Springs.Snappy);
        _hlOpacity.SetTarget(1.0, VelaMotionTokens.Springs.Snappy);
        _runner.Wake();
    }

    private void ExecuteIndex(int index)
    {
        if (index < 0 || index >= _visibleRows.Count) return;
        var item = _visibleRows[index].Item;
        Close();
        item.Execute?.Invoke();
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (VelaImeHelper.IsComposing(_searchBox) || VelaImeHelper.IsComposing(e))
            return;

        if (ResultsContent is not null)
        {
            if (e.Key == Key.Enter)
            {
                SubmitSearch();
                e.Handled = true;
            }
            return;
        }

        if (_visibleRows.Count == 0)
        {
            if (e.Key == Key.Enter && (SearchCommand is not null || SearchSubmitted is not null))
            {
                SubmitSearch();
                e.Handled = true;
            }
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                SetActiveIndex(_activeRowIndex < _visibleRows.Count - 1 ? _activeRowIndex + 1 : 0, animate: true);
                e.Handled = true;
                break;
            case Key.Up:
                SetActiveIndex(_activeRowIndex > 0 ? _activeRowIndex - 1 : _visibleRows.Count - 1, animate: true);
                e.Handled = true;
                break;
            case Key.Enter:
                ExecuteIndex(_activeRowIndex >= 0 ? _activeRowIndex : 0);
                e.Handled = true;
                break;
        }
    }

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;

        if (e.Key == Key.Escape && _isOpen && CloseOnEscape)
        {
            if (VelaImeHelper.IsComposing(_searchBox) || VelaImeHelper.IsComposing(e, _attachedTopLevel))
                return;

            Close();
            e.Handled = true;
            return;
        }

        if (EnableGlobalShortcut && e.Key == Key.K &&
            (e.KeyModifiers.HasFlag(KeyModifiers.Meta) || e.KeyModifiers.HasFlag(KeyModifiers.Control)))
        {
            Toggle();
            e.Handled = true;
        }
    }

    private bool OnTick(double dt)
    {
        var active = _scrimOpacity.Step(dt);
        active |= _panelOpacity.Step(dt);
        active |= _panelScale.Step(dt);
        active |= _panelY.Step(dt);
        active |= _hlY.Step(dt);
        active |= _hlOpacity.Step(dt);

        ApplyPanelVisuals();
        ApplyHighlight();

        if (!active && !_isOpen && _overlayLayer is not null)
            _overlayLayer.IsVisible = false;

        return active;
    }

    private void ApplyPanelVisuals()
    {
        if (_scrim is not null)
            _scrim.Opacity = Math.Clamp(_scrimOpacity.Value, 0.0, 1.0);
        if (_panelWrapper is not null)
            _panelWrapper.Opacity = Math.Clamp(_panelOpacity.Value, 0.0, 1.0);
        if (_panelScaleTransform is not null)
        {
            var s = Math.Max(0.5, _panelScale.Value);
            _panelScaleTransform.ScaleX = s;
            _panelScaleTransform.ScaleY = s;
        }
        if (_panelTranslateTransform is not null)
            _panelTranslateTransform.Y = _panelY.Value;
    }

    private void ApplyHighlight()
    {
        if (_highlight is null || _hlTranslate is null) return;
        _hlTranslate.Y = _hlY.Value;
        _highlight.Opacity = Math.Clamp(_hlOpacity.Value, 0.0, 1.0);
    }
}
