using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Presents a single modal sheet over the host content. <see cref="Close"/> unparents
/// the body before invoking the callback, so it can be shown again immediately.
/// </summary>
[TemplatePart("PART_Body", typeof(Border))]
[TemplatePart("PART_Chrome", typeof(Control))]
[TemplatePart("PART_ContentPresenter", typeof(Control))]
[TemplatePart("PART_Handle", typeof(Control))]
[TemplatePart("PART_Overlay", typeof(Control))]
[TemplatePart("PART_Scrim", typeof(Border))]
[TemplatePart("PART_Sheet", typeof(Border))]
[TemplatePart("PART_Surface", typeof(Border))]
public class VelaBottomSheetHost : ContentControl
{
    public static readonly DirectProperty<VelaBottomSheetHost, bool> IsSheetOpenProperty =
        AvaloniaProperty.RegisterDirect<VelaBottomSheetHost, bool>(nameof(IsSheetOpen), o => o.IsSheetOpen);

    public bool IsSheetOpen => _isOpen;

    private readonly MobileSpring _height;
    private readonly MobileDrag _drag;
    private bool _isOpen;
    private bool _dismissing;
    private Control? _content;
    private Action? _onClosed;
    private VelaBottomSheetOptions _options = new();
    private VelaSheetDetent _detent;
    private double _dragStart;
    private double _measured;
    private double _minimum;
    private double _maximum;

    private Control? _overlay;
    private Control? _base;
    private Border? _scrim;
    private Border? _panel;
    private Border? _surface;
    private Control? _chrome;
    private Control? _handle;
    private Border? _body;

    public VelaBottomSheetHost()
    {
        _height = new MobileSpring(this, ApplyHeight, OnSettled);
        _drag = new MobileDrag(this, false, BeginDrag, Drag, EndDrag);
        MobileBackHandler.Register(this);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_scrim is not null)
            _scrim.PointerPressed -= OnScrimPressed;
        if (_body is not null)
            _body.Child = null;
        _base = e.NameScope.Find<Control>("PART_ContentPresenter");
        _overlay = e.NameScope.Find<Control>("PART_Overlay");
        _scrim = e.NameScope.Find<Border>("PART_Scrim");
        _panel = e.NameScope.Find<Border>("PART_Sheet");
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _chrome = e.NameScope.Find<Control>("PART_Chrome");
        _handle = e.NameScope.Find<Control>("PART_Handle");
        _body = e.NameScope.Find<Border>("PART_Body");
        if (_scrim is not null)
            _scrim.PointerPressed += OnScrimPressed;
        if (IsSheetOpen)
            Present();
    }

    public void Show(Control content, VelaBottomSheetOptions? options = null, Action? onClosed = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        options ??= new VelaBottomSheetOptions();
        if (options.Detents.Count == 0 || (uint)options.InitialDetentIndex >= options.Detents.Count)
            throw new ArgumentException("An initial sheet detent is required.", nameof(options));

        Close();
        _options = options;
        _detent = options.Detents[options.InitialDetentIndex];
        _content = content;
        _onClosed = onClosed;
        SetAndRaise(IsSheetOpenProperty, ref _isOpen, true);
        Present();
    }

    /// <summary>Opens an action list. Pass a null cancel label to omit the cancel row.</summary>
    public void ShowActionSheet(IEnumerable<VelaActionSheetItem> items, Control? headerContent = null,
        string? cancelText = "Cancel", VelaBottomSheetOptions? options = null, Action? onClosed = null)
        => ShowActionSheet(items, headerContent, cancelText, columns: 1, options, onClosed);

    /// <summary>Opens an action list with the specified column count. Pass a null cancel label to omit the cancel row.</summary>
    public void ShowActionSheet(IEnumerable<VelaActionSheetItem> items, Control? headerContent,
        string? cancelText, int columns, VelaBottomSheetOptions? options = null, Action? onClosed = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        var sheet = new VelaActionSheet { HeaderContent = headerContent, CancelText = cancelText, Columns = columns };
        foreach (var item in items)
            sheet.Items.Add(item);
        Show(sheet, options, () =>
        {
            sheet.HeaderContent = null;
            onClosed?.Invoke();
        });
    }

    public void Close()
    {
        if (!IsSheetOpen)
            return;

        _dismissing = false;
        _drag.Cancel();
        _height.Jump(0);
        if (_overlay is not null)
            _overlay.IsVisible = false;
        if (_base is not null)
            _base.IsEnabled = true;
        if (_body is not null)
            _body.Child = null;
        if (_surface is not null)
            _surface.Child = null;

        _content = null;
        var callback = _onClosed;
        _onClosed = null;
        SetAndRaise(IsSheetOpenProperty, ref _isOpen, false);
        callback?.Invoke();
    }

    private void Present()
    {
        if (_overlay is null || _panel is null || _body is null || _handle is null)
            return;

        if (_base is not null)
            _base.IsEnabled = false;
        _overlay.IsVisible = true;
        _handle.IsVisible = _options.ShowDragHandle;
        _body.Child = _content;
        MobileChrome.ApplySurface(_surface, _options.Material, _panel.CornerRadius);
        _height.Jump(0);
        UpdateDetent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty && IsSheetOpen && !_dismissing)
            UpdateDetent();
    }

    private void UpdateDetent()
    {
        if (_chrome is null || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        _chrome.Measure(Bounds.Size);
        _measured = _chrome.DesiredSize.Height;
        _minimum = _options.Detents.Min(Resolve);
        _maximum = _options.Detents.Max(Resolve);
        _height.Animate(Resolve(_detent));
    }

    private double Resolve(VelaSheetDetent detent) => detent.Resolve(Bounds.Height, _measured);

    private void OnScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
        if (_options.CloseOnBackdropClick)
            Close();
    }

    private bool BeginDrag(Point origin, Visual? source, double distance)
    {
        if (!IsSheetOpen || _panel is null || source is null ||
            (source != _panel && !_panel.IsVisualAncestorOf(source)))
            return false;

        _dismissing = false;
        _dragStart = _height.Value;
        return true;
    }

    private void Drag(double distance)
    {
        var minimum = _options.IsDragDismissEnabled ? 0 : _minimum;
        _height.Jump(Math.Clamp(_dragStart - distance, minimum, _maximum));
    }

    private void EndDrag(double velocity, bool cancelled)
    {
        if (cancelled)
        {
            _height.Animate(Resolve(_detent));
            return;
        }

        if (_options.IsDragDismissEnabled && (velocity > 1000 || (_height.Value < _minimum * 0.55 && velocity >= 0)))
        {
            _dismissing = true;
            _height.Animate(0, -velocity);
            return;
        }

        var projected = _height.Value - velocity * 0.15;
        _detent = _options.Detents.MinBy(detent => Math.Abs(Resolve(detent) - projected));
        _height.Animate(Resolve(_detent), -velocity);
    }

    private void ApplyHeight(double height)
    {
        if (_panel is not null)
            _panel.Height = Math.Clamp(height, 0, Bounds.Height);
        if (_scrim is not null)
            _scrim.Opacity = Math.Clamp(height / Math.Max(1, Resolve(_detent)), 0, 1);
    }

    private void OnSettled()
    {
        if (_dismissing)
            Close();
    }
}
