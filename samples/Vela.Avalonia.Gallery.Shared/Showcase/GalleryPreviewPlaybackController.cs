using Avalonia;
using Avalonia.Threading;
using Vela.Avalonia.Motion;

namespace Vela.Avalonia.Gallery.Showcase;

/// <summary>
/// Coordinates visual-tree attachment playback, live ReducedMotion transitions (both global
/// <see cref="VelaMotionOptions.ReducedMotion"/> and subtree <see cref="VelaMotion.IsReducedMotionProperty"/>),
/// and clean teardown for animated Gallery preview controls.
/// </summary>
internal sealed class GalleryPreviewPlaybackController
{
    private readonly StyledElement _owner;
    private readonly Func<bool> _shouldAutoPlay;
    private readonly Action _playCore;
    private readonly Action _stopCore;
    private readonly Action _applyStaticFrameCore;

    private bool _isAttached;
    private bool _isPlayPending;
    private bool _wantsPlayback;
    private bool _pausedByReducedMotion;

    public GalleryPreviewPlaybackController(
        StyledElement owner,
        Func<bool> shouldAutoPlay,
        Action playCore,
        Action stopCore,
        Action applyStaticFrameCore)
    {
        _owner = owner;
        _shouldAutoPlay = shouldAutoPlay;
        _playCore = playCore;
        _stopCore = stopCore;
        _applyStaticFrameCore = applyStaticFrameCore;
    }

    public bool IsAttached => _isAttached;

    public bool IsReducedMotion => VelaMotion.IsReducedMotionEffective(_owner);

    public void Attach()
    {
        if (_isAttached)
            return;

        _isAttached = true;
        VelaMotionOptions.ReducedMotionChanged += OnGlobalReducedMotionChanged;
        _owner.PropertyChanged += OnOwnerPropertyChanged;

        if (!_shouldAutoPlay())
        {
            _wantsPlayback = false;
            _pausedByReducedMotion = false;
            return;
        }

        _wantsPlayback = true;
        if (IsReducedMotion)
        {
            _pausedByReducedMotion = true;
            _stopCore();
            _applyStaticFrameCore();
            return;
        }

        _pausedByReducedMotion = false;
        _isPlayPending = true;
        Dispatcher.UIThread.Post(
            () =>
            {
                if (!_isAttached || !_isPlayPending)
                    return;

                _isPlayPending = false;
                if (IsReducedMotion)
                {
                    _pausedByReducedMotion = true;
                    _stopCore();
                    _applyStaticFrameCore();
                }
                else if (_wantsPlayback)
                {
                    _playCore();
                }
            },
            DispatcherPriority.Loaded);
    }

    public void Detach()
    {
        if (!_isAttached)
            return;

        _isAttached = false;
        _isPlayPending = false;
        VelaMotionOptions.ReducedMotionChanged -= OnGlobalReducedMotionChanged;
        _owner.PropertyChanged -= OnOwnerPropertyChanged;
        _stopCore();
    }

    public void NotifyExplicitPlay()
    {
        _isPlayPending = false;
        _wantsPlayback = true;

        if (IsReducedMotion)
        {
            _pausedByReducedMotion = true;
            _stopCore();
            _applyStaticFrameCore();
            return;
        }

        _pausedByReducedMotion = false;
        _playCore();
    }

    public void NotifyExplicitPause()
    {
        _isPlayPending = false;
        _wantsPlayback = false;
        _pausedByReducedMotion = false;
        _stopCore();
    }

    public void NotifyReset()
    {
        _isPlayPending = false;
        _wantsPlayback = false;
        _pausedByReducedMotion = false;
        _stopCore();
    }

    private void OnGlobalReducedMotionChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
            HandleReducedMotionStateChanged();
        else
            Dispatcher.UIThread.Post(HandleReducedMotionStateChanged, DispatcherPriority.Normal);
    }

    private void OnOwnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == VelaMotion.IsReducedMotionProperty)
            HandleReducedMotionStateChanged();
    }

    private void HandleReducedMotionStateChanged()
    {
        if (!_isAttached)
            return;

        if (IsReducedMotion)
        {
            _isPlayPending = false;
            if (_wantsPlayback)
            {
                _pausedByReducedMotion = true;
                _stopCore();
                _applyStaticFrameCore();
            }
        }
        else if (_pausedByReducedMotion)
        {
            _pausedByReducedMotion = false;
            if (_wantsPlayback)
                _playCore();
        }
    }
}
