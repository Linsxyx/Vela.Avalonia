using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

public enum VelaNavigationBarDisplayMode
{
    Inline,
    LargeTitle,
}

/// <summary>
/// Safe-area-aware page header. Without an explicit <see cref="BackCommand"/>,
/// the back button pops the nearest enclosing <see cref="VelaNavigationStack"/>.
/// </summary>
public class VelaNavigationBar : TemplatedControl
{
    private const double LargeTitleHeight = 48;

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
        AvaloniaProperty.Register<VelaNavigationBar, double>(nameof(CollapseDistance), LargeTitleHeight,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<bool> CollapseLayoutHeightProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(CollapseLayoutHeight));

    public static readonly DirectProperty<VelaNavigationBar, double> CollapseProgressProperty =
        AvaloniaProperty.RegisterDirect<VelaNavigationBar, double>(nameof(CollapseProgress), bar => bar.CollapseProgress);

    public static readonly StyledProperty<bool> UseGlassChromeProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(UseGlassChrome));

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

    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public bool ShowBackButton { get => GetValue(ShowBackButtonProperty); set => SetValue(ShowBackButtonProperty, value); }
    public ICommand? BackCommand { get => GetValue(BackCommandProperty); set => SetValue(BackCommandProperty, value); }
    public object? LeadingContent { get => GetValue(LeadingContentProperty); set => SetValue(LeadingContentProperty, value); }
    public object? TrailingContent { get => GetValue(TrailingContentProperty); set => SetValue(TrailingContentProperty, value); }
    public bool ApplyTopSafeArea { get => GetValue(ApplyTopSafeAreaProperty); set => SetValue(ApplyTopSafeAreaProperty, value); }
    public VelaSurfaceMaterial SurfaceMaterial { get => GetValue(SurfaceMaterialProperty); set => SetValue(SurfaceMaterialProperty, value); }

    private Button? _back;
    private Border? _surface;
    private VelaSafeArea? _safeArea;
    private Control? _large;
    private Control? _inline;
    private Control? _leading;
    private Control? _trailing;
    private readonly TranslateTransform _largeOffset = new();
    private double _collapseProgress = 1;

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
        if (_back is not null)
            _back.Click += OnBackClick;
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _safeArea = e.NameScope.Find<VelaSafeArea>("PART_SafeArea");
        _large = e.NameScope.Find<Control>("PART_LargeTitle");
        if (_large is not null)
            _large.RenderTransform = _largeOffset;
        _inline = e.NameScope.Find<Control>("PART_InlineTitle");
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
        else if (change.Property == DisplayModeProperty || change.Property == CollapseLayoutHeightProperty)
            UpdateCollapse(force: true);
        else if (change.Property == ScrollOffsetProperty || change.Property == CollapseDistanceProperty)
            UpdateCollapse();
    }

    private void UpdateChrome()
    {
        if (_safeArea is not null)
            _safeArea.Edges = ApplyTopSafeArea ? VelaSafeAreaEdges.Top : VelaSafeAreaEdges.None;
        var material = MobileChrome.IsMobile && SurfaceMaterial == VelaSurfaceMaterial.LiquidGlass
            ? VelaSurfaceMaterial.Frosted : SurfaceMaterial;
        MobileChrome.ApplySurface(_surface, material, reduceBlur: MobileChrome.IsMobile);
    }

    private void OnActionsChanged(object? sender, SizeChangedEventArgs e)
    {
        if (_inline is null)
            return;
        var inset = Math.Max(_leading?.Bounds.Width ?? 0, _trailing?.Bounds.Width ?? 0) + 6;
        _inline.Margin = new Thickness(inset, 0);
    }

    private void UpdateCollapse(bool force = false)
    {
        var largeTitle = DisplayMode == VelaNavigationBarDisplayMode.LargeTitle;
        var p = largeTitle ? Math.Clamp(ScrollOffset / CollapseDistance, 0, 1) : 1;
        var showSurface = p > 0.01;
        // Never skip an endpoint or a visibility transition, even for very small offsets.
        if (!force && (p == _collapseProgress || (p is > 0 and < 1 && Math.Abs(p - _collapseProgress) < 0.0005 &&
            showSurface == (_collapseProgress > 0.01))))
            return;

        SetAndRaise(CollapseProgressProperty, ref _collapseProgress, p);
        if (_large is null || _inline is null || _surface is null)
            return;

        var overlay = largeTitle && !CollapseLayoutHeight;
        // Only the inline row and safe area need a backdrop in overlay mode.
        if (force)
            _surface.Margin = overlay ? new Thickness(0, 0, 0, LargeTitleHeight) : default;
        if (force || !overlay)
        {
            _large.Height = overlay ? LargeTitleHeight : LargeTitleHeight * (1 - p);
            _large.IsVisible = overlay || p < 1;
        }
        _largeOffset.Y = overlay ? -LargeTitleHeight * p : 0;
        if (_surface.IsVisible != showSurface)
            _surface.IsVisible = showSurface;
        _large.Opacity = 1 - p;
        _inline.Opacity = _surface.Opacity = p;
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        if (BackCommand is null)
            this.FindAncestorOfType<VelaNavigationStack>()?.Pop();
    }
}
