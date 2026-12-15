using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Safe-area-aware page header. Without an explicit <see cref="BackCommand"/>,
/// the back button pops the nearest enclosing <see cref="VelaNavigationStack"/>.
/// </summary>
public class VelaNavigationBar : TemplatedControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<VelaNavigationBar, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<VelaNavigationBar, string?>(nameof(Subtitle));

    public static readonly StyledProperty<bool> ShowBackButtonProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(ShowBackButton));

    public static readonly StyledProperty<ICommand?> BackCommandProperty =
        AvaloniaProperty.Register<VelaNavigationBar, ICommand?>(nameof(BackCommand));

    public static readonly StyledProperty<object?> LeadingContentProperty =
        AvaloniaProperty.Register<VelaNavigationBar, object?>(nameof(LeadingContent));

    public static readonly StyledProperty<object?> TrailingContentProperty =
        AvaloniaProperty.Register<VelaNavigationBar, object?>(nameof(TrailingContent));

    public static readonly StyledProperty<bool> ApplyTopSafeAreaProperty =
        AvaloniaProperty.Register<VelaNavigationBar, bool>(nameof(ApplyTopSafeArea), true);

    public static readonly StyledProperty<VelaSurfaceMaterial> SurfaceMaterialProperty =
        AvaloniaProperty.Register<VelaNavigationBar, VelaSurfaceMaterial>(nameof(SurfaceMaterial));

    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public bool ShowBackButton { get => GetValue(ShowBackButtonProperty); set => SetValue(ShowBackButtonProperty, value); }
    public ICommand? BackCommand { get => GetValue(BackCommandProperty); set => SetValue(BackCommandProperty, value); }
    public object? LeadingContent { get => GetValue(LeadingContentProperty); set => SetValue(LeadingContentProperty, value); }
    public object? TrailingContent { get => GetValue(TrailingContentProperty); set => SetValue(TrailingContentProperty, value); }
    public bool ApplyTopSafeArea { get => GetValue(ApplyTopSafeAreaProperty); set => SetValue(ApplyTopSafeAreaProperty, value); }
    public VelaSurfaceMaterial SurfaceMaterial { get => GetValue(SurfaceMaterialProperty); set => SetValue(SurfaceMaterialProperty, value); }

    private Button? _back;
    private Border? _surface;
    private VelaSafeArea? _safeArea;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_back is not null)
            _back.Click -= OnBackClick;
        _back = e.NameScope.Find<Button>("PART_Back");
        if (_back is not null)
            _back.Click += OnBackClick;
        _surface = e.NameScope.Find<Border>("PART_Surface");
        _safeArea = e.NameScope.Find<VelaSafeArea>("PART_SafeArea");
        UpdateChrome();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ApplyTopSafeAreaProperty || change.Property == SurfaceMaterialProperty)
            UpdateChrome();
    }

    private void UpdateChrome()
    {
        if (_safeArea is not null)
            _safeArea.Edges = ApplyTopSafeArea ? VelaSafeAreaEdges.Top : VelaSafeAreaEdges.None;
        MobileChrome.ApplySurface(_surface, SurfaceMaterial);
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        if (BackCommand is null)
            this.FindAncestorOfType<VelaNavigationStack>()?.Pop();
    }
}
