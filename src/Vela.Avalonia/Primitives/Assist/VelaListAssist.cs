using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Attached properties for styling and enhancing standard Avalonia <see cref="ListBox"/> controls
/// with Vela surface variants, density presets, selection indicators, checkmarks, dividers,
/// header/footer/empty slots, and double-click item invocation.
/// </summary>
public static class VelaListAssist
{
    public static readonly AttachedProperty<VelaListBoxVariant> VariantProperty =
        AvaloniaProperty.RegisterAttached<ListBox, VelaListBoxVariant>("Variant", typeof(VelaListAssist), VelaListBoxVariant.Card);

    public static readonly AttachedProperty<VelaDataDensity> DensityProperty =
        AvaloniaProperty.RegisterAttached<ListBox, VelaDataDensity>("Density", typeof(VelaListAssist), VelaDataDensity.Standard);

    public static readonly AttachedProperty<bool> ShowSelectionIndicatorProperty =
        AvaloniaProperty.RegisterAttached<ListBox, bool>("ShowSelectionIndicator", typeof(VelaListAssist), true);

    public static readonly AttachedProperty<bool> ShowCheckmarksProperty =
        AvaloniaProperty.RegisterAttached<ListBox, bool>("ShowCheckmarks", typeof(VelaListAssist), false);

    public static readonly AttachedProperty<bool> ShowDividersProperty =
        AvaloniaProperty.RegisterAttached<ListBox, bool>("ShowDividers", typeof(VelaListAssist), false);

    public static readonly AttachedProperty<object?> HeaderProperty =
        AvaloniaProperty.RegisterAttached<ListBox, object?>("Header", typeof(VelaListAssist));

    public static readonly AttachedProperty<object?> FooterProperty =
        AvaloniaProperty.RegisterAttached<ListBox, object?>("Footer", typeof(VelaListAssist));

    public static readonly AttachedProperty<object?> EmptyContentProperty =
        AvaloniaProperty.RegisterAttached<ListBox, object?>("EmptyContent", typeof(VelaListAssist));

    public static readonly AttachedProperty<bool> IsEmptyProperty =
        AvaloniaProperty.RegisterAttached<ListBox, bool>("IsEmpty", typeof(VelaListAssist), false);

    private static readonly ConditionalWeakTable<ListBox, ListBoxAssistState> States = new();

    static VelaListAssist()
    {
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<ListBox>((lb, _) => EnsureState(lb).Sync());
        VariantProperty.Changed.AddClassHandler<ListBox>((lb, _) => EnsureState(lb).Sync());
        DensityProperty.Changed.AddClassHandler<ListBox>((lb, _) => EnsureState(lb).Sync());
        ShowSelectionIndicatorProperty.Changed.AddClassHandler<ListBox>((lb, _) => EnsureState(lb).Sync());
        ShowCheckmarksProperty.Changed.AddClassHandler<ListBox>((lb, _) => EnsureState(lb).Sync());
        ShowDividersProperty.Changed.AddClassHandler<ListBox>((lb, _) => EnsureState(lb).Sync());
        EmptyContentProperty.Changed.AddClassHandler<ListBox>((lb, _) => EnsureState(lb).Sync());
    }

    public static VelaListBoxVariant GetVariant(ListBox element) => element.GetValue(VariantProperty);
    public static void SetVariant(ListBox element, VelaListBoxVariant value) => element.SetValue(VariantProperty, value);

    public static VelaDataDensity GetDensity(ListBox element) => element.GetValue(DensityProperty);
    public static void SetDensity(ListBox element, VelaDataDensity value) => element.SetValue(DensityProperty, value);

    public static bool GetShowSelectionIndicator(ListBox element) => element.GetValue(ShowSelectionIndicatorProperty);
    public static void SetShowSelectionIndicator(ListBox element, bool value) => element.SetValue(ShowSelectionIndicatorProperty, value);

    public static bool GetShowCheckmarks(ListBox element) => element.GetValue(ShowCheckmarksProperty);
    public static void SetShowCheckmarks(ListBox element, bool value) => element.SetValue(ShowCheckmarksProperty, value);

    public static bool GetShowDividers(ListBox element) => element.GetValue(ShowDividersProperty);
    public static void SetShowDividers(ListBox element, bool value) => element.SetValue(ShowDividersProperty, value);

    public static object? GetHeader(ListBox element) => element.GetValue(HeaderProperty);
    public static void SetHeader(ListBox element, object? value) => element.SetValue(HeaderProperty, value);

    public static object? GetFooter(ListBox element) => element.GetValue(FooterProperty);
    public static void SetFooter(ListBox element, object? value) => element.SetValue(FooterProperty, value);

    public static object? GetEmptyContent(ListBox element) => element.GetValue(EmptyContentProperty);
    public static void SetEmptyContent(ListBox element, object? value) => element.SetValue(EmptyContentProperty, value);

    public static bool GetIsEmpty(ListBox element) => element.GetValue(IsEmptyProperty);
    public static void SetIsEmpty(ListBox element, bool value) => element.SetValue(IsEmptyProperty, value);

    private static ListBoxAssistState EnsureState(ListBox listBox)
        => States.GetValue(listBox, static lb => new ListBoxAssistState(lb));

    private sealed class ListBoxAssistState
    {
        private readonly ListBox _listBox;

        public ListBoxAssistState(ListBox listBox)
        {
            _listBox = listBox;
            _listBox.ContainerPrepared += OnContainerPrepared;
            _listBox.ContainerClearing += OnContainerClearing;
            _listBox.PropertyChanged += OnPropertyChanged;
            _listBox.Items.CollectionChanged += (_, _) => SyncEmpty();
            Sync();
        }

        public void Sync()
        {
            var variant = GetVariant(_listBox);
            var density = GetDensity(_listBox);
            var indicator = GetShowSelectionIndicator(_listBox);
            var checkmarks = GetShowCheckmarks(_listBox);
            var dividers = GetShowDividers(_listBox);

            _listBox.Classes.Set("card", variant == VelaListBoxVariant.Card);
            _listBox.Classes.Set("plain", variant == VelaListBoxVariant.Plain);
            _listBox.Classes.Set("inset", variant == VelaListBoxVariant.Inset);
            _listBox.Classes.Set("compact", density == VelaDataDensity.Compact);
            _listBox.Classes.Set("comfortable", density == VelaDataDensity.Comfortable);
            _listBox.Classes.Set("selection-indicator", indicator);
            _listBox.Classes.Set("checkmark", checkmarks);
            _listBox.Classes.Set("divider", dividers);

            foreach (var container in _listBox.GetRealizedContainers())
            {
                if (container is ListBoxItem item)
                    ApplyToItem(item, variant, density, indicator, checkmarks, dividers);
            }

            SyncEmpty();
        }

        private void SyncEmpty()
        {
            var empty = _listBox.ItemCount == 0 && GetEmptyContent(_listBox) is not null;
            SetIsEmpty(_listBox, empty);
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ItemsControl.ItemCountProperty || e.Property == ItemsControl.ItemsSourceProperty)
                SyncEmpty();
        }

        private void OnContainerPrepared(object? sender, ContainerPreparedEventArgs e)
        {
            if (e.Container is ListBoxItem item)
            {
                ApplyToItem(
                    item,
                    GetVariant(_listBox),
                    GetDensity(_listBox),
                    GetShowSelectionIndicator(_listBox),
                    GetShowCheckmarks(_listBox),
                    GetShowDividers(_listBox));
            }
        }

        private void OnContainerClearing(object? sender, ContainerClearingEventArgs e)
        {
            if (e.Container is ListBoxItem item)
            {
                item.Classes.Set("inset", false);
                item.Classes.Set("compact", false);
                item.Classes.Set("comfortable", false);
                item.Classes.Set("selection-indicator", false);
                item.Classes.Set("checkmark", false);
                item.Classes.Set("divider", false);
            }
        }

        private static void ApplyToItem(
            ListBoxItem item,
            VelaListBoxVariant variant,
            VelaDataDensity density,
            bool indicator,
            bool checkmarks,
            bool dividers)
        {
            item.Classes.Set("inset", variant == VelaListBoxVariant.Inset);
            item.Classes.Set("compact", density == VelaDataDensity.Compact);
            item.Classes.Set("comfortable", density == VelaDataDensity.Comfortable);
            item.Classes.Set("selection-indicator", indicator);
            item.Classes.Set("checkmark", checkmarks);
            item.Classes.Set("divider", dividers);
        }
    }
}
