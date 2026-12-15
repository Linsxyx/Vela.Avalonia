using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Vela.Avalonia.Controls;

public partial class VelaExpandableSheet
{
    private Control? _backdrop;
    private readonly ScaleTransform _depth = new(1, 1);
    private readonly TranslateTransform _shift = new();
    private readonly RectangleGeometry _corners = new();
    private IDisposable? _transformOverride;
    private IDisposable? _clipOverride;
    private bool _inFlight;
    private Control? _from;
    private Control? _to;
    private IDisposable? _hideFrom;
    private IDisposable? _hideTo;

    private void UpdateBackdrop(double progress)
    {
        if (progress == 0 || BackdropTarget is not { } target || target == this || target.IsVisualAncestorOf(this))
        {
            ResetBackdrop();
            return;
        }

        if (_backdrop != target)
        {
            ResetBackdrop();
            _backdrop = target;
            var group = new TransformGroup();
            if (target.RenderTransform is Transform existing)
                group.Children.Add(existing);
            group.Children.Add(_depth);
            group.Children.Add(_shift);
            // Disposable animation values preserve local values, styles and bindings.
            _transformOverride = target.SetValue(RenderTransformProperty, group, BindingPriority.Animation);
            _clipOverride = target.SetValue(ClipProperty, _corners, BindingPriority.Animation);
            target.SizeChanged += OnBackdropSizeChanged;
            _corners.Rect = new Rect(target.Bounds.Size);
        }

        _depth.ScaleX = _depth.ScaleY = 1 - progress * BackdropScaleDepth;
        _shift.Y = 10 * progress;
        _corners.RadiusX = _corners.RadiusY = progress * BackdropCornerRadius;
        if (_scrim is not null)
            _scrim.Opacity = progress * BackdropDimOpacity;
    }

    private void OnBackdropSizeChanged(object? sender, SizeChangedEventArgs e) => _corners.Rect = new Rect(e.NewSize);

    private void ResetBackdrop()
    {
        if (_backdrop is not null)
            _backdrop.SizeChanged -= OnBackdropSizeChanged;
        _transformOverride?.Dispose();
        _clipOverride?.Dispose();
        _transformOverride = _clipOverride = null;
        _backdrop = null;
        if (_scrim is not null)
            _scrim.Opacity = 0;
    }

    private void BeginFlight()
    {
        if (!_inFlight)
        {
            _inFlight = true;
            LayoutUpdated += OnFlightLayout;
        }
        PositionArtwork();
    }

    private void OnFlightLayout(object? sender, EventArgs e) => PositionArtwork();

    private void PositionArtwork()
    {
        if (_collapsed is null || _expanded is null || _shared is null)
            return;

        var from = FindAnchor(_collapsed, _from);
        var to = FindAnchor(_expanded, _to);
        if (from != _from || to != _to)
            RestoreAnchors();

        // Measure inside each stable content layout. Adding its *resting* origin
        // avoids counting the moving card's own translation a second time.
        if (from is null || to is null || from.Bounds.Width <= 0 || from.Bounds.Height <= 0 || to.Bounds.Width <= 0 || to.Bounds.Height <= 0 ||
            from.TranslatePoint(default, _collapsed) is not { } start || to.TranslatePoint(default, _expanded) is not { } end)
        {
            RestoreAnchors();
            return;
        }

        _from = from;
        _to = to;
        _hideFrom ??= from.SetValue(OpacityProperty, 0.0, BindingPriority.Animation);
        _hideTo ??= to.SetValue(OpacityProperty, 0.0, BindingPriority.Animation);
        var p = ExpansionProgress;
        Canvas.SetLeft(_shared, double.Lerp(start.X + Leading, end.X, p));
        Canvas.SetTop(_shared, double.Lerp(start.Y + Bounds.Height - EffectiveBottom - CollapsedHeight, end.Y, p));
        _shared.Width = double.Lerp(from.Bounds.Width, to.Bounds.Width, p);
        _shared.Height = double.Lerp(from.Bounds.Height, to.Bounds.Height, p);
        _shared.CornerRadius = Interpolate(CollapsedSharedCornerRadius, ExpandedSharedCornerRadius, p);
        _shared.IsVisible = true;
    }

    private static Control? FindAnchor(Control presenter, Control? cached)
    {
        if (cached is not null && GetIsSharedAnchor(cached) && presenter.IsVisualAncestorOf(cached))
            return cached;
        return presenter.GetVisualDescendants().OfType<Control>().FirstOrDefault(GetIsSharedAnchor);
    }

    private void RestoreAnchors()
    {
        _hideFrom?.Dispose();
        _hideTo?.Dispose();
        _hideFrom = _hideTo = null;
        _from = _to = null;
        if (_shared is not null)
            _shared.IsVisible = false;
    }

    private void EndFlight()
    {
        if (!_inFlight)
            return;
        LayoutUpdated -= OnFlightLayout;
        _inFlight = false;
        RestoreAnchors();
    }
}
