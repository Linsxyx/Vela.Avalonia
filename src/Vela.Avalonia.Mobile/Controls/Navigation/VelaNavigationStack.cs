using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Motion;

namespace Vela.Avalonia.Controls;

/// <summary>
/// A mobile page stack. The root counts towards <see cref="Depth"/>. Only the current
/// page and its transition partner participate in layout. A cancelled edge swipe
/// leaves the stack and both pages' navigation lifecycles untouched.
/// </summary>
[TemplatePart("PART_Dim", typeof(Border))]
[TemplatePart("PART_Front", typeof(Border))]
[TemplatePart("PART_Under", typeof(Border))]
public class VelaNavigationStack : TemplatedControl
{
    public static readonly StyledProperty<object?> RootContentProperty =
        AvaloniaProperty.Register<VelaNavigationStack, object?>(nameof(RootContent));

    public static readonly DirectProperty<VelaNavigationStack, object?> CurrentContentProperty =
        AvaloniaProperty.RegisterDirect<VelaNavigationStack, object?>(nameof(CurrentContent), o => o.CurrentContent);

    public static readonly DirectProperty<VelaNavigationStack, int> DepthProperty =
        AvaloniaProperty.RegisterDirect<VelaNavigationStack, int>(nameof(Depth), o => o.Depth);

    public static readonly DirectProperty<VelaNavigationStack, bool> CanGoBackProperty =
        AvaloniaProperty.RegisterDirect<VelaNavigationStack, bool>(nameof(CanGoBack), o => o.CanGoBack);

    public static readonly DirectProperty<VelaNavigationStack, double> DetailProgressProperty =
        AvaloniaProperty.RegisterDirect<VelaNavigationStack, double>(nameof(DetailProgress), o => o.DetailProgress);

    public static readonly StyledProperty<bool> IsSwipeBackEnabledProperty =
        AvaloniaProperty.Register<VelaNavigationStack, bool>(nameof(IsSwipeBackEnabled), true);

    [Content]
    public object? RootContent { get => GetValue(RootContentProperty); set => SetValue(RootContentProperty, value); }
    public object? CurrentContent => _current;
    public int Depth => _depth;
    public bool CanGoBack => _canGoBack;

    /// <summary>
    /// Zero at the root and one on any detail page. Follows the slide, including a
    /// cancelled swipe back. Bind to <see cref="VelaBottomTabBar.HideProgress"/>.
    /// </summary>
    public double DetailProgress => _detailProgress;

    public bool IsSwipeBackEnabled { get => GetValue(IsSwipeBackEnabledProperty); set => SetValue(IsSwipeBackEnabledProperty, value); }

    public event EventHandler<object>? Pushed;
    public event EventHandler<object>? Popped;

    private readonly List<object> _pages = new();
    private readonly List<VelaNavigationBar> _frontBars = new();
    private readonly List<VelaNavigationBar> _underBars = new();
    private readonly MobileSpring _slide;
    private readonly MobileDrag _swipe;
    private readonly TranslateTransform _frontOffset = new();
    private readonly TranslateTransform _underOffset = new();
    private static readonly BoxShadows EdgeShadow = new(new BoxShadow
    {
        OffsetX = -5, Blur = 18, Color = Color.FromArgb(38, 0, 0, 0),
    });
    private Border? _front;
    private Border? _under;
    private Border? _dim;
    private object? _current;
    private int _depth;
    private bool _canGoBack;
    private bool _rootUnder;
    private double _detailProgress;

    private bool CanAnimate => !VelaMotion.IsReducedMotionEffective(this) && Bounds.Width > 0 &&
        _front is not null && _under is not null && _dim is not null && TopLevel.GetTopLevel(this) is not null;

    public VelaNavigationStack()
    {
        _slide = new MobileSpring(this, ApplySlide, FinishTransition);
        _swipe = new MobileDrag(this, true, BeginSwipe,
            distance => _slide.Jump(Math.Clamp(distance / Math.Max(1, Bounds.Width), 0, 1)), EndSwipe);
        MobileBackHandler.Register(this);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        ClearLayers();
        _front = e.NameScope.Find<Border>("PART_Front");
        _under = e.NameScope.Find<Border>("PART_Under");
        _dim = e.NameScope.Find<Border>("PART_Dim");
        if (_front is not null)
            _front.RenderTransform = _frontOffset;
        if (_under is not null)
            _under.RenderTransform = _underOffset;
        FinishTransition();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == RootContentProperty)
        {
            _swipe.Cancel();
            Notify(CurrentContent, false);
            _pages.Clear();
            if (RootContent is { } root)
                _pages.Add(root);
            UpdateState();
            FinishTransition();
            Notify(CurrentContent, true);
        }
        else if (change.Property == BoundsProperty)
            ApplySlide(_slide.Value);
        else if (change.Property == IsSwipeBackEnabledProperty && !IsSwipeBackEnabled)
            _swipe.Cancel();
    }

    public void Push(object page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (page is Control && _pages.Contains(page))
            throw new InvalidOperationException("A control can only appear once in a navigation stack.");

        _swipe.Cancel();
        var previous = CurrentContent;
        Notify(previous, false);
        _pages.Add(page);
        UpdateState();
        if (previous is null || !CanAnimate)
            FinishTransition();
        else if (ShowLayers(page, previous, rootUnder: Depth == 2))
        {
            // Keep the incoming page offscreen through its first template/layout pass.
            _slide.Jump(1);
            LayoutUpdated += StartPush;
        }
        else
            _slide.Animate(0); // Reverse an in-flight pop of the same page.
        Notify(page, true);
        Pushed?.Invoke(this, page);
    }

    private void StartPush(object? sender, EventArgs e)
    {
        LayoutUpdated -= StartPush;
        _slide.Animate(0);
    }

    public bool Pop() => PopTo(_pages.Count - 2);

    public bool PopToRoot() => PopTo(0);

    private bool PopTo(int index, bool interactive = false, double velocity = 0)
    {
        if (!CanGoBack || index < 0 || index >= _pages.Count - 1)
            return false;

        if (!interactive)
            _swipe.Cancel();
        var outgoing = _pages[^1];
        Notify(outgoing, false);
        _pages.RemoveRange(index + 1, _pages.Count - index - 1);
        UpdateState();
        if (!CanAnimate)
            FinishTransition();
        else
        {
            if (!interactive && ShowLayers(outgoing, CurrentContent, rootUnder: index == 0))
                _slide.Jump(0);
            _slide.Animate(1, velocity);
        }
        Notify(CurrentContent, true);
        Popped?.Invoke(this, outgoing);
        return true;
    }

    private void UpdateState()
    {
        SetAndRaise(CurrentContentProperty, ref _current, _pages.LastOrDefault());
        SetAndRaise(DepthProperty, ref _depth, _pages.Count);
        SetAndRaise(CanGoBackProperty, ref _canGoBack, _pages.Count > 1);
    }

    private static void Notify(object? page, bool entering)
    {
        if (page is IVelaNavigationAware aware)
            NotifyAware(aware, entering);
        if (page is Control { DataContext: IVelaNavigationAware context } && !ReferenceEquals(page, context))
            NotifyAware(context, entering);

        static void NotifyAware(IVelaNavigationAware target, bool entering)
        {
            if (entering) target.OnNavigatedTo();
            else target.OnNavigatedFrom();
        }
    }

    private bool BeginSwipe(Point origin, Visual? source, double distance)
    {
        if (!IsSwipeBackEnabled || !CanGoBack || origin.X > 28 || distance <= 0)
            return false;
        ShowLayers(CurrentContent, _pages[^2], rootUnder: Depth == 2);
        return true;
    }

    internal static bool ShouldPop(double progress, double velocity)
        => velocity > 700 || (velocity >= -700 && progress >= 0.4);

    private void EndSwipe(double velocity, bool cancelled)
    {
        var speed = velocity / Math.Max(1, Bounds.Width);
        if (!cancelled && ShouldPop(_slide.Value, velocity))
            PopTo(_pages.Count - 2, true, speed);
        else
            _slide.Animate(0, speed);
    }

    private void ClearLayers()
    {
        if (_front is not null)
            _front.Child = null;
        if (_under is not null)
            _under.Child = null;
    }

    // Returns false if the same pair is already on screen, so a reversal keeps
    // its position and velocity. Leave the front page attached on swipe start.
    private bool ShowLayers(object? front, object? under, bool rootUnder = false)
    {
        LayoutUpdated -= StartPush;
        _rootUnder = rootUnder;
        if (_front is null || _under is null || _dim is null)
            return false;

        var replaceFront = !IsShowing(_front.Child, front);
        var replaceUnder = !IsShowing(_under.Child, under);
        if (replaceFront)
            _front.Child = null;
        if (replaceUnder)
            _under.Child = Present(under);
        _under.IsVisible = _dim.IsVisible = under is not null;
        _front.BoxShadow = under is null ? default : EdgeShadow;
        if (replaceFront)
            _front.Child = Present(front);
        return replaceFront || replaceUnder;

        static bool IsShowing(Control? child, object? page) =>
            ReferenceEquals(child, page) || (page is not null and not Control &&
                child is ContentPresenter presenter && ReferenceEquals(presenter.Content, page));

        static Control? Present(object? page) => page switch
        {
            null => null,
            Control control => control,
            _ => new ContentPresenter { Content = page },
        };
    }

    // Bars register with their nearest stack as their templates materialize.
    // No visual-tree walks are needed on spring or pointer frames.
    internal void RegisterBar(VelaNavigationBar bar)
    {
        var under = _under?.IsVisualAncestorOf(bar) == true;
        (under ? _underBars : _frontBars).Add(bar);
        bar.ApplySlide(Math.Clamp(_slide.Value, 0, 1), under);
    }

    internal void UnregisterBar(VelaNavigationBar bar)
    {
        _frontBars.Remove(bar);
        _underBars.Remove(bar);
        bar.ApplySlide(0, false);
    }

    private void ApplySlide(double progress)
    {
        var p = Math.Clamp(progress, 0, 1);
        _frontOffset.X = p * Bounds.Width;
        _underOffset.X = (p - 1) * Bounds.Width * 0.28;
        if (_dim is not null)
            _dim.Opacity = 0.18 * (1 - p);
        foreach (var bar in _frontBars)
            bar.ApplySlide(p, false);
        foreach (var bar in _underBars)
            bar.ApplySlide(p, true);
        SetAndRaise(DetailProgressProperty, ref _detailProgress, _rootUnder ? 1 - p : CanGoBack ? 1 : 0);
    }

    private void FinishTransition()
    {
        ShowLayers(CurrentContent, null);
        _slide.Jump(0);
    }
}
