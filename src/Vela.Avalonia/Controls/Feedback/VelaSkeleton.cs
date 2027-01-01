using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Layout;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Port of Arc UI's Skeleton: calm, restrained opacity pulse for loading placeholders.
/// Can be used either as a standalone shape block or wrapping real content with <see cref="IsLoading"/>.
/// </summary>
[PseudoClasses(":loading", ":circle", ":reduced", ":paused")]
public class VelaSkeleton : ContentControl
{
    public static readonly StyledProperty<bool> IsLoadingProperty =
        AvaloniaProperty.Register<VelaSkeleton, bool>(nameof(IsLoading), true);

    public static readonly StyledProperty<bool> IsCircleProperty =
        AvaloniaProperty.Register<VelaSkeleton, bool>(nameof(IsCircle));

    public bool IsLoading { get => GetValue(IsLoadingProperty); set => SetValue(IsLoadingProperty, value); }
    public bool IsCircle { get => GetValue(IsCircleProperty); set => SetValue(IsCircleProperty, value); }

    protected override Type StyleKeyOverride => typeof(VelaSkeleton);

    private bool _attached;
    private bool _hasEffectiveViewport = true;
    private bool _isEffectivelyVisible;
    private IDisposable? _visibilitySub;
    private IDisposable? _suspension;
    private bool _renderSuspended;

    static VelaSkeleton()
    {
        IsLoadingProperty.Changed.AddClassHandler<VelaSkeleton>((s, _) => s.UpdatePseudoClasses());
        IsCircleProperty.Changed.AddClassHandler<VelaSkeleton>((s, _) => s.UpdatePseudoClasses());
        IsVisibleProperty.Changed.AddClassHandler<VelaSkeleton>((s, _) => s.UpdatePseudoClasses());
        VelaMotion.IsReducedMotionProperty.Changed.AddClassHandler<VelaSkeleton>((s, _) => s.UpdatePseudoClasses());
    }

    public VelaSkeleton()
    {
        UpdatePseudoClasses();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        _hasEffectiveViewport = true;
        _visibilitySub?.Dispose();
        _visibilitySub = VelaEffectiveVisibility.Subscribe(this, OnEffectiveVisibilityChanged, out _isEffectivelyVisible);
        _suspension?.Dispose();
        _suspension = VelaTopLevelSuspension.Subscribe(this, OnRenderSuspensionChanged, out _renderSuspended);
        EffectiveViewportChanged += OnEffectiveViewportChanged;
        VelaMotionOptions.ReducedMotionChanged += OnReducedMotionChanged;
        UpdatePseudoClasses();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        _visibilitySub?.Dispose();
        _visibilitySub = null;
        _isEffectivelyVisible = false;
        _suspension?.Dispose();
        _suspension = null;
        _renderSuspended = false;
        EffectiveViewportChanged -= OnEffectiveViewportChanged;
        VelaMotionOptions.ReducedMotionChanged -= OnReducedMotionChanged;
        UpdatePseudoClasses();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnEffectiveVisibilityChanged(bool isEffectivelyVisible)
    {
        _isEffectivelyVisible = isEffectivelyVisible;
        UpdatePseudoClasses();
    }

    private void OnRenderSuspensionChanged(bool suspended)
    {
        _renderSuspended = suspended;
        UpdatePseudoClasses();
    }

    private void OnReducedMotionChanged(object? sender, EventArgs e) => UpdatePseudoClasses();

    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        var visibleInViewport = e.EffectiveViewport.Width > 0 && e.EffectiveViewport.Height > 0;
        if (_hasEffectiveViewport != visibleInViewport)
        {
            _hasEffectiveViewport = visibleInViewport;
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":loading", IsLoading);
        PseudoClasses.Set(":circle", IsCircle);
        PseudoClasses.Set(":reduced", VelaMotion.IsReducedMotionEffective(this));
        PseudoClasses.Set(":paused", !_attached || !_isEffectivelyVisible || !_hasEffectiveViewport || _renderSuspended);
    }
}
