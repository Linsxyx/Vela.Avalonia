using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.VisualTree;

namespace Vela.Avalonia.Controls;

/// <summary>A single action, with optional secondary text and destructive emphasis.</summary>
public sealed class VelaActionSheetItem
{
    public string? Title { get; init; }
    public string? Subtitle { get; init; }
    public Geometry? Icon { get; init; }
    public bool IsDestructive { get; init; }
    public bool IsEnabled { get; init; } = true;
    public ICommand? Command { get; init; }
    public Action? OnClick { get; init; }
}

/// <summary>A scrollable action list with an optional preview and a separate cancel button.</summary>
public class VelaActionSheet : TemplatedControl
{
    public static readonly StyledProperty<Control?> HeaderContentProperty =
        AvaloniaProperty.Register<VelaActionSheet, Control?>(nameof(HeaderContent));

    public static readonly StyledProperty<string?> CancelTextProperty =
        AvaloniaProperty.Register<VelaActionSheet, string?>(nameof(CancelText), "Cancel");

    public Control? HeaderContent { get => GetValue(HeaderContentProperty); set => SetValue(HeaderContentProperty, value); }
    public string? CancelText { get => GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }

    [Content]
    public ObservableCollection<VelaActionSheetItem> Items { get; } = new();

    private Panel? _items;
    private Border? _header;
    private Button? _cancel;

    public VelaActionSheet() => Items.CollectionChanged += (_, _) => RebuildActions();

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_header is not null)
            _header.Child = null;
        if (_cancel is not null)
            _cancel.Click -= OnCancel;

        _header = e.NameScope.Find<Border>("PART_Header");
        _cancel = e.NameScope.Find<Button>("PART_Cancel");
        _items = e.NameScope.Find<Panel>("PART_Actions");
        if (_header is not null)
            _header.Child = HeaderContent;
        if (_cancel is not null)
            _cancel.Click += OnCancel;
        RebuildActions();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HeaderContentProperty && _header is not null)
            _header.Child = HeaderContent;
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => this.FindAncestorOfType<VelaBottomSheetHost>()?.Close();

    private void RebuildActions()
    {
        if (_items is null)
            return;

        _items.Children.Clear();
        foreach (var item in Items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            if (item.Icon is not null)
                row.Children.Add(new PathIcon { Data = item.Icon, Width = 20, Height = 20 });

            var labels = new StackPanel { Spacing = 2 };
            labels.Children.Add(new TextBlock { Text = item.Title, FontWeight = FontWeight.Medium });
            if (!string.IsNullOrEmpty(item.Subtitle))
            {
                labels.Children.Add(new TextBlock
                {
                    Text = item.Subtitle,
                    FontSize = 12,
                    [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaTextSecondaryBrush"),
                });
            }
            row.Children.Add(labels);

            var button = new Button
            {
                MinHeight = 48,
                Padding = new Thickness(12, 8),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                IsEnabled = item.IsEnabled,
                Command = item.Command,
                Content = row,
                [!ForegroundProperty] = VelaResourceBinding.Create(item.IsDestructive ? "VelaDangerBrush" : "VelaForegroundBrush"),
                [!ThemeProperty] = VelaResourceBinding.Create("VelaIconButtonTheme"),
            };
            button.Click += (_, _) =>
            {
                this.FindAncestorOfType<VelaBottomSheetHost>()?.Close();
                item.OnClick?.Invoke();
            };
            _items.Children.Add(button);
        }
    }
}
