using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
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

/// <summary>A scrollable action list with an optional preview, optional multi-column grid layout, and a separate cancel button.</summary>
[PseudoClasses(":grid")]
[TemplatePart("PART_Actions", typeof(Panel))]
[TemplatePart("PART_Cancel", typeof(Button))]
[TemplatePart("PART_Header", typeof(Border))]
public class VelaActionSheet : TemplatedControl
{
    public static readonly StyledProperty<Control?> HeaderContentProperty =
        AvaloniaProperty.Register<VelaActionSheet, Control?>(nameof(HeaderContent));

    public static readonly StyledProperty<string?> CancelTextProperty =
        AvaloniaProperty.Register<VelaActionSheet, string?>(nameof(CancelText), "Cancel");

    /// <summary>
    /// Number of columns for arranging action buttons. Defaults to <c>1</c> (vertical list);
    /// values greater than <c>1</c> arrange actions in a <see cref="UniformGrid"/> with that many columns.
    /// </summary>
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<VelaActionSheet, int>(
            nameof(Columns),
            1,
            coerce: static (_, v) => Math.Max(1, v));

    public Control? HeaderContent { get => GetValue(HeaderContentProperty); set => SetValue(HeaderContentProperty, value); }
    public string? CancelText { get => GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }
    public int Columns { get => GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }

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
        else if (change.Property == ColumnsProperty)
            RebuildActions();
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => this.FindAncestorOfType<VelaBottomSheetHost>()?.Close();

    private void RebuildActions()
    {
        var columns = Math.Max(1, Columns);
        var isGrid = columns > 1;
        PseudoClasses.Set(":grid", isGrid);

        if (_items is null)
            return;

        _items.Children.Clear();

        Panel targetHost;
        if (_items is UniformGrid existingGrid)
        {
            existingGrid.Columns = columns;
            targetHost = existingGrid;
        }
        else if (isGrid)
        {
            var grid = new UniformGrid { Columns = columns };
            _items.Children.Add(grid);
            targetHost = grid;
        }
        else
        {
            targetHost = _items;
        }

        foreach (var item in Items)
            targetHost.Children.Add(BuildActionButton(item, isGrid));
    }

    private Button BuildActionButton(VelaActionSheetItem item, bool isGrid)
    {
        Button button;
        if (isGrid)
        {
            var tile = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };

            if (item.Icon is not null)
            {
                tile.Children.Add(new PathIcon
                {
                    Data = item.Icon,
                    Width = 20,
                    Height = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                });
            }

            tile.Children.Add(new TextBlock
            {
                Text = item.Title,
                FontWeight = FontWeight.Medium,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
            });

            if (!string.IsNullOrEmpty(item.Subtitle))
            {
                tile.Children.Add(new TextBlock
                {
                    Text = item.Subtitle,
                    FontSize = 11.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaTextSecondaryBrush"),
                });
            }

            button = new Button
            {
                MinHeight = 52,
                Margin = new Thickness(4),
                Padding = new Thickness(10, 8),
                CornerRadius = new CornerRadius(14),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsEnabled = item.IsEnabled,
                Command = item.Command,
                Content = tile,
                [!BackgroundProperty] = VelaResourceBinding.Create("VelaSurfaceMutedBrush"),
                [!ForegroundProperty] = VelaResourceBinding.Create(item.IsDestructive ? "VelaDangerBrush" : "VelaForegroundBrush"),
                [!ThemeProperty] = VelaResourceBinding.Create("VelaIconButtonTheme"),
            };
        }
        else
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

            button = new Button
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
        }

        button.Click += (_, _) =>
        {
            this.FindAncestorOfType<VelaBottomSheetHost>()?.Close();
            item.OnClick?.Invoke();
        };
        return button;
    }
}
