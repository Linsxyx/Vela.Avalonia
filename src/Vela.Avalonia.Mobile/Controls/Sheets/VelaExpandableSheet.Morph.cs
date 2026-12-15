using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;

namespace Vela.Avalonia.Controls;

public partial class VelaExpandableSheet
{
    private Control? _backdrop;
    private readonly ScaleTransform _depth = new(1, 1);
    private readonly TranslateTransform _shift = new();
    private IDisposable? _transformOverride;
    private readonly ScaleTransform _artworkScale = new(1, 1);
    private readonly TranslateTransform _artworkOffset = new();
    private Size _preparedSize;
    private bool _inFlight;
    private Rect _start;
    private Rect _end;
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
        }

        _depth.ScaleX = _depth.ScaleY = 1 - progress * BackdropScaleDepth;
        _shift.Y = 10 * progress;
        if (_scrim is not null)
            _scrim.Opacity = progress * BackdropDimOpacity;
    }

    private void ResetBackdrop()
    {
        _transformOverride?.Dispose();
        _transformOverride = null;
        _backdrop = null;
        if (_scrim is not null)
            _scrim.Opacity = 0;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var arranged = base.ArrangeOverride(finalSize);
        // Pre-size the copy in its own canvas, after the real cover has been arranged.
        // A host resize during a drag also moves the resting stops.
        if (IsSheetVisible && _shared is not null && _expanded is not null && SharedElementContent is not null &&
            finalSize != _preparedSize)
        {
            _preparedSize = finalSize;
            EndFlight();
            if (ExpansionProgress is > 0 and < 1)
                UpdateFlight();
            else if (FindAnchor(_expanded) is { } cover)
                SizeArtwork(cover.Bounds.Size);
        }
        return arranged;
    }

    private void SizeArtwork(Size size)
    {
        if (_shared is null || size.Width <= 0 || size.Height <= 0)
            return;
        MobileChrome.SetWidth(_shared, size.Width);
        MobileChrome.SetHeight(_shared, size.Height);
    }

    private void UpdateFlight()
    {
        var p = ExpansionProgress;
        if (!_attached || !IsSheetVisible || SharedElementContent is null || _shared is null || p is 0 or 1)
        {
            EndFlight();
            return;
        }
        if (!_inFlight)
        {
            _inFlight = true;
            CaptureFlight();
        }
        if (_hideFrom is null)
            return;

        _artworkScale.ScaleX = double.Lerp(_start.Width, _end.Width, p) / _end.Width;
        _artworkScale.ScaleY = double.Lerp(_start.Height, _end.Height, p) / _end.Height;
        _artworkOffset.X = double.Lerp(_start.X, _end.X, p);
        _artworkOffset.Y = double.Lerp(_start.Y, _end.Y, p);
    }

    private void CaptureFlight()
    {
        if (_collapsed is null || _expanded is null || _shared is null || _sheet is null ||
            FindAnchor(_collapsed) is not { } from || FindAnchor(_expanded) is not { } to ||
            from.Bounds.Width <= 0 || from.Bounds.Height <= 0 || to.Bounds.Width <= 0 || to.Bounds.Height <= 0 ||
            from.TranslatePoint(default, _sheet) is not { } start || to.TranslatePoint(default, _expanded) is not { } end)
            return;

        // Translate within each stop so its moving render transform isn't counted twice.
        _start = new Rect(start + (Vector)_sheet.Bounds.Position, from.Bounds.Size);
        _end = new Rect(end, to.Bounds.Size);
        SizeArtwork(_end.Size);
        UpdateArtworkRadius();
        _sheet.PropertyChanged += OnDockedBoundsChanged;
        _hideFrom = from.SetValue(OpacityProperty, 0.0, BindingPriority.Animation);
        _hideTo = to.SetValue(OpacityProperty, 0.0, BindingPriority.Animation);
        _shared.Opacity = 1;
    }

    private void OnDockedBoundsChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        // The tab bar can finish docking independently of the full-size host.
        if (change.Property == BoundsProperty && _expanded?.Bounds.Size == _preparedSize)
        {
            EndFlight();
            UpdateFlight();
        }
    }

    private void UpdateArtworkRadius()
    {
        if (_shared is null)
            return;
        // Use one scaled clip, matching the interpolated radius halfway through the flight.
        var scale = 1 / (1 + _start.Width / _end.Width);
        var mini = CollapsedSharedCornerRadius;
        var cover = ExpandedSharedCornerRadius;
        _shared.CornerRadius = new CornerRadius(
            (mini.TopLeft + cover.TopLeft) * scale, (mini.TopRight + cover.TopRight) * scale,
            (mini.BottomRight + cover.BottomRight) * scale, (mini.BottomLeft + cover.BottomLeft) * scale);
    }

    private static Control? FindAnchor(Control presenter) =>
        presenter.GetVisualDescendants().OfType<Control>().FirstOrDefault(GetIsSharedAnchor);

    private void EndFlight()
    {
        if (!_inFlight)
            return;
        _inFlight = false;
        if (_sheet is not null)
            _sheet.PropertyChanged -= OnDockedBoundsChanged;
        _hideFrom?.Dispose();
        _hideTo?.Dispose();
        _hideFrom = _hideTo = null;
        if (_shared is not null)
            _shared.Opacity = 0;
    }
}
