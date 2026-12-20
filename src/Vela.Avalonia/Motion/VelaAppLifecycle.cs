using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Vela.Avalonia.Motion;

/// <summary>
/// Process-wide application background suspension state shared across Vela.Avalonia controls.
/// Automatically tracks Avalonia's <see cref="IActivatableLifetime"/> (<see cref="ActivationKind.Background"/>)
/// while subscribers exist, and allows mobile/desktop hosts or tests to override background state explicitly.
/// </summary>
public static class VelaAppLifecycle
{
    private static readonly object Gate = new();
    private static EventHandler? _changed;
    private static int _subscriberCount;
    private static IActivatableLifetime? _attachedLifetime;
    private static bool _lifetimeBackgrounded;
    private static bool _explicitSuspended;

    public static bool IsBackgroundSuspended => _explicitSuspended || _lifetimeBackgrounded;

    public static event EventHandler? BackgroundSuspendedChanged
    {
        add
        {
            if (value is null) return;
            lock (Gate)
            {
                _changed += value;
                _subscriberCount++;
                EnsureLifetimeHookLocked();
            }
        }
        remove
        {
            if (value is null) return;
            lock (Gate)
            {
                var before = _changed;
                _changed -= value;
                if (!ReferenceEquals(before, _changed) && _subscriberCount > 0)
                {
                    _subscriberCount--;
                    if (_subscriberCount == 0)
                        DetachLifetimeHookLocked();
                }
            }
        }
    }

    public static void SetBackgroundSuspended(bool suspended)
    {
        EventHandler? handlers;
        lock (Gate)
        {
            var wasSuspended = IsBackgroundSuspended;
            _explicitSuspended = suspended;
            if (wasSuspended == IsBackgroundSuspended)
                return;
            handlers = _changed;
        }

        handlers?.Invoke(null, EventArgs.Empty);
    }

    private static void EnsureLifetimeHookLocked()
    {
        var current = Application.Current?.TryGetFeature<IActivatableLifetime>();
        if (ReferenceEquals(_attachedLifetime, current))
            return;

        DetachLifetimeHookLocked();
        if (current is null)
            return;

        _attachedLifetime = current;
        current.Activated += OnLifetimeActivated;
        current.Deactivated += OnLifetimeDeactivated;
    }

    private static void DetachLifetimeHookLocked()
    {
        if (_attachedLifetime is null)
            return;

        _attachedLifetime.Activated -= OnLifetimeActivated;
        _attachedLifetime.Deactivated -= OnLifetimeDeactivated;
        _attachedLifetime = null;
        _lifetimeBackgrounded = false;
    }

    private static void OnLifetimeActivated(object? sender, ActivatedEventArgs e)
    {
        if (e.Kind != ActivationKind.Background)
            return;
        UpdateLifetimeBackgrounded(false);
    }

    private static void OnLifetimeDeactivated(object? sender, ActivatedEventArgs e)
    {
        if (e.Kind != ActivationKind.Background)
            return;
        UpdateLifetimeBackgrounded(true);
    }

    private static void UpdateLifetimeBackgrounded(bool backgrounded)
    {
        EventHandler? handlers;
        lock (Gate)
        {
            var wasSuspended = IsBackgroundSuspended;
            _lifetimeBackgrounded = backgrounded;
            if (wasSuspended == IsBackgroundSuspended)
                return;
            handlers = _changed;
        }

        handlers?.Invoke(null, EventArgs.Empty);
    }
}
