using Avalonia;
using Avalonia.VisualTree;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Tracks effective visibility (<see cref="Visual.IsVisible"/> along the attached visual ancestor chain)
/// using only public Avalonia APIs. Subscribe in <see cref="Visual.OnAttachedToVisualTree"/> and dispose
/// in <see cref="Visual.OnDetachedFromVisualTree"/>; Avalonia raises detach/attach across the subtree
/// whenever any ancestor is reparented, keeping the tracked chain exact and leak-free.
/// </summary>
public static class VelaEffectiveVisibility
{
    public static IDisposable Subscribe(Visual visual, Action<bool> onChanged, out bool isEffectivelyVisible)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(onChanged);

        var subscription = new EffectiveVisibilitySubscription(visual, onChanged);
        isEffectivelyVisible = subscription.IsEffectivelyVisible;
        return subscription;
    }

    private sealed class EffectiveVisibilitySubscription : IDisposable
    {
        private readonly List<Visual> _nodes = new(8);
        private readonly Action<bool> _onChanged;
        private bool _isEffectivelyVisible;
        private bool _disposed;

        public bool IsEffectivelyVisible => _isEffectivelyVisible;

        public EffectiveVisibilitySubscription(Visual visual, Action<bool> onChanged)
        {
            _onChanged = onChanged;

            Visual? current = visual;
            while (current is not null)
            {
                _nodes.Add(current);
                current.PropertyChanged += OnNodePropertyChanged;
                current = current.GetVisualParent();
            }

            _isEffectivelyVisible = ComputeChainVisible();
        }

        private void OnNodePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_disposed || e.Property != Visual.IsVisibleProperty)
                return;

            var visible = ComputeChainVisible();
            if (visible == _isEffectivelyVisible)
                return;

            _isEffectivelyVisible = visible;
            _onChanged(visible);
        }

        private bool ComputeChainVisible()
        {
            if (_nodes.Count == 0 || !_nodes[0].IsAttachedToVisualTree())
                return false;

            for (var i = 0; i < _nodes.Count; i++)
            {
                if (!_nodes[i].IsVisible)
                    return false;
            }

            return true;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            for (var i = 0; i < _nodes.Count; i++)
                _nodes[i].PropertyChanged -= OnNodePropertyChanged;
            _nodes.Clear();
        }
    }
}
