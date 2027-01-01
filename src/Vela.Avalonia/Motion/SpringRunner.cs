using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Vela.Avalonia.Primitives;

namespace Vela.Avalonia.Motion;

/// <summary>
/// Drives a control's spring animation loop via a coalesced per-<see cref="TopLevel"/>
/// <see cref="TopLevel.RequestAnimationFrame"/> pump.
/// All active springs in the same window share a single animation-frame callback with zero per-frame
/// delegate allocations, and the pump goes completely idle when all springs reach rest.
/// </summary>
public sealed class SpringRunner
{
    private static readonly ConditionalWeakTable<TopLevel, TopLevelSpringPump> Pumps = new();

    private readonly Visual _owner;
    private readonly Func<double, bool> _onTick;
    private TopLevelSpringPump? _pump;
    private bool _running;
    private bool _pendingAttach;

    public bool IsRunning => _running;

    public SpringRunner(Visual owner, Func<double, bool> onTick)
    {
        _owner = owner;
        _onTick = onTick;
    }

    public void Wake()
    {
        if (_running)
            return;

        if (VelaMotion.IsReducedMotionEffective(_owner))
        {
            ClearPendingAttach();
            bool keepRunning;
            using (VelaMotion.EnterReducedMotionScope())
            {
                keepRunning = _onTick(0.016);
            }

            if (!keepRunning)
                return;
        }

        var topLevel = TopLevel.GetTopLevel(_owner);
        if (topLevel is null)
        {
            if (_onTick(0.016) && !_pendingAttach)
            {
                _pendingAttach = true;
                _owner.AttachedToVisualTree += OnOwnerAttachedToVisualTree;
            }
            return;
        }

        ClearPendingAttach();
        _running = true;
        _pump = Pumps.GetValue(topLevel, static tl => new TopLevelSpringPump(tl));
        _pump.Add(this);
    }

    public void Stop()
    {
        ClearPendingAttach();
        if (!_running)
            return;

        _running = false;
        _pump?.Remove(this);
        _pump = null;
    }

    private void OnOwnerAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        ClearPendingAttach();
        Wake();
    }

    private void ClearPendingAttach()
    {
        if (!_pendingAttach)
            return;

        _pendingAttach = false;
        _owner.AttachedToVisualTree -= OnOwnerAttachedToVisualTree;
    }

    private bool Step(double dt)
    {
        if (!_running)
            return false;

        if (TopLevel.GetTopLevel(_owner) is null)
        {
            _running = false;
            _pump = null;
            return false;
        }

        bool keepRunning;
        if (VelaMotion.IsReducedMotionEffective(_owner))
        {
            using (VelaMotion.EnterReducedMotionScope())
            {
                keepRunning = _onTick(dt);
            }
        }
        else
        {
            keepRunning = _onTick(dt);
        }

        if (!keepRunning)
        {
            _running = false;
            _pump = null;
        }

        return keepRunning && _running;
    }

    private sealed class TopLevelSpringPump
    {
        private readonly WeakReference<TopLevel> _topLevelRef;
        private readonly List<SpringRunner> _active = new(8);
        private readonly List<SpringRunner> _snapshot = new(8);
        private readonly Action<TimeSpan> _frameCallback;
        private readonly Action<bool> _suspensionCallback;
        private VelaTopLevelSuspension? _suspension;
        private IDisposable? _suspensionSubscription;
        private bool _framePending;
        private TimeSpan? _lastFrame;

        public TopLevelSpringPump(TopLevel topLevel)
        {
            _topLevelRef = new WeakReference<TopLevel>(topLevel);
            _frameCallback = OnFrame;
            _suspensionCallback = OnSuspensionChanged;
        }

        public void Add(SpringRunner runner)
        {
            if (!_active.Contains(runner))
                _active.Add(runner);

            EnsureSuspensionHook();
            ScheduleIfNeeded();
        }

        public void Remove(SpringRunner runner)
        {
            _active.Remove(runner);
            if (_active.Count == 0)
            {
                // Keep _framePending true if an RAF callback is already in flight so a
                // same-frame Wake() cannot enqueue a second concurrent animation pump.
                _lastFrame = null;
                DetachSuspensionHook();
            }
        }

        private void EnsureSuspensionHook()
        {
            if (_suspensionSubscription is not null || _active.Count == 0)
                return;

            if (!_topLevelRef.TryGetTarget(out var topLevel))
                return;

            _suspension = VelaTopLevelSuspension.For(topLevel);
            _suspensionSubscription = _suspension.Subscribe(_suspensionCallback);
        }

        private void DetachSuspensionHook()
        {
            _suspensionSubscription?.Dispose();
            _suspensionSubscription = null;
            _suspension = null;
        }

        private void OnSuspensionChanged(bool suspended)
        {
            if (suspended)
            {
                _lastFrame = null;
                return;
            }

            ScheduleIfNeeded();
        }

        private void ScheduleIfNeeded()
        {
            if (_framePending || _active.Count == 0 || _suspension?.IsSuspended == true)
                return;

            if (!_topLevelRef.TryGetTarget(out var topLevel))
            {
                _active.Clear();
                DetachSuspensionHook();
                return;
            }

            _framePending = true;
            _lastFrame = null;
            topLevel.RequestAnimationFrame(_frameCallback);
        }

        private void OnFrame(TimeSpan timestamp)
        {
            _framePending = false;

            if (!_topLevelRef.TryGetTarget(out var topLevel) || _active.Count == 0)
            {
                _lastFrame = null;
                _active.Clear();
                DetachSuspensionHook();
                return;
            }

            if (_suspension?.IsSuspended == true)
            {
                _lastFrame = null;
                return;
            }

            var dt = _lastFrame.HasValue
                ? Math.Clamp((timestamp - _lastFrame.Value).TotalSeconds, 0.001, 0.05)
                : 1.0 / 60.0;
            _lastFrame = timestamp;

            _snapshot.Clear();
            _snapshot.AddRange(_active);

            for (var i = 0; i < _snapshot.Count; i++)
            {
                var runner = _snapshot[i];
                if (!runner.Step(dt))
                    _active.Remove(runner);
            }

            _snapshot.Clear();

            if (_active.Count > 0)
            {
                if (_suspension?.IsSuspended == true)
                {
                    _lastFrame = null;
                    return;
                }
                _framePending = true;
                topLevel.RequestAnimationFrame(_frameCallback);
            }
            else
            {
                _lastFrame = null;
                DetachSuspensionHook();
            }
        }
    }
}
