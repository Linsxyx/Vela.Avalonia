using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

namespace Vela.Avalonia.Motion;

/// <summary>
/// Declarative, AOT-safe spring motion behaviors that attach directly to standard Avalonia controls.
/// Eliminates the need for per-control <see cref="SpringRunner"/> boilerplate and custom control subclasses.
/// </summary>
public static class VelaMotion
{
    /// <summary>
    /// Inheritable reduced-motion preference for XAML style selectors and subtree motion scoping.
    /// Synchronized automatically from <see cref="VelaMotionOptions.ReducedMotion"/> on every <see cref="TopLevel"/>
    /// via <see cref="VelaTheme"/>, and can also be set locally on any container subtree.
    /// </summary>
    public static readonly AttachedProperty<bool> IsReducedMotionProperty =
        AvaloniaProperty.RegisterAttached<StyledElement, bool>(
            "IsReducedMotion",
            typeof(VelaMotion),
            defaultValue: false,
            inherits: true);

    /// <summary>
    /// Enables tactile spring press-scale feedback on any <see cref="Button"/> (or <see cref="ToggleButton"/>).
    /// </summary>
    public static readonly AttachedProperty<bool> PressScaleEnabledProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("PressScaleEnabled", typeof(VelaMotion));

    /// <summary>
    /// Animates a visual's <see cref="RotateTransform.Angle"/> toward the target degrees using a snappy spring.
    /// </summary>
    public static readonly AttachedProperty<double> RotateAngleProperty =
        AvaloniaProperty.RegisterAttached<Visual, double>("RotateAngle", typeof(VelaMotion));

    /// <summary>
    /// Enables spring thumb glide and press-stretch physics on a standard Avalonia <see cref="ToggleSwitch"/>
    /// whose template provides <c>PART_Thumb</c> and <c>PART_TrackOn</c>.
    /// </summary>
    public static readonly AttachedProperty<bool> SwitchThumbEnabledProperty =
        AvaloniaProperty.RegisterAttached<ToggleSwitch, bool>("SwitchThumbEnabled", typeof(VelaMotion));

    /// <summary>
    /// Enables spring chevron rotation (0 &lt;-&gt; 180 deg) on a standard Avalonia <see cref="ComboBox"/>
    /// whose template provides <c>PART_Chevron</c>.
    /// </summary>
    public static readonly AttachedProperty<bool> ComboBoxChevronEnabledProperty =
        AvaloniaProperty.RegisterAttached<ComboBox, bool>("ComboBoxChevronEnabled", typeof(VelaMotion));

    /// <summary>
    /// Enables a spring-gliding active tab capsule/underline indicator on a standard Avalonia <see cref="TabControl"/>
    /// whose template provides <c>PART_Track</c> and <c>PART_Indicator</c>.
    /// </summary>
    public static readonly AttachedProperty<bool> TabGlideEnabledProperty =
        AvaloniaProperty.RegisterAttached<TabControl, bool>("TabGlideEnabled", typeof(VelaMotion));

    /// <summary>
    /// Enables a spring-gliding selection ring on a standard Avalonia <see cref="ListBox"/> (e.g. RadioCards theme)
    /// whose template provides <c>PART_Track</c> and <c>PART_Ring</c>.
    /// </summary>
    public static readonly AttachedProperty<bool> SelectionRingEnabledProperty =
        AvaloniaProperty.RegisterAttached<ListBox, bool>("SelectionRingEnabled", typeof(VelaMotion));

    private static readonly ConditionalWeakTable<Button, PressScaleState> PressStates = new();
    private static readonly ConditionalWeakTable<Visual, RotateState> RotateStates = new();
    private static readonly ConditionalWeakTable<ToggleSwitch, SwitchThumbState> SwitchStates = new();
    private static readonly ConditionalWeakTable<ComboBox, ComboBoxChevronState> ComboStates = new();
    private static readonly ConditionalWeakTable<TabControl, TabGlideState> TabStates = new();
    private static readonly ConditionalWeakTable<ListBox, SelectionRingState> RingStates = new();

    static VelaMotion()
    {
        PressScaleEnabledProperty.Changed.AddClassHandler<Control>(OnPressScaleEnabledChanged);
        RotateAngleProperty.Changed.AddClassHandler<Visual>(OnRotateAngleChanged);
        SwitchThumbEnabledProperty.Changed.AddClassHandler<ToggleSwitch>(OnSwitchThumbEnabledChanged);
        ComboBoxChevronEnabledProperty.Changed.AddClassHandler<ComboBox>(OnComboBoxChevronEnabledChanged);
        TabGlideEnabledProperty.Changed.AddClassHandler<TabControl>(OnTabGlideEnabledChanged);
        SelectionRingEnabledProperty.Changed.AddClassHandler<ListBox>(OnSelectionRingEnabledChanged);
    }

    public static bool GetIsReducedMotion(StyledElement element) => element.GetValue(IsReducedMotionProperty);
    public static void SetIsReducedMotion(StyledElement element, bool value) => element.SetValue(IsReducedMotionProperty, value);

    /// <summary>
    /// Returns <c>true</c> when either the global <see cref="VelaMotionOptions.ReducedMotion"/> accessibility floor
    /// is enabled or <see cref="IsReducedMotionProperty"/> is <c>true</c> on <paramref name="element"/> (or an ancestor).
    /// </summary>
    public static bool IsReducedMotionEffective(StyledElement? element) =>
        VelaMotionOptions.ReducedMotion || (element is not null && element.GetValue(IsReducedMotionProperty));

    [ThreadStatic]
    private static int _scopedReducedMotionDepth;

    internal static bool IsScopedReducedMotion => _scopedReducedMotionDepth > 0;

    internal static ReducedMotionScope EnterReducedMotionScope()
    {
        _scopedReducedMotionDepth++;
        return new ReducedMotionScope(active: true);
    }

    internal readonly struct ReducedMotionScope : IDisposable
    {
        private readonly bool _active;

        public ReducedMotionScope(bool active) => _active = active;

        public void Dispose()
        {
            if (_active && _scopedReducedMotionDepth > 0)
                _scopedReducedMotionDepth--;
        }
    }

    public static bool GetPressScaleEnabled(Control element) => element.GetValue(PressScaleEnabledProperty);
    public static void SetPressScaleEnabled(Control element, bool value) => element.SetValue(PressScaleEnabledProperty, value);

    public static double GetRotateAngle(Visual element) => element.GetValue(RotateAngleProperty);
    public static void SetRotateAngle(Visual element, double value) => element.SetValue(RotateAngleProperty, value);

    public static bool GetSwitchThumbEnabled(ToggleSwitch element) => element.GetValue(SwitchThumbEnabledProperty);
    public static void SetSwitchThumbEnabled(ToggleSwitch element, bool value) => element.SetValue(SwitchThumbEnabledProperty, value);

    public static bool GetComboBoxChevronEnabled(ComboBox element) => element.GetValue(ComboBoxChevronEnabledProperty);
    public static void SetComboBoxChevronEnabled(ComboBox element, bool value) => element.SetValue(ComboBoxChevronEnabledProperty, value);

    public static bool GetTabGlideEnabled(TabControl element) => element.GetValue(TabGlideEnabledProperty);
    public static void SetTabGlideEnabled(TabControl element, bool value) => element.SetValue(TabGlideEnabledProperty, value);

    public static bool GetSelectionRingEnabled(ListBox element) => element.GetValue(SelectionRingEnabledProperty);
    public static void SetSelectionRingEnabled(ListBox element, bool value) => element.SetValue(SelectionRingEnabledProperty, value);

    private static void OnPressScaleEnabledChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        if (control is not Button button)
            return;

        var enabled = e.NewValue is true;
        if (enabled)
        {
            var state = PressStates.GetValue(button, static b => new PressScaleState(b));
            state.Attach();
        }
        else if (PressStates.TryGetValue(button, out var state))
        {
            state.Detach();
            PressStates.Remove(button);
        }
    }

    private static void OnRotateAngleChanged(Visual visual, AvaloniaPropertyChangedEventArgs e)
    {
        var target = e.NewValue is double d && double.IsFinite(d) ? d : 0.0;
        var state = RotateStates.GetValue(visual, static v => new RotateState(v));
        state.SetTarget(target);
    }

    private static void OnSwitchThumbEnabledChanged(ToggleSwitch toggleSwitch, AvaloniaPropertyChangedEventArgs e)
    {
        var enabled = e.NewValue is true;
        if (enabled)
        {
            var state = SwitchStates.GetValue(toggleSwitch, static s => new SwitchThumbState(s));
            state.Attach();
        }
        else if (SwitchStates.TryGetValue(toggleSwitch, out var state))
        {
            state.Detach();
            SwitchStates.Remove(toggleSwitch);
        }
    }

    private static void OnComboBoxChevronEnabledChanged(ComboBox comboBox, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            var state = ComboStates.GetValue(comboBox, static cb => new ComboBoxChevronState(cb));
            state.Attach();
        }
        else if (ComboStates.TryGetValue(comboBox, out var state))
        {
            state.Detach();
            ComboStates.Remove(comboBox);
        }
    }

    private static void OnTabGlideEnabledChanged(TabControl tabControl, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            var state = TabStates.GetValue(tabControl, static tc => new TabGlideState(tc));
            state.Attach();
        }
        else if (TabStates.TryGetValue(tabControl, out var state))
        {
            state.Detach();
            TabStates.Remove(tabControl);
        }
    }

    private static void OnSelectionRingEnabledChanged(ListBox listBox, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            var state = RingStates.GetValue(listBox, static lb => new SelectionRingState(lb));
            state.Attach();
        }
        else if (RingStates.TryGetValue(listBox, out var state))
        {
            state.Detach();
            RingStates.Remove(listBox);
        }
    }

    private sealed class PressScaleState
    {
        private readonly Button _button;
        private readonly SpringChannel _spring = new(1.0, VelaMotionTokens.Springs.Snappy);
        private readonly SpringRunner _runner;
        private ScaleTransform? _transform;
        private bool _attached;

        public PressScaleState(Button button)
        {
            _button = button;
            _runner = new SpringRunner(button, OnTick);
        }

        public void Attach()
        {
            if (_attached)
                return;

            _attached = true;
            EnsureTransform();
            _button.PropertyChanged += OnButtonPropertyChanged;
            _button.DetachedFromVisualTree += OnDetached;
        }

        public void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _button.PropertyChanged -= OnButtonPropertyChanged;
            _button.DetachedFromVisualTree -= OnDetached;
            _runner.Stop();
            _spring.Jump(1.0);
            if (_transform is not null)
            {
                _transform.ScaleX = 1.0;
                _transform.ScaleY = 1.0;
            }
        }

        private void EnsureTransform()
        {
            if (_button.RenderTransform is ScaleTransform existing)
            {
                _transform = existing;
            }
            else
            {
                _transform = new ScaleTransform(1.0, 1.0);
                _button.RenderTransformOrigin = RelativePoint.Center;
                _button.RenderTransform = _transform;
            }
        }

        private void OnButtonPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != Button.IsPressedProperty)
                return;

            EnsureTransform();
            if (!_button.IsEffectivelyEnabled || IsReducedMotionEffective(_button))
            {
                _spring.Jump(1.0);
                if (_transform is not null)
                {
                    _transform.ScaleX = 1.0;
                    _transform.ScaleY = 1.0;
                }
                return;
            }

            var w = _button.Bounds.Width;
            var pressedScale = w > 220 ? 0.985 : (w > 0 && w <= 48 ? 0.96 : 0.97);
            _spring.SetTarget(_button.IsPressed ? pressedScale : 1.0, VelaMotionTokens.Springs.Snappy);
            _runner.Wake();
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            _runner.Stop();
        }

        private bool OnTick(double dt)
        {
            var active = _spring.Step(dt);
            if (_transform is not null)
            {
                _transform.ScaleX = _spring.Value;
                _transform.ScaleY = _spring.Value;
            }
            return active;
        }
    }

    private sealed class RotateState
    {
        private readonly Visual _visual;
        private readonly SpringChannel _spring = new(0.0, VelaMotionTokens.Springs.Snappy);
        private readonly SpringRunner _runner;
        private RotateTransform? _transform;
        private bool _initialized;

        public RotateState(Visual visual)
        {
            _visual = visual;
            _runner = new SpringRunner(visual, OnTick);
            _visual.DetachedFromVisualTree += OnDetached;
        }

        public void SetTarget(double target)
        {
            if (_transform is null)
            {
                _transform = _visual.RenderTransform as RotateTransform ?? new RotateTransform(target);
                _visual.RenderTransformOrigin = RelativePoint.Center;
                _visual.RenderTransform = _transform;
            }

            if (!_initialized || TopLevel.GetTopLevel(_visual) is null || IsReducedMotionEffective(_visual))
            {
                _initialized = true;
                _spring.Jump(target);
                _transform.Angle = target;
                return;
            }

            _spring.SetTarget(target, VelaMotionTokens.Springs.Snappy);
            _runner.Wake();
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            _runner.Stop();
        }

        private bool OnTick(double dt)
        {
            var active = _spring.Step(dt);
            if (_transform is not null)
                _transform.Angle = _spring.Value;
            return active;
        }
    }

    private sealed class SwitchThumbState
    {
        private const double ThumbSize = 18.0;
        private const double Travel = 18.0;
        private const double PressStretch = 5.0;

        private readonly ToggleSwitch _switch;
        private readonly SpringChannel _xSpring = new(0.0, VelaMotionTokens.Springs.SwitchGlide);
        private readonly SpringChannel _widthSpring = new(ThumbSize, VelaMotionTokens.Springs.Snappy);
        private readonly SpringChannel _trackOnOpacity = new(0.0, VelaMotionTokens.Springs.Snappy);
        private readonly SpringRunner _runner;

        private Border? _thumb;
        private Border? _trackOn;
        private TranslateTransform? _thumbTranslate;
        private bool _attached;
        private bool _initialized;
        private bool _isHolding;

        public SwitchThumbState(ToggleSwitch toggleSwitch)
        {
            _switch = toggleSwitch;
            _runner = new SpringRunner(toggleSwitch, OnTick);
        }

        public void Attach()
        {
            if (_attached)
                return;

            _attached = true;
            _switch.TemplateApplied += OnTemplateApplied;
            _switch.PropertyChanged += OnPropertyChanged;
            _switch.PointerPressed += OnPointerPressed;
            _switch.PointerReleased += OnPointerReleased;
            _switch.PointerCaptureLost += OnPointerCaptureLost;
            _switch.KeyDown += OnKeyDown;
            _switch.KeyUp += OnKeyUp;
            _switch.DetachedFromVisualTree += OnDetached;
        }

        public void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _switch.TemplateApplied -= OnTemplateApplied;
            _switch.PropertyChanged -= OnPropertyChanged;
            _switch.PointerPressed -= OnPointerPressed;
            _switch.PointerReleased -= OnPointerReleased;
            _switch.PointerCaptureLost -= OnPointerCaptureLost;
            _switch.KeyDown -= OnKeyDown;
            _switch.KeyUp -= OnKeyUp;
            _switch.DetachedFromVisualTree -= OnDetached;
            _runner.Stop();
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            _thumb = e.NameScope.Find<Border>("PART_Thumb");
            _trackOn = e.NameScope.Find<Border>("PART_TrackOn");

            if (_thumb is not null)
            {
                _thumbTranslate = new TranslateTransform();
                _thumb.RenderTransform = _thumbTranslate;
            }

            _initialized = true;
            SyncTargets(animate: false);
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ToggleSwitch.IsCheckedProperty)
                SyncTargets(animate: true);
        }

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(_switch).Properties.IsLeftButtonPressed && _switch.IsEffectivelyEnabled)
            {
                _isHolding = true;
                SyncTargets(animate: true);
            }
        }

        private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_isHolding)
            {
                _isHolding = false;
                SyncTargets(animate: true);
            }
        }

        private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            if (_isHolding)
            {
                _isHolding = false;
                SyncTargets(animate: true);
            }
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space && _switch.IsEffectivelyEnabled)
            {
                _isHolding = true;
                SyncTargets(animate: true);
            }
        }

        private void OnKeyUp(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space && _isHolding)
            {
                _isHolding = false;
                SyncTargets(animate: true);
            }
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            _runner.Stop();
        }

        private void SyncTargets(bool animate)
        {
            if (!_initialized)
                return;

            var on = _switch.IsChecked == true;
            var reduced = IsReducedMotionEffective(_switch);
            var extra = _isHolding && !reduced && _switch.IsEffectivelyEnabled ? PressStretch : 0.0;
            var targetX = on ? Travel - extra : 0.0;
            var targetW = ThumbSize + extra;
            var targetOpacity = on ? 1.0 : 0.0;

            if (!animate || reduced)
            {
                _xSpring.Jump(targetX);
                _widthSpring.Jump(targetW);
                _trackOnOpacity.Jump(targetOpacity);
                ApplyVisuals();
                return;
            }

            _xSpring.SetTarget(targetX, VelaMotionTokens.Springs.SwitchGlide);
            _widthSpring.SetTarget(targetW, VelaMotionTokens.Springs.Snappy);
            _trackOnOpacity.SetTarget(targetOpacity, VelaMotionTokens.Springs.Snappy);
            _runner.Wake();
        }

        private bool OnTick(double dt)
        {
            var a = _xSpring.Step(dt);
            var b = _widthSpring.Step(dt);
            var c = _trackOnOpacity.Step(dt);
            ApplyVisuals();
            return a || b || c;
        }

        private void ApplyVisuals()
        {
            if (_thumb is not null)
                _thumb.Width = Math.Max(ThumbSize, _widthSpring.Value);
            if (_thumbTranslate is not null)
                _thumbTranslate.X = _xSpring.Value;
            if (_trackOn is not null)
                _trackOn.Opacity = Math.Clamp(_trackOnOpacity.Value, 0.0, 1.0);
        }
    }

    private sealed class ComboBoxChevronState
    {
        private readonly ComboBox _comboBox;
        private PathIcon? _chevron;
        private bool _attached;

        public ComboBoxChevronState(ComboBox comboBox) => _comboBox = comboBox;

        public void Attach()
        {
            if (_attached)
                return;

            _attached = true;
            _comboBox.TemplateApplied += OnTemplateApplied;
            _comboBox.PropertyChanged += OnPropertyChanged;
        }

        public void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _comboBox.TemplateApplied -= OnTemplateApplied;
            _comboBox.PropertyChanged -= OnPropertyChanged;
            _chevron = null;
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            _chevron = e.NameScope.Find<PathIcon>("PART_Chevron");
            if (_chevron is not null)
                SetRotateAngle(_chevron, _comboBox.IsDropDownOpen ? 180.0 : 0.0);
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ComboBox.IsDropDownOpenProperty && _chevron is not null)
                SetRotateAngle(_chevron, _comboBox.IsDropDownOpen ? 180.0 : 0.0);
        }
    }

    private sealed class TabGlideState
    {
        private readonly TabControl _tabs;
        private readonly SpringGlideTrack _glide;
        private Panel? _track;
        private Border? _indicator;
        private bool _attached;
        private int _lastIndex = -1;

        public TabGlideState(TabControl tabs)
        {
            _tabs = tabs;
            _glide = new SpringGlideTrack(tabs, VelaMotionTokens.Springs.Morph, trackVertical: false, driveHeight: false);
        }

        public void Attach()
        {
            if (_attached)
                return;

            _attached = true;
            _tabs.TemplateApplied += OnTemplateApplied;
            _tabs.PropertyChanged += OnPropertyChanged;
            _tabs.DetachedFromVisualTree += OnDetached;
        }

        public void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _tabs.TemplateApplied -= OnTemplateApplied;
            _tabs.PropertyChanged -= OnPropertyChanged;
            _tabs.DetachedFromVisualTree -= OnDetached;
            if (_track is not null)
                _track.LayoutUpdated -= OnTrackLayoutUpdated;
            _glide.Stop();
            _track = null;
            _indicator = null;
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            if (_track is not null)
                _track.LayoutUpdated -= OnTrackLayoutUpdated;

            _track = e.NameScope.Find<Panel>("PART_Track");
            _indicator = e.NameScope.Find<Border>("PART_Indicator");
            _glide.AttachIndicator(_indicator);
            _lastIndex = -1;

            if (_track is not null)
                _track.LayoutUpdated += OnTrackLayoutUpdated;
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == SelectingItemsControl.SelectedIndexProperty)
                UpdateIndicator(animate: _glide.HasPositioned);
        }

        private void OnTrackLayoutUpdated(object? sender, EventArgs e)
        {
            UpdateIndicator(animate: _glide.HasPositioned && _lastIndex == _tabs.SelectedIndex ? false : _glide.HasPositioned);
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            _glide.Stop();
        }

        private void UpdateIndicator(bool animate)
        {
            if (_track is null || _indicator is null)
                return;

            var idx = _tabs.SelectedIndex;
            if (idx < 0)
            {
                _glide.Hide(resetPosition: true, animate: animate);
                _lastIndex = -1;
                return;
            }

            if (_tabs.ContainerFromIndex(idx) is not Visual container || container.Bounds.Width <= 0)
                return;

            var isUnderline = _tabs.Classes.Contains("underline");
            var origin = container.TranslatePoint(new Point(0, 0), _track);
            if (!origin.HasValue)
                return;

            _indicator.Height = isUnderline ? 2.0 : Math.Max(0, container.Bounds.Height);
            var y = isUnderline ? Math.Max(0, _track.Bounds.Height - 2.0) : origin.Value.Y;
            _glide.ConfigureAxis(trackVertical: true, driveHeight: false);
            _glide.MoveTo(new Rect(origin.Value.X, y, container.Bounds.Width, _indicator.Height), animate);
            _lastIndex = idx;
        }
    }

    private sealed class SelectionRingState
    {
        private readonly ListBox _listBox;
        private readonly SpringGlideTrack _glide;
        private Panel? _track;
        private bool _attached;

        public SelectionRingState(ListBox listBox)
        {
            _listBox = listBox;
            _glide = new SpringGlideTrack(listBox, VelaMotionTokens.Springs.Morph, trackVertical: true, driveHeight: true);
        }

        public void Attach()
        {
            if (_attached)
                return;

            _attached = true;
            _listBox.TemplateApplied += OnTemplateApplied;
            _listBox.PropertyChanged += OnPropertyChanged;
            _listBox.DetachedFromVisualTree += OnDetached;
        }

        public void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _listBox.TemplateApplied -= OnTemplateApplied;
            _listBox.PropertyChanged -= OnPropertyChanged;
            _listBox.DetachedFromVisualTree -= OnDetached;
            if (_track is not null)
                _track.LayoutUpdated -= OnTrackLayoutUpdated;
            _glide.Stop();
            _track = null;
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            if (_track is not null)
                _track.LayoutUpdated -= OnTrackLayoutUpdated;

            _track = e.NameScope.Find<Panel>("PART_Track");
            var ring = e.NameScope.Find<Border>("PART_Ring");
            _glide.AttachIndicator(ring);

            if (_track is not null)
                _track.LayoutUpdated += OnTrackLayoutUpdated;
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == SelectingItemsControl.SelectedIndexProperty)
                UpdateRing(animate: _glide.HasPositioned);
        }

        private void OnTrackLayoutUpdated(object? sender, EventArgs e)
        {
            UpdateRing(animate: false);
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            _glide.Stop();
        }

        private void UpdateRing(bool animate)
        {
            if (_track is null)
                return;

            var idx = _listBox.SelectedIndex;
            if (idx < 0)
            {
                _glide.Hide(resetPosition: true, animate: animate);
                return;
            }

            if (_listBox.ContainerFromIndex(idx) is not Visual container || container.Bounds.Width <= 0)
                return;

            _glide.MoveToTarget(_track, container, animate);
        }
    }
}
