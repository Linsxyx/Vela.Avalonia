using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Vela.Avalonia.Motion;

/// <summary>
/// Process-wide application background suspension state shared across Vela.Avalonia controls.
/// Automatically tracks Avalonia's <see cref="IActivatableLifetime"/> (<see cref="ActivationKind.Background"/>)
/// on mobile and browser platforms (Android, iOS, Browser) while subscribers exist, and allows hosts or tests
/// to control background state explicitly via <see cref="SetBackgroundSuspended"/>.
/// On desktop (including macOS, where <see cref="IActivatableLifetime.Deactivated"/> with
/// <see cref="ActivationKind.Background"/> fires on ordinary focus loss / <c>applicationDidResignActive:</c>),
/// automatic lifetime tracking is disabled and per-window hide/minimize suspension is handled by
/// <see cref="Vela.Avalonia.Primitives.VelaTopLevelSuspension"/>.
/// </summary>
public static class VelaAppLifecycle
{
    private static readonly object Gate = new();
    private static EventHandler? _changed;
    private static int _subscriberCount;
    private static object? _attachedLifetime;
    private static Action? _detachAttachedLifetime;
    private static bool _lifetimeBackgrounded;
    private static bool _explicitSuspended;

    internal interface IActivatableLifetimeSource
    {
        event EventHandler<ActivatedEventArgs>? Activated;
        event EventHandler<ActivatedEventArgs>? Deactivated;
    }

    internal static Func<bool>? AutoTrackActivatableLifetimeOverrideForTests;
    internal static Func<IActivatableLifetimeSource?>? ActivatableLifetimeSourceProviderForTests;

    public static bool IsBackgroundSuspended => _explicitSuspended || _lifetimeBackgrounded;

    internal static bool ShouldAutoTrackActivatableLifetime(bool isAndroid, bool isIOS, bool isBrowser) =>
        isAndroid || isIOS || isBrowser;

    private static bool ShouldAutoTrackActivatableLifetime() =>
        AutoTrackActivatableLifetimeOverrideForTests?.Invoke()
        ?? ShouldAutoTrackActivatableLifetime(
            OperatingSystem.IsAndroid(),
            OperatingSystem.IsIOS(),
            OperatingSystem.IsBrowser());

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

    internal static void RefreshLifetimeHookForTests()
    {
        EventHandler? handlers = null;
        lock (Gate)
        {
            var wasSuspended = IsBackgroundSuspended;
            if (_subscriberCount > 0)
                EnsureLifetimeHookLocked();
            else
                DetachLifetimeHookLocked();
            if (wasSuspended != IsBackgroundSuspended)
                handlers = _changed;
        }

        handlers?.Invoke(null, EventArgs.Empty);
    }

    private static void EnsureLifetimeHookLocked()
    {
        if (!ShouldAutoTrackActivatableLifetime())
        {
            DetachLifetimeHookLocked();
            return;
        }

        if (ActivatableLifetimeSourceProviderForTests is not null)
        {
            var testSource = ActivatableLifetimeSourceProviderForTests();
            if (ReferenceEquals(_attachedLifetime, testSource))
                return;

            DetachLifetimeHookLocked();
            if (testSource is null)
                return;

            _attachedLifetime = testSource;
            testSource.Activated += OnLifetimeActivated;
            testSource.Deactivated += OnLifetimeDeactivated;
            _detachAttachedLifetime = () =>
            {
                testSource.Activated -= OnLifetimeActivated;
                testSource.Deactivated -= OnLifetimeDeactivated;
            };
            return;
        }

        var current = Application.Current?.TryGetFeature<IActivatableLifetime>();
        if (ReferenceEquals(_attachedLifetime, current))
            return;

        DetachLifetimeHookLocked();
        if (current is null)
            return;

        _attachedLifetime = current;
        current.Activated += OnLifetimeActivated;
        current.Deactivated += OnLifetimeDeactivated;
        _detachAttachedLifetime = () =>
        {
            current.Activated -= OnLifetimeActivated;
            current.Deactivated -= OnLifetimeDeactivated;
        };
    }

    private static void DetachLifetimeHookLocked()
    {
        if (_attachedLifetime is null)
            return;

        _detachAttachedLifetime?.Invoke();
        _detachAttachedLifetime = null;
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
