using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Unified attached properties bringing Vela field chrome, sizing, icons, badges,
/// clear buttons, and loading states directly onto standard Avalonia controls
/// (<see cref="Button"/>, <see cref="TextBox"/>, <see cref="CheckBox"/>, <see cref="ComboBox"/>,
/// <see cref="ListBoxItem"/>, <see cref="TabItem"/>) without requiring wrapper subclasses.
/// </summary>
public static class VelaAssist
{
    public static readonly AttachedProperty<string?> LabelProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Label", typeof(VelaAssist));

    public static readonly AttachedProperty<string?> DescriptionProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Description", typeof(VelaAssist));

    public static readonly AttachedProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("ErrorMessage", typeof(VelaAssist));

    public static readonly AttachedProperty<Geometry?> LeadingIconProperty =
        AvaloniaProperty.RegisterAttached<Control, Geometry?>("LeadingIcon", typeof(VelaAssist));

    public static readonly AttachedProperty<Geometry?> IconProperty =
        AvaloniaProperty.RegisterAttached<Control, Geometry?>("Icon", typeof(VelaAssist));

    public static readonly AttachedProperty<object?> BadgeProperty =
        AvaloniaProperty.RegisterAttached<Control, object?>("Badge", typeof(VelaAssist));

    public static readonly AttachedProperty<string?> MetaProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Meta", typeof(VelaAssist));

    public static readonly AttachedProperty<bool> IsClearableProperty =
        AvaloniaProperty.RegisterAttached<TextBox, bool>("IsClearable", typeof(VelaAssist));

    public static readonly AttachedProperty<bool> IsLoadingProperty =
        AvaloniaProperty.RegisterAttached<Button, bool>("IsLoading", typeof(VelaAssist));

    public static readonly AttachedProperty<VelaControlSize> SizeProperty =
        AvaloniaProperty.RegisterAttached<Control, VelaControlSize>("Size", typeof(VelaAssist), VelaControlSize.Medium);

    public static readonly AttachedProperty<VelaButtonVariant?> VariantProperty =
        AvaloniaProperty.RegisterAttached<Button, VelaButtonVariant?>("Variant", typeof(VelaAssist));

    private static readonly ConditionalWeakTable<TextBox, ClearableTextBoxState> ClearableStates = new();
    private static readonly ConditionalWeakTable<Button, LoadingButtonState> LoadingStates = new();

    static VelaAssist()
    {
        ErrorMessageProperty.Changed.AddClassHandler<Control>((c, e) =>
            c.Classes.Set("error", !string.IsNullOrEmpty(e.NewValue as string)));

        SizeProperty.Changed.AddClassHandler<Control>((c, e) =>
        {
            var size = e.NewValue is VelaControlSize s ? s : VelaControlSize.Medium;
            c.Classes.Set("sm", size == VelaControlSize.Small);
            c.Classes.Set("md", size == VelaControlSize.Medium);
            c.Classes.Set("lg", size == VelaControlSize.Large);
        });

        VariantProperty.Changed.AddClassHandler<Button>((b, e) =>
        {
            var variant = e.NewValue as VelaButtonVariant?;
            b.Classes.Set("primary", variant == VelaButtonVariant.Primary);
            b.Classes.Set("secondary", variant == VelaButtonVariant.Secondary);
            b.Classes.Set("ghost", variant == VelaButtonVariant.Ghost);
            b.Classes.Set("danger", variant == VelaButtonVariant.Danger);
        });

        IsClearableProperty.Changed.AddClassHandler<TextBox>(OnIsClearableChanged);
        IsLoadingProperty.Changed.AddClassHandler<Button>(OnIsLoadingChanged);
    }

    public static string? GetLabel(Control element) => element.GetValue(LabelProperty);
    public static void SetLabel(Control element, string? value) => element.SetValue(LabelProperty, value);

    public static string? GetDescription(Control element) => element.GetValue(DescriptionProperty);
    public static void SetDescription(Control element, string? value) => element.SetValue(DescriptionProperty, value);

    public static string? GetErrorMessage(Control element) => element.GetValue(ErrorMessageProperty);
    public static void SetErrorMessage(Control element, string? value) => element.SetValue(ErrorMessageProperty, value);

    public static Geometry? GetLeadingIcon(Control element) => element.GetValue(LeadingIconProperty);
    public static void SetLeadingIcon(Control element, Geometry? value) => element.SetValue(LeadingIconProperty, value);

    public static Geometry? GetIcon(Control element) => element.GetValue(IconProperty);
    public static void SetIcon(Control element, Geometry? value) => element.SetValue(IconProperty, value);

    public static object? GetBadge(Control element) => element.GetValue(BadgeProperty);
    public static void SetBadge(Control element, object? value) => element.SetValue(BadgeProperty, value);

    public static string? GetMeta(Control element) => element.GetValue(MetaProperty);
    public static void SetMeta(Control element, string? value) => element.SetValue(MetaProperty, value);

    public static bool GetIsClearable(TextBox element) => element.GetValue(IsClearableProperty);
    public static void SetIsClearable(TextBox element, bool value) => element.SetValue(IsClearableProperty, value);

    public static bool GetIsLoading(Button element) => element.GetValue(IsLoadingProperty);
    public static void SetIsLoading(Button element, bool value) => element.SetValue(IsLoadingProperty, value);

    public static VelaControlSize GetSize(Control element) => element.GetValue(SizeProperty);
    public static void SetSize(Control element, VelaControlSize value) => element.SetValue(SizeProperty, value);

    public static VelaButtonVariant? GetVariant(Button element) => element.GetValue(VariantProperty);
    public static void SetVariant(Button element, VelaButtonVariant? value) => element.SetValue(VariantProperty, value);

    private static void OnIsClearableChanged(TextBox textBox, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            var state = ClearableStates.GetValue(textBox, static tb => new ClearableTextBoxState(tb));
            state.Attach();
        }
        else if (ClearableStates.TryGetValue(textBox, out var state))
        {
            state.Detach();
            ClearableStates.Remove(textBox);
        }
    }

    private static void OnIsLoadingChanged(Button button, AvaloniaPropertyChangedEventArgs e)
    {
        var loading = e.NewValue is true;
        button.Classes.Set("loading", loading);
        if (loading)
        {
            var state = LoadingStates.GetValue(button, static b => new LoadingButtonState(b));
            state.Attach();
        }
        else if (LoadingStates.TryGetValue(button, out var state))
        {
            state.Detach();
            LoadingStates.Remove(button);
        }
    }

    private sealed class ClearableTextBoxState
    {
        private readonly TextBox _textBox;
        private Button? _clearButton;
        private bool _attached;

        public ClearableTextBoxState(TextBox textBox) => _textBox = textBox;

        public void Attach()
        {
            if (_attached)
                return;

            _attached = true;
            _textBox.TemplateApplied += OnTemplateApplied;
            _textBox.PropertyChanged += OnPropertyChanged;
            _textBox.DetachedFromVisualTree += OnDetached;
            SyncHasText();
        }

        public void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _textBox.TemplateApplied -= OnTemplateApplied;
            _textBox.PropertyChanged -= OnPropertyChanged;
            _textBox.DetachedFromVisualTree -= OnDetached;
            DetachClearButton();
            _textBox.Classes.Set("has-text", false);
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            DetachClearButton();
            _clearButton = e.NameScope.Find<Button>("PART_ClearButton");
            if (_clearButton is not null)
                _clearButton.Click += OnClearClick;
            SyncHasText();
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == TextBox.TextProperty)
                SyncHasText();
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            DetachClearButton();
        }

        private void DetachClearButton()
        {
            if (_clearButton is not null)
            {
                _clearButton.Click -= OnClearClick;
                _clearButton = null;
            }
        }

        private void OnClearClick(object? sender, RoutedEventArgs e)
        {
            _textBox.Clear();
            _textBox.Focus();
        }

        private void SyncHasText()
        {
            _textBox.Classes.Set("has-text", GetIsClearable(_textBox) && !string.IsNullOrEmpty(_textBox.Text));
        }
    }

    private sealed class LoadingButtonState
    {
        private readonly Button _button;
        private bool _attached;

        public LoadingButtonState(Button button) => _button = button;

        public void Attach()
        {
            if (_attached)
                return;

            _attached = true;
            _button.AddHandler(Button.ClickEvent, OnButtonClick, RoutingStrategies.Tunnel);
        }

        public void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _button.RemoveHandler(Button.ClickEvent, OnButtonClick);
        }

        private void OnButtonClick(object? sender, RoutedEventArgs e)
        {
            if (GetIsLoading(_button))
                e.Handled = true;
        }
    }
}
