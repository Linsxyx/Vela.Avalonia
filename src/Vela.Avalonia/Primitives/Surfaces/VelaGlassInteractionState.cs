using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// UI-thread scroll activity shared by all viewers and optical surfaces in one window.
/// </summary>
public sealed class VelaGlassInteractionState
{
    private const int IdleMilliseconds = 140;
    private static readonly ConditionalWeakTable<TopLevel, VelaGlassInteractionState> States = new();
    private DispatcherTimer? _idle;
    private long _idleAt;
    private bool _suspendOnScroll;

    private VelaGlassInteractionState() { }

    public static VelaGlassInteractionState For(TopLevel topLevel) =>
        States.GetValue(topLevel, static _ => new VelaGlassInteractionState());

    /// <summary>
    /// Defaults to false on all platforms. Set to true to suspend refraction in this window
    /// during tracked scrolling and restore it after 140 ms of inactivity.
    /// </summary>
    public bool SuspendRefractionOnScroll
    {
        get => _suspendOnScroll;
        set
        {
            if (_suspendOnScroll == value)
                return;
            _suspendOnScroll = value;
            if (value)
            {
                var remaining = _idleAt - Environment.TickCount64;
                if (remaining > 0)
                    StartIdleTimer(remaining);
            }
            else
                _idle?.Stop();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // Preserve recent scroll activity for callers (including a mid-scroll opt-in)
    // without scheduling an idle callback when there is no refraction to restore.
    public bool IsScrolling => IsRefractionSuspended || Environment.TickCount64 < _idleAt;
    public bool IsRefractionSuspended => _idle?.IsEnabled == true;

    /// <summary>Raised when the suspension setting or active suspension changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Report an offset change. All viewers share the same idle deadline.</summary>
    public void ReportScroll()
    {
        // Only move the deadline on the hot path, without re-queuing a timer every frame.
        _idleAt = Environment.TickCount64 + IdleMilliseconds;
        if (!SuspendRefractionOnScroll || IsRefractionSuspended)
            return;

        StartIdleTimer(IdleMilliseconds);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void StartIdleTimer(long milliseconds)
    {
        if (_idle is null)
        {
            _idle = new DispatcherTimer();
            _idle.Tick += OnIdle;
        }
        _idle.Interval = TimeSpan.FromMilliseconds(milliseconds);
        _idle.Start();
    }

    private void OnIdle(object? sender, EventArgs e)
    {
        if (_idle is not { IsEnabled: true })
            return;

        var remaining = _idleAt - Environment.TickCount64;
        if (remaining > 0)
        {
            _idle.Interval = TimeSpan.FromMilliseconds(remaining);
            return;
        }

        _idle.Stop();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
