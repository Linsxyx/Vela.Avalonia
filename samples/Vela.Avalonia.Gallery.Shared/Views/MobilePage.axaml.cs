using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Gallery.Localization;

namespace Vela.Avalonia.Gallery.Views;

public partial class MobilePage : UserControl
{
    private static readonly string[] Tracks =
        ["Blue Hour", "Passing Lights", "After Midnight", "Half Awake", "Distant City", "First Light", "Morning Tide", "Arrival"];
    private bool _queued = true;
    private bool _saved;

    public MobilePage()
    {
        InitializeComponent();
        Refresh.RefreshCommand = RefreshQueueCommand;
        Track.LeadingCommand = SaveCommand;
        Track.TrailingCommand = RemoveCommand;
        Search.TextChanged += (_, _) => UpdateTrack();
        UpdateTrack();
        Tabs.PropertyChanged += (_, e) =>
        {
            if (e.Property == VelaBottomTabBar.SelectedIndexProperty)
            {
                Navigation.PopToRoot();
                QueueScroll.Offset = default;
                UpdateTrack();
            }
        };
    }

    [RelayCommand]
    private async Task RefreshQueueAsync()
    {
        await Task.Delay(650);
        _queued = true;
        UpdateTrack();
        Refresh.IsRefreshing = false;
    }

    [RelayCommand]
    private void Save()
    {
        _saved = true;
        UpdateTrack();
    }

    [RelayCommand]
    private void Remove()
    {
        if (Tabs.SelectedIndex == 0)
            _queued = false;
        else
            _saved = false;
        UpdateTrack();
    }

    private void UpdateTrack()
    {
        var query = Search.Text?.Trim() ?? "";
        var queue = Tabs.SelectedIndex == 0;
        Track.IsVisible = (queue ? _queued : _saved) && "Night Train".Contains(query, StringComparison.OrdinalIgnoreCase);
        var tracks = queue ? Tracks.Where(title => title.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray() : [];
        QueueTracks.ItemsSource = tracks;
        Empty.IsVisible = !Track.IsVisible && tracks.Length == 0;
        Tabs.Items[1].Badge = _saved ? "1" : null;
    }

    private void OnCollapse(object? sender, RoutedEventArgs e) => Player.Collapse();

    private void OnSearch(object? sender, RoutedEventArgs e)
    {
        Navigation.PopToRoot();
        QueueScroll.Offset = default;
        Search.IsVisible = !Search.IsVisible;
        if (Search.IsVisible)
            Search.Focus();
        else
            Search.Text = "";
    }

    private void OnDetails(object? sender, RoutedEventArgs e)
    {
        var title = (sender as Button)?.DataContext as string ?? "Night Train";
        Navigation.Push(new StackPanel
        {
            Spacing = 18,
            Children =
            {
                new VelaNavigationBar { Title = Loc.Instance.Get("StrMobileDetails"), ShowBackButton = true, UseGlassChrome = true },
                new TextBlock { Text = $"{title}  ·  Vela Sessions", Margin = new Thickness(20, 0), FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = Loc.Instance.Get("StrMobileBackHint"), Margin = new Thickness(20, 0), TextWrapping = TextWrapping.Wrap },
            },
        });
    }

    private void OnActions(object? sender, RoutedEventArgs e)
    {
        var loc = Loc.Instance;
        Sheets.ShowActionSheet(
        [
            new() { Title = loc.Get("StrMobileSave"), IsEnabled = !_saved, OnClick = Save },
            new() { Title = loc.Get("StrMobileRemove"), IsEnabled = Track.IsVisible, IsDestructive = true, OnClick = Remove },
        ],
        headerContent: new TextBlock { Text = "Night Train  ·  Vela Sessions", FontWeight = FontWeight.SemiBold },
        cancelText: loc.Get("StrCancel"));
    }
}
