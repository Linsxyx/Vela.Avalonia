using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Vela.Avalonia.Primitives;

namespace Vela.Avalonia.Controls;

public enum VelaMobileScrollDirection
{
    None,
    Up,
    Down,
}

/// <summary>
/// Tracks excursions from the last low or high point, so small reversals do not
/// toggle the dock. Offsets and thresholds are in device-independent pixels.
/// </summary>
public sealed class VelaMobileScrollTracker
{
    private double _pivot;
    private double _directionAnchor;
    private bool _minimized;

    public double ScrollOffset { get; private set; }
    public VelaMobileScrollDirection ScrollDirection { get; private set; }

    public bool IsMinimized
    {
        get => _minimized;
        set
        {
            if (_minimized == value)
                return;
            _minimized = value;
            _pivot = ScrollOffset;
        }
    }

    public void Update(double offset)
    {
        if (!double.IsFinite(offset))
            return;
        offset = Math.Max(0, offset);
        if (offset == ScrollOffset)
            return;

        ScrollOffset = offset;

        // Ignore subpixel reversals for direction and minimize hysteresis while keeping
        // ScrollOffset continuous for scroll-linked headers, and always settle at the top.
        if (offset == _directionAnchor || (offset > 0 && Math.Abs(offset - _directionAnchor) < 0.5))
            return;

        ScrollDirection = offset > _directionAnchor ? VelaMobileScrollDirection.Down : VelaMobileScrollDirection.Up;
        _directionAnchor = offset;
        if (IsMinimized)
        {
            _pivot = Math.Max(_pivot, offset);
            if (offset <= 8 || _pivot - offset >= 20)
                IsMinimized = false;
        }
        else
        {
            _pivot = Math.Min(_pivot, offset);
            if (offset >= 48 && offset - _pivot >= 32)
                IsMinimized = true;
        }
    }
}

/// <summary>Set TrackScroll on a ScrollViewer, ListBox or container to publish vertical scroll state.</summary>
public static class VelaMobileChrome
{
    public static readonly AttachedProperty<bool> TrackScrollProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("TrackScroll", typeof(VelaMobileChrome));
    public static readonly AttachedProperty<double> ScrollOffsetProperty =
        AvaloniaProperty.RegisterAttached<Control, double>("ScrollOffset", typeof(VelaMobileChrome));
    public static readonly AttachedProperty<VelaMobileScrollDirection> ScrollDirectionProperty =
        AvaloniaProperty.RegisterAttached<Control, VelaMobileScrollDirection>("ScrollDirection", typeof(VelaMobileChrome));
    public static readonly AttachedProperty<bool> IsMinimizedProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsMinimized", typeof(VelaMobileChrome));

    public static bool GetTrackScroll(Control host) => host.GetValue(TrackScrollProperty);
    public static void SetTrackScroll(Control host, bool value) => host.SetValue(TrackScrollProperty, value);
    public static double GetScrollOffset(Control host) => host.GetValue(ScrollOffsetProperty);
    public static VelaMobileScrollDirection GetScrollDirection(Control host) => host.GetValue(ScrollDirectionProperty);
    public static bool GetIsMinimized(Control host) => host.GetValue(IsMinimizedProperty);
    public static void SetIsMinimized(Control host, bool value) => host.SetValue(IsMinimizedProperty, value);

    private static readonly ConditionalWeakTable<Control, Subscription> Subscriptions = new();

    static VelaMobileChrome()
    {
        TrackScrollProperty.Changed.AddClassHandler<Control>((host, _) =>
        {
            if (GetTrackScroll(host))
                Subscriptions.GetValue(host, static control => new Subscription(control));
            else if (Subscriptions.TryGetValue(host, out var subscription))
            {
                subscription.Dispose();
                Subscriptions.Remove(host);
            }
        });
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Control _host;
        private readonly VelaMobileScrollTracker _tracker = new();
        private ScrollViewer? _viewer;
        private VelaGlassInteractionState? _interaction;

        public Subscription(Control host)
        {
            _host = host;
            host.AttachedToVisualTree += OnAttached;
            host.DetachedFromVisualTree += OnDetached;
            if (host.IsAttachedToVisualTree())
                Connect();
        }

        public void Dispose()
        {
            _host.AttachedToVisualTree -= OnAttached;
            _host.DetachedFromVisualTree -= OnDetached;
            Disconnect();
            SetState(0, VelaMobileScrollDirection.None, false);
        }

        private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Connect();
        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Disconnect();

        private void Connect()
        {
            _viewer = _host as ScrollViewer ?? _host.FindDescendantOfType<ScrollViewer>();
            if (_viewer is null)
            {
                // A ListBox template may not have been instantiated at attachment.
                _host.LayoutUpdated += DiscoverViewer;
                return;
            }

            if (TopLevel.GetTopLevel(_host) is { } top)
                _interaction = VelaGlassInteractionState.For(top);
            _viewer.PropertyChanged += OnViewerChanged;
            if (_viewer != _host)
                _viewer.DetachedFromVisualTree += OnViewerDetached;
            Publish();
        }

        private void DiscoverViewer(object? sender, EventArgs e)
        {
            _host.LayoutUpdated -= DiscoverViewer;
            Connect();
        }

        private void OnViewerDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            Disconnect();
            if (_host.IsAttachedToVisualTree())
                _host.LayoutUpdated += DiscoverViewer;
        }

        private void Disconnect()
        {
            _host.LayoutUpdated -= DiscoverViewer;
            if (_viewer is null)
                return;
            _viewer.PropertyChanged -= OnViewerChanged;
            _viewer.DetachedFromVisualTree -= OnViewerDetached;
            _viewer = null;
            _interaction = null;
        }

        private void OnViewerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ScrollViewer.OffsetProperty)
            {
                _interaction?.ReportScroll();
                Publish();
            }
        }

        private void Publish()
        {
            // The orb can be tapped to expand independently of scrolling.
            _tracker.IsMinimized = GetIsMinimized(_host);
            _tracker.Update(_viewer!.Offset.Y);
            SetState(_tracker.ScrollOffset, _tracker.ScrollDirection, _tracker.IsMinimized);
        }

        private void SetState(double offset, VelaMobileScrollDirection direction, bool minimized)
        {
            if (GetScrollOffset(_host) != offset)
                _host.SetCurrentValue(ScrollOffsetProperty, offset);
            if (GetScrollDirection(_host) != direction)
                _host.SetCurrentValue(ScrollDirectionProperty, direction);
            if (GetIsMinimized(_host) != minimized)
                _host.SetCurrentValue(IsMinimizedProperty, minimized);
        }
    }
}
