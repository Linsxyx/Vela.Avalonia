using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Vela.Avalonia.Motion;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Per-<see cref="TopLevel"/> render suspension tracker aggregating <see cref="VelaAppLifecycle.IsBackgroundSuspended"/>
/// with desktop <see cref="Window"/> visibility and minimized state.
/// Uses reference-counted hooks so detached controls and closed windows remain fully GC-collectable.
/// </summary>
public sealed class VelaTopLevelSuspension
{
    private static readonly ConditionalWeakTable<TopLevel, VelaTopLevelSuspension> Trackers = new();

    private readonly WeakReference<TopLevel> _topLevelRef;
    private readonly List<Action<bool>> _subscribers = new(4);
    private bool _hooksAttached;
    private bool _windowHiddenOrMinimized;
    private bool _lastSuspended;

    private VelaTopLevelSuspension(TopLevel topLevel)
    {
        _topLevelRef = new WeakReference<TopLevel>(topLevel);
        _windowHiddenOrMinimized = ComputeWindowHiddenOrMinimized(topLevel);
        _lastSuspended = ComputeIsSuspended();
    }

    public static VelaTopLevelSuspension For(TopLevel topLevel)
    {
        ArgumentNullException.ThrowIfNull(topLevel);
        return Trackers.GetValue(topLevel, static tl => new VelaTopLevelSuspension(tl));
    }

    public static IDisposable? Subscribe(Visual visual, Action<bool> onChanged, out bool isSuspended)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(onChanged);

        var topLevel = TopLevel.GetTopLevel(visual);
        if (topLevel is null)
        {
            isSuspended = VelaAppLifecycle.IsBackgroundSuspended;
            return null;
        }

        var tracker = For(topLevel);
        var subscription = tracker.Subscribe(onChanged);
        isSuspended = tracker.IsSuspended;
        return subscription;
    }

    public bool IsSuspended
    {
        get
        {
            if (!_hooksAttached && _topLevelRef.TryGetTarget(out var topLevel))
                _windowHiddenOrMinimized = ComputeWindowHiddenOrMinimized(topLevel);
            return ComputeIsSuspended();
        }
    }

    public IDisposable Subscribe(Action<bool> onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        _subscribers.Add(onChanged);
        if (_subscribers.Count == 1)
            AttachHooks();
        return new Subscription(this, onChanged);
    }

    private void Unsubscribe(Action<bool> onChanged)
    {
        if (!_subscribers.Remove(onChanged))
            return;
        if (_subscribers.Count == 0)
            DetachHooks();
    }

    private void AttachHooks()
    {
        if (_hooksAttached)
            return;

        _hooksAttached = true;
        VelaAppLifecycle.BackgroundSuspendedChanged += OnAppBackgroundChanged;
        if (_topLevelRef.TryGetTarget(out var topLevel))
        {
            if (topLevel is Window window)
                window.PropertyChanged += OnWindowPropertyChanged;
            _windowHiddenOrMinimized = ComputeWindowHiddenOrMinimized(topLevel);
        }
        else
        {
            _windowHiddenOrMinimized = false;
        }
        _lastSuspended = ComputeIsSuspended();
    }

    private void DetachHooks()
    {
        if (!_hooksAttached)
            return;

        _hooksAttached = false;
        VelaAppLifecycle.BackgroundSuspendedChanged -= OnAppBackgroundChanged;
        if (_topLevelRef.TryGetTarget(out var topLevel) && topLevel is Window window)
            window.PropertyChanged -= OnWindowPropertyChanged;
    }

    private void OnAppBackgroundChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
            NotifyIfChanged();
        else
            Dispatcher.UIThread.Post(NotifyIfChanged);
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != Visual.IsVisibleProperty && e.Property != Window.WindowStateProperty)
            return;

        if (sender is Window window)
            _windowHiddenOrMinimized = ComputeWindowHiddenOrMinimized(window);
        NotifyIfChanged();
    }

    private void NotifyIfChanged()
    {
        if (!_hooksAttached)
            return;

        var suspended = ComputeIsSuspended();
        if (suspended == _lastSuspended)
            return;

        _lastSuspended = suspended;
        if (_subscribers.Count == 0)
            return;

        // Snapshot so callbacks may attach/detach controls safely during notification.
        var snapshot = _subscribers.ToArray();
        for (var i = 0; i < snapshot.Length; i++)
            snapshot[i](suspended);
    }

    private bool ComputeIsSuspended() => VelaAppLifecycle.IsBackgroundSuspended || _windowHiddenOrMinimized;

    private static bool ComputeWindowHiddenOrMinimized(TopLevel topLevel) =>
        topLevel is Window window && (!window.IsVisible || window.WindowState == WindowState.Minimized);

    private sealed class Subscription(VelaTopLevelSuspension owner, Action<bool> callback) : IDisposable
    {
        private VelaTopLevelSuspension? _owner = owner;
        private Action<bool>? _callback = callback;

        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            var callback = Interlocked.Exchange(ref _callback, null);
            if (owner is not null && callback is not null)
                owner.Unsubscribe(callback);
        }
    }
}
