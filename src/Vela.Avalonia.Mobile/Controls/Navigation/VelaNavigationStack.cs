using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Metadata;
using Vela.Avalonia.Mobile;

namespace Vela.Avalonia.Controls;

/// <summary>
/// A mobile page stack. The root counts towards <see cref="Depth"/>. Only the current
/// page and its transition partner participate in layout. A cancelled edge swipe
/// leaves the stack and both pages' navigation lifecycles untouched.
/// </summary>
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

    public static readonly StyledProperty<bool> IsSwipeBackEnabledProperty =
        AvaloniaProperty.Register<VelaNavigationStack, bool>(nameof(IsSwipeBackEnabled), true);

    [Content]
    public object? RootContent { get => GetValue(RootContentProperty); set => SetValue(RootContentProperty, value); }
    public object? CurrentContent => _current;
    public int Depth => _depth;
    public bool CanGoBack => _canGoBack;
    public bool IsSwipeBackEnabled { get => GetValue(IsSwipeBackEnabledProperty); set => SetValue(IsSwipeBackEnabledProperty, value); }

    public event EventHandler<object>? Pushed;
    public event EventHandler<object>? Popped;

    private readonly List<object> _pages = new();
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
            _slide.Jump(0);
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
        ShowLayers(page, previous);
        _slide.Jump(previous is null ? 0 : 1);
        _slide.Animate(0);
        Notify(page, true);
        Pushed?.Invoke(this, page);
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
        if (!interactive)
        {
            ShowLayers(outgoing, CurrentContent);
            _slide.Jump(0);
        }
        _slide.Animate(1, velocity);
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
        ShowLayers(CurrentContent, _pages[^2]);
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

    private void ShowLayers(object? front, object? under)
    {
        if (_front is null || _under is null || _dim is null)
            return;

        ClearLayers();
        _under.Child = Present(under);
        _under.IsVisible = _dim.IsVisible = under is not null;
        _front.BoxShadow = under is null ? default : EdgeShadow;
        _front.Child = Present(front);

        static Control? Present(object? page) => page switch
        {
            null => null,
            Control control => control,
            _ => new ContentPresenter { Content = page },
        };
    }

    private void ApplySlide(double progress)
    {
        var p = Math.Clamp(progress, 0, 1);
        _frontOffset.X = p * Bounds.Width;
        _underOffset.X = (p - 1) * Bounds.Width * 0.28;
        if (_dim is not null)
            _dim.Opacity = 0.18 * (1 - p);
    }

    private void FinishTransition()
    {
        if (_front is null || _under is null || _dim is null)
            return;

        _under.Child = null;
        _under.IsVisible = _dim.IsVisible = false;
        _front.BoxShadow = default;
        if (!ReferenceEquals(_front.Child, CurrentContent) &&
            !(_front.Child is ContentPresenter presenter && ReferenceEquals(presenter.Content, CurrentContent)))
            ShowLayers(CurrentContent, null);
        _slide.Jump(0);
    }
}
