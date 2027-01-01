using Avalonia;

namespace Vela.Avalonia.Motion;

/// <summary>
/// Reusable spring presence state machine (AnimatePresence equivalent) driving 0..1 open/close
/// transitions with safe mid-flight reversal, click-through during exit, and reduced-motion support.
/// </summary>
public sealed class SpringPresenceController
{
    private readonly Visual _owner;
    private readonly SpringChannel _progress;
    private readonly SpringRunner _runner;
    private readonly Action<double, bool> _onApply;
    private readonly Action? _onHidden;
    private readonly SpringSpec _enterSpec;
    private readonly SpringSpec _exitSpec;

    private bool _isOpen;
    private bool _hiddenNotified = true;

    public SpringPresenceController(
        Visual owner,
        Action<double, bool> onApply,
        Action? onHidden = null,
        SpringSpec? enterSpec = null,
        SpringSpec? exitSpec = null)
    {
        _owner = owner;
        _enterSpec = enterSpec ?? VelaMotionTokens.Springs.Snappy;
        _exitSpec = exitSpec ?? VelaMotionTokens.Springs.Snappy;
        _progress = new SpringChannel(0.0, _enterSpec);
        _onApply = onApply;
        _onHidden = onHidden;
        _runner = new SpringRunner(owner, OnTick);
    }

    public bool IsOpen => _isOpen;
    public double Progress => _progress.Value;

    public void SetOpen(bool open, bool animate = true)
    {
        _isOpen = open;
        var target = open ? 1.0 : 0.0;

        if (open)
            _hiddenNotified = false;

        if (!animate || VelaMotion.IsReducedMotionEffective(_owner))
        {
            _runner.Stop();
            _progress.Jump(target);
            _onApply(target, open);
            if (!open && !_hiddenNotified)
            {
                _hiddenNotified = true;
                _onHidden?.Invoke();
            }
            return;
        }

        _progress.SetTarget(target, open ? _enterSpec : _exitSpec);
        _runner.Wake();
    }

    public void Stop()
    {
        _runner.Stop();
    }

    private bool OnTick(double dt)
    {
        var active = _progress.Step(dt);
        var v = Math.Clamp(_progress.Value, 0.0, 1.15);
        _onApply(v, _isOpen);

        if (!_isOpen && v <= 0.01)
        {
            _progress.Jump(0.0);
            _onApply(0.0, false);
            if (!_hiddenNotified)
            {
                _hiddenNotified = true;
                _onHidden?.Invoke();
            }
            return false;
        }

        return active;
    }
}
