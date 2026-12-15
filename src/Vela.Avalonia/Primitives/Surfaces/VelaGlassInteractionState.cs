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
    private readonly DispatcherTimer _idle = new();
    private long _idleAt;
    private bool _suspendOnScroll = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

    private VelaGlassInteractionState() => _idle.Tick += OnIdle;

    public static VelaGlassInteractionState For(TopLevel topLevel) =>
        States.GetValue(topLevel, static _ => new VelaGlassInteractionState());

    /// <summary>Enabled by default on Android and iOS. Desktop hosts can opt in per window.</summary>
    public bool SuspendRefractionOnScroll
    {
        get => _suspendOnScroll;
        set
        {
            if (_suspendOnScroll == value)
                return;
            _suspendOnScroll = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsScrolling { get; private set; }
    public bool IsRefractionSuspended => IsScrolling && SuspendRefractionOnScroll;
    public event EventHandler? Changed;

    /// <summary>Report an offset change. All viewers share the same idle deadline.</summary>
    public void ReportScroll()
    {
        // Only move the deadline on the hot path, without re-queuing a timer every frame.
        _idleAt = Environment.TickCount64 + IdleMilliseconds;
        if (IsScrolling)
            return;

        IsScrolling = true;
        _idle.Interval = TimeSpan.FromMilliseconds(IdleMilliseconds);
        _idle.Start();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnIdle(object? sender, EventArgs e)
    {
        var remaining = _idleAt - Environment.TickCount64;
        if (remaining > 0)
        {
            _idle.Interval = TimeSpan.FromMilliseconds(remaining);
            return;
        }

        _idle.Stop();
        IsScrolling = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
