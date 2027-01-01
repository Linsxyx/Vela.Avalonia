using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

public enum VelaNavigationBarDisplayMode
{
    Inline,
    LargeTitle,
}

public enum VelaScrollEdgeStyle
{
    None,
    Soft,
    SoftBlur,
}

/// <summary>
/// Safe-area-aware page header. Without an explicit <see cref="BackCommand"/>,
/// the back button pops the nearest enclosing <see cref="VelaNavigationStack"/>.
/// </summary>
[TemplatePart("PART_Back", typeof(Button))]
[TemplatePart("PART_BackGlass", typeof(Border))]
[TemplatePart("PART_InlineTitle", typeof(Control))]
[TemplatePart("PART_LargeTitle", typeof(Control))]
[TemplatePart("PART_LargeTitleHost", typeof(Control))]
[TemplatePart("PART_Leading", typeof(Control))]
[TemplatePart("PART_PrimaryRow", typeof(Control))]
[TemplatePart("PART_SafeArea", typeof(VelaSafeArea))]
[TemplatePart("PART_Surface", typeof(Border))]
[TemplatePart("PART_Trailing", typeof(Control))]
public class VelaNavigationBar : TemplatedControl
{
    private const double SharedTitleHeight = 48;
    private const double LargeTitleHeight = 40;
    private const double SoftEdgeFeatherHeight = 20;
    private const double SoftBlurFeatherHeight = 40;

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<VelaNavigationBar, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<VelaNavigationBar, string?>(nameof(Subtitle));

    public static readonly StyledProperty<bool> ShowBackButtonProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(ShowBackButton));

    public static readonly StyledProperty<ICommand?> BackCommandProperty =
        AvaloniaProperty.Register<VelaNavigationBar, ICommand?>(nameof(BackCommand));

    public static readonly StyledProperty<object?> LeadingContentProperty =
        AvaloniaProperty.Register<VelaNavigationBar, object?>(nameof(LeadingContent));

    public static readonly StyledProperty<object?> TrailingContentProperty =
        AvaloniaProperty.Register<VelaNavigationBar, object?>(nameof(TrailingContent));

    public static readonly StyledProperty<bool> ApplyTopSafeAreaProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(ApplyTopSafeArea), true);

    public static readonly StyledProperty<VelaSurfaceMaterial> SurfaceMaterialProperty =
        AvaloniaProperty.Register<VelaNavigationBar, VelaSurfaceMaterial>(nameof(SurfaceMaterial));

    public static readonly StyledProperty<VelaNavigationBarDisplayMode> DisplayModeProperty =
        AvaloniaProperty.Register<VelaNavigationBar, VelaNavigationBarDisplayMode>(nameof(DisplayMode));

    public static readonly StyledProperty<double> ScrollOffsetProperty =
        AvaloniaProperty.Register<VelaNavigationBar, double>(nameof(ScrollOffset), validate: double.IsFinite);

    public static readonly StyledProperty<double> CollapseDistanceProperty =
        AvaloniaProperty.Register<VelaNavigationBar, double>(nameof(CollapseDistance), 48,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<bool> CollapseLayoutHeightProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(CollapseLayoutHeight));

    public static readonly DirectProperty<VelaNavigationBar, double> CollapseProgressProperty =
        AvaloniaProperty.RegisterDirect<VelaNavigationBar, double>(nameof(CollapseProgress), bar => bar.CollapseProgress);

    public static readonly StyledProperty<bool> UseGlassChromeProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(UseGlassChrome));

    public static readonly StyledProperty<VelaScrollEdgeStyle> ScrollEdgeStyleProperty =
        AvaloniaProperty.Register<VelaNavigationBar, VelaScrollEdgeStyle>(nameof(ScrollEdgeStyle));

    public VelaNavigationBarDisplayMode DisplayMode { get => GetValue(DisplayModeProperty); set => SetValue(DisplayModeProperty, value); }
    public double ScrollOffset { get => GetValue(ScrollOffsetProperty); set => SetValue(ScrollOffsetProperty, value); }
    public double CollapseDistance { get => GetValue(CollapseDistanceProperty); set => SetValue(CollapseDistanceProperty, value); }

    /// <summary>
    /// Set to true for a header in an auto-sized row that must shrink with its title.
    /// By default the bar overlays scrolling content and keeps its expanded layout height.
    /// </summary>
    public bool CollapseLayoutHeight { get => GetValue(CollapseLayoutHeightProperty); set => SetValue(CollapseLayoutHeightProperty, value); }

    public double CollapseProgress => _collapseProgress;
    public bool UseGlassChrome { get => GetValue(UseGlassChromeProperty); set => SetValue(UseGlassChromeProperty, value); }
    public VelaScrollEdgeStyle ScrollEdgeStyle { get => GetValue(ScrollEdgeStyleProperty); set => SetValue(ScrollEdgeStyleProperty, value); }

    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public bool ShowBackButton { get => GetValue(ShowBackButtonProperty); set => SetValue(ShowBackButtonProperty, value); }
    public ICommand? BackCommand { get => GetValue(BackCommandProperty); set => SetValue(BackCommandProperty, value); }
    public object? LeadingContent { get => GetValue(LeadingContentProperty); set => SetValue(LeadingContentProperty, value); }
    public object? TrailingContent { get => GetValue(TrailingContentProperty); set => SetValue(TrailingContentProperty, value); }
    public bool ApplyTopSafeArea { get => GetValue(ApplyTopSafeAreaProperty); set => SetValue(ApplyTopSafeAreaProperty, value); }
    public VelaSurfaceMaterial SurfaceMaterial { get => GetValue(SurfaceMaterialProperty); set => SetValue(SurfaceMaterialProperty, value); }

    private Button? _back;
    private Border? _backGlass;
    private Border? _surface;
    private VelaSafeArea? _safeArea;
    private Control? _primaryRow;
    private Control? _largeHost;
    private Control? _large;
    private Control? _inline;
    private Control? _leading;
    private Control? _trailing;
    private readonly TranslateTransform _largeOffset = new();
    private readonly TranslateTransform _inlineOffset = new();
    private VelaNavigationStack? _stack;
    private double _slideOpacity = 1;
    private double _collapseProgress = 1;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _stack = this.FindAncestorOfType<VelaNavigationStack>();
        _stack?.RegisterBar(this);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _stack?.UnregisterBar(this);
        _stack = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_back is not null)
            _back.Click -= OnBackClick;
        if (_leading is not null)
            _leading.SizeChanged -= OnActionsChanged;
        if (_trailing is not null)
            _trailing.SizeChanged -= OnActionsChanged;
        _back = e.NameScope.Find<Button>("PART_Back");
        _backGlass = e.NameScope.Find<Border>("PART_BackGlass");
        if (_back is not null)
            _back.Click += OnBackClick;
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _safeArea = e.NameScope.Find<VelaSafeArea>("PART_SafeArea");
        _primaryRow = e.NameScope.Find<Control>("PART_PrimaryRow");
        _largeHost = e.NameScope.Find<Control>("PART_LargeTitleHost");
        _large = e.NameScope.Find<Control>("PART_LargeTitle");
        if (_large is not null)
            _large.RenderTransform = _largeOffset;
        _inline = e.NameScope.Find<Control>("PART_InlineTitle");
        if (_inline is not null)
            _inline.RenderTransform = _inlineOffset;
        _leading = e.NameScope.Find<Control>("PART_Leading");
        _trailing = e.NameScope.Find<Control>("PART_Trailing");
        if (_leading is not null)
            _leading.SizeChanged += OnActionsChanged;
        if (_trailing is not null)
            _trailing.SizeChanged += OnActionsChanged;
        UpdateChrome();
        UpdateCollapse(force: true);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ApplyTopSafeAreaProperty || change.Property == SurfaceMaterialProperty)
            UpdateChrome();
        else if (change.Property == ScrollEdgeStyleProperty)
        {
            UpdateChrome();
            UpdateCollapse(force: true);
        }
        else if (change.Property == DisplayModeProperty || change.Property == CollapseLayoutHeightProperty ||
                 change.Property == ShowBackButtonProperty || change.Property == LeadingContentProperty)
            UpdateCollapse(force: true);
        else if (change.Property == ScrollOffsetProperty || change.Property == CollapseDistanceProperty)
            UpdateCollapse();
    }

    private void UpdateChrome()
    {
        if (_safeArea is not null)
            _safeArea.Edges = ApplyTopSafeArea ? VelaSafeAreaEdges.Top : VelaSafeAreaEdges.None;
        if (ScrollEdgeStyle == VelaScrollEdgeStyle.SoftBlur)
        {
            if (_surface is not null)
            {
                _surface.CornerRadius = default;
                _surface.Child = VelaSurfaceRegistry.CreateProgressiveBlur(new VelaProgressiveBlurRequest
                {
                    Edge = VelaProgressiveBlurEdge.Top,
                    BlurRadius = MobileChrome.IsMobile ? 16 : 20,
                    FeatherStart = 0.58,
                    TintBrushResourceKey = "VelaMobileSoftBlurTintBrush",
                }) ?? new Border
                {
                    [!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaMobileSoftEdgeBrush"),
                };
            }
            return;
        }
        if (ScrollEdgeStyle == VelaScrollEdgeStyle.Soft)
        {
            if (_surface is not null)
            {
                _surface.CornerRadius = default;
                _surface.Child = new Border
                {
                    [!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaMobileSoftEdgeBrush"),
                };
            }
            return;
        }
        MobileChrome.ApplySurface(_surface, SurfaceMaterial, reduceBlur: MobileChrome.IsMobile);
    }

    private bool SharesPrimaryRow => DisplayMode == VelaNavigationBarDisplayMode.LargeTitle &&
        !ShowBackButton && LeadingContent is null;

    private void OnActionsChanged(object? sender, SizeChangedEventArgs e) => UpdateTitleInsets();

    private void UpdateTitleInsets()
    {
        var trailingWidth = _trailing?.Bounds.Width ?? 0;
        if (_inline is not null)
            _inline.Margin = new Thickness(Math.Max(_leading?.Bounds.Width ?? 0, trailingWidth) + 6, 0);
        // Clip the moving title outside the trailing action even during a horizontal page slide.
        if (_largeHost is not null)
            _largeHost.Margin = SharesPrimaryRow ? new Thickness(0, 0, trailingWidth + 12, 0) : default;
    }

    private void UpdateCollapse(bool force = false)
    {
        var largeTitle = DisplayMode == VelaNavigationBarDisplayMode.LargeTitle;
        var p = largeTitle ? Math.Clamp(ScrollOffset / CollapseDistance, 0, 1) : 1;
        var showSurface = p > 0.25;
        // Never skip an endpoint or a visibility transition, even for very small offsets.
        if (!force && (p == _collapseProgress || (p is > 0 and < 1 && Math.Abs(p - _collapseProgress) < 0.0005 &&
            showSurface == (_collapseProgress > 0.25))))
            return;

        SetAndRaise(CollapseProgressProperty, ref _collapseProgress, p);
        UpdateTitles();
        if (_large is null || _inline is null || _surface is null)
            return;

        var overlay = largeTitle && !CollapseLayoutHeight;
        var shared = SharesPrimaryRow;
        var height = shared ? SharedTitleHeight : LargeTitleHeight;
        if (force)
        {
            if (_largeHost is not null)
                Grid.SetRow(_largeHost, shared ? 0 : 1);
            UpdateTitleInsets();
            var softFeather = overlay
                ? ScrollEdgeStyle switch
                {
                    VelaScrollEdgeStyle.Soft => SoftEdgeFeatherHeight,
                    VelaScrollEdgeStyle.SoftBlur => SoftBlurFeatherHeight,
                    _ => 0,
                }
                : 0;
            _surface.Margin = overlay && !shared
                ? new Thickness(0, 0, 0, LargeTitleHeight - softFeather)
                : new Thickness(0, 0, 0, -softFeather);
        }
        if (force || !overlay)
        {
            var collapsedHeight = shared ? _primaryRow?.MinHeight ?? 0 : 0;
            _large.Height = overlay ? height : height + (collapsedHeight - height) * p;
            _large.IsVisible = overlay || p < 1;
        }
        _largeOffset.Y = overlay || shared ? -height * SmoothStep(0, 0.65, p) : 0;
        if (_surface.IsVisible != showSurface)
            _surface.IsVisible = showSurface;
        _surface.Opacity = SmoothStep(0.25, 0.9, p);
    }

    internal void ApplySlide(double progress, bool under)
    {
        _inlineOffset.X = _largeOffset.X = under ? -12 * (1 - progress) : 24 * progress;
        _slideOpacity = under ? 0.35 + 0.65 * progress : 1 - progress;
        UpdateTitles();
    }

    private void UpdateTitles()
    {
        if (_large is not null)
            _large.Opacity = (1 - SmoothStep(0, 0.65, CollapseProgress)) * _slideOpacity;
        if (_inline is not null)
        {
            var reveal = SmoothStep(0.55, 1, CollapseProgress);
            _inlineOffset.Y = 6 * (1 - reveal);
            _inline.Opacity = reveal * _slideOpacity;
        }
        if (_back is not null)
            _back.Opacity = _slideOpacity;
        if (_backGlass is not null)
            _backGlass.Opacity = _slideOpacity;
    }

    private static double SmoothStep(double from, double to, double progress)
    {
        var t = Math.Clamp((progress - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        if (BackCommand is null)
            this.FindAncestorOfType<VelaNavigationStack>()?.Pop();
    }
}
