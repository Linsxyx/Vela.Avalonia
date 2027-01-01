using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Data;
using Avalonia.Threading;

namespace Vela.Avalonia.Motion;

/// <summary>
/// A <see cref="BrushTransition"/> that honors <see cref="VelaMotionOptions.EnableBrushTransitions"/>.
/// When <see cref="VelaMotionOptions.EnableBrushTransitions"/> is <c>false</c>, all
/// <see cref="VelaBrushTransition"/> entries are cleanly detached from each host
/// <see cref="Animatable.Transitions"/> collection (preserving any non-brush transitions such as
/// <see cref="DoubleTransition"/>) and restored when re-enabled — eliminating synchronous frame lag
/// and host-side <c>[IsVisible=True] Transitions="{x:Null}"</c> template hacks without leaking detached controls.
/// </summary>
public class VelaBrushTransition : BrushTransition
{
    private static readonly object RegistryGate = new();
    private static readonly List<WeakReference<VelaBrushTransition>> LiveTransitions = [];
    private static readonly List<WeakReference<Animatable>> LiveHosts = [];
    private static readonly ConditionalWeakTable<Animatable, HostTransitionsState> HostStates = new();

    private TimeSpan _configuredDuration;
    private bool _applyingEffectiveDuration;

    static VelaBrushTransition()
    {
        VelaMotionOptions.EnableBrushTransitionsChanged += OnEnableBrushTransitionsChanged;
        Animatable.TransitionsProperty.Changed.AddClassHandler<Animatable>(OnAnimatableTransitionsChanged);
        VelaMotion.IsReducedMotionProperty.Changed.AddClassHandler<StyledElement>(OnHostReducedMotionChanged);
    }

    public VelaBrushTransition()
    {
        RegisterTransition(this);
    }

    /// <summary>
    /// The configured duration preserved across <see cref="VelaMotionOptions.EnableBrushTransitions"/> toggles.
    /// </summary>
    public TimeSpan ConfiguredDuration => _configuredDuration;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DurationProperty && !_applyingEffectiveDuration)
        {
            _configuredDuration = change.GetNewValue<TimeSpan>();
            SyncEffectiveDuration();
        }
    }

    private void SyncEffectiveDuration()
    {
        var desired = VelaMotionOptions.EnableBrushTransitions ? _configuredDuration : TimeSpan.Zero;
        if (Duration == desired)
            return;

        _applyingEffectiveDuration = true;
        try
        {
            Duration = desired;
        }
        finally
        {
            _applyingEffectiveDuration = false;
        }
    }

    private static void OnAnimatableTransitionsChanged(Animatable host, AvaloniaPropertyChangedEventArgs e)
    {
        if (HostStates.TryGetValue(host, out var existing))
        {
            if (existing.IsSyncing)
                return;

            // External caller or style selector replaced/cleared Transitions on this control; release our override.
            existing.ClearOverride();
            HostStates.Remove(host);
        }

        if (e.NewValue is not Transitions transitions || !ContainsVelaBrushTransition(transitions))
            return;

        var state = new HostTransitionsState(transitions);
        HostStates.AddOrUpdate(host, state);
        RegisterHost(host);

        if (!VelaMotionOptions.EnableBrushTransitions)
            state.Sync(host, enabled: false);
    }

    private static void OnHostReducedMotionChanged(StyledElement host, AvaloniaPropertyChangedEventArgs e)
    {
        if (!HostStates.TryGetValue(host, out var state))
            return;

        if (VelaMotion.IsReducedMotionEffective(host))
        {
            // Release our animation-priority override first so Style-gated Transitions can drop to null;
            // if the host still has an inline VelaBrushTransition and brush transitions are disabled, re-apply it.
            state.ClearOverride();
            if (host.Transitions is null || !ContainsVelaBrushTransition(host.Transitions))
                HostStates.Remove(host);
            else if (!VelaMotionOptions.EnableBrushTransitions)
                state.Sync(host, enabled: false);
        }
        else if (!VelaMotionOptions.EnableBrushTransitions)
        {
            state.Sync(host, enabled: false);
        }
    }

    private static bool ContainsVelaBrushTransition(Transitions transitions)
    {
        for (var i = 0; i < transitions.Count; i++)
        {
            if (transitions[i] is VelaBrushTransition)
                return true;
        }

        return false;
    }

    private static void RegisterTransition(VelaBrushTransition transition)
    {
        lock (RegistryGate)
        {
            if (LiveTransitions.Count >= 128 && (LiveTransitions.Count & 63) == 0)
                PruneDeadLocked(LiveTransitions);

            LiveTransitions.Add(new WeakReference<VelaBrushTransition>(transition));
        }
    }

    private static void RegisterHost(Animatable host)
    {
        lock (RegistryGate)
        {
            if (LiveHosts.Count >= 128 && (LiveHosts.Count & 63) == 0)
                PruneDeadLocked(LiveHosts);

            LiveHosts.Add(new WeakReference<Animatable>(host));
        }
    }

    private static void OnEnableBrushTransitionsChanged(object? sender, EventArgs e)
    {
        var enabled = VelaMotionOptions.EnableBrushTransitions;
        List<VelaBrushTransition> transitionsSnapshot;
        List<Animatable> hostsSnapshot;

        lock (RegistryGate)
        {
            transitionsSnapshot = SnapshotAliveLocked(LiveTransitions);
            hostsSnapshot = SnapshotAliveLocked(LiveHosts);
        }

        if (transitionsSnapshot.Count == 0 && hostsSnapshot.Count == 0)
            return;

        var probe = (AvaloniaObject?)(transitionsSnapshot.Count > 0 ? transitionsSnapshot[0] : hostsSnapshot[0]);
        if (probe is null || probe.CheckAccess())
        {
            ApplyAll(transitionsSnapshot, hostsSnapshot, enabled);
        }
        else
        {
            Dispatcher.UIThread.Post(() => ApplyAll(transitionsSnapshot, hostsSnapshot, enabled), DispatcherPriority.Normal);
        }
    }

    private static void ApplyAll(List<VelaBrushTransition> transitions, List<Animatable> hosts, bool enabled)
    {
        for (var i = 0; i < transitions.Count; i++)
            transitions[i].SyncEffectiveDuration();

        for (var i = 0; i < hosts.Count; i++)
        {
            var host = hosts[i];
            if (HostStates.TryGetValue(host, out var state))
                state.Sync(host, enabled);
        }
    }

    private static List<T> SnapshotAliveLocked<T>(List<WeakReference<T>> list) where T : class
    {
        var snapshot = new List<T>(list.Count);
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (list[i].TryGetTarget(out var target))
                snapshot.Add(target);
            else
                list.RemoveAt(i);
        }

        return snapshot;
    }

    private static void PruneDeadLocked<T>(List<WeakReference<T>> list) where T : class
    {
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (!list[i].TryGetTarget(out _))
                list.RemoveAt(i);
        }
    }

    private sealed class HostTransitionsState
    {
        private readonly Transitions? _withoutBrushTransitions;
        private IDisposable? _override;

        public bool IsSyncing { get; private set; }

        public HostTransitionsState(Transitions original)
        {
            Transitions? nonBrush = null;
            for (var i = 0; i < original.Count; i++)
            {
                if (original[i] is not VelaBrushTransition)
                {
                    nonBrush ??= [];
                    nonBrush.Add(original[i]);
                }
            }

            _withoutBrushTransitions = nonBrush;
        }

        public void Sync(Animatable host, bool enabled)
        {
            if (!enabled)
            {
                if (_override is not null)
                    return;

                IsSyncing = true;
                try
                {
                    _override = host.SetValue(Animatable.TransitionsProperty, _withoutBrushTransitions, BindingPriority.Animation);
                }
                finally
                {
                    IsSyncing = false;
                }
            }
            else
            {
                ClearOverride();
            }
        }

        public void ClearOverride()
        {
            if (_override is null)
                return;

            IsSyncing = true;
            try
            {
                _override.Dispose();
                _override = null;
            }
            finally
            {
                IsSyncing = false;
            }
        }
    }
}
