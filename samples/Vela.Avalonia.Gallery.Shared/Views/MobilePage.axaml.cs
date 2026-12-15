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
    private bool _queued = true;
    private bool _saved;

    public MobilePage()
    {
        InitializeComponent();
        Refresh.RefreshCommand = RefreshQueueCommand;
        Track.LeadingCommand = SaveCommand;
        Track.TrailingCommand = RemoveCommand;
        Tabs.PropertyChanged += (_, e) =>
        {
            if (e.Property == VelaBottomTabBar.SelectedIndexProperty)
            {
                Navigation.PopToRoot();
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
        Track.IsVisible = Tabs.SelectedIndex == 0 ? _queued : _saved;
        Empty.IsVisible = !Track.IsVisible;
        Tabs.Items[1].Badge = _saved ? "1" : null;
    }

    private void OnCollapse(object? sender, RoutedEventArgs e) => Player.Collapse();

    private void OnDetails(object? sender, RoutedEventArgs e)
    {
        Navigation.Push(new StackPanel
        {
            Spacing = 18,
            Children =
            {
                new VelaNavigationBar { Title = Loc.Instance.Get("StrMobileDetails"), ShowBackButton = true },
                new TextBlock { Text = "Night Train  ·  Vela Sessions", Margin = new Thickness(20, 0), FontWeight = FontWeight.SemiBold },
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
