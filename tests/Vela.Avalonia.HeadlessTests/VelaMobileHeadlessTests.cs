using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Gallery.Views;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaMobileHeadlessTests
{
    [AvaloniaFact]
    public void SafeArea_InheritsPreviewInsetsAndTracksKeyboardChanges()
    {
        var body = new Border();
        var area = new VelaSafeArea { Content = body, AvoidKeyboard = true };
        var parent = new Grid { Children = { area } };
        VelaSafeArea.SetSimulatedInsets(parent, new Thickness(8, 30, 6, 20));
        using var preview = new Preview(parent);
        Assert.Equal(new Thickness(8, 30, 6, 20), area.Padding);
        Assert.Equal(550, body.Bounds.Height);
        VelaSafeArea.SetSimulatedKeyboardHeight(parent, 230);
        preview.Layout();
        Assert.Equal(340, body.Bounds.Height);
        area.AvoidKeyboard = false;
        area.Edges = VelaSafeAreaEdges.Bottom;
        preview.Layout();
        Assert.Equal(580, body.Bounds.Height);
    }

    [AvaloniaFact]
    public void TabBar_SelectsByPointerAndHidesPastTheSafeArea()
    {
        var tabs = new VelaBottomTabBar
        {
            Items =
            {
                new VelaBottomTabItem { Header = "Home" },
                new VelaBottomTabItem { Header = "Saved", Badge = "2", Tag = "saved" },
            },
        };
        VelaSafeArea.SetSimulatedInsets(tabs, new Thickness(0, 0, 0, 20));
        using var preview = new Preview(tabs);
        Assert.Equal(80, tabs.Bounds.Height);
        Assert.True(tabs.Items[1].Bounds.Height >= 48);
        preview.Click(tabs.Items[1]);
        Assert.Equal(1, tabs.SelectedIndex);
        Assert.Same(tabs.Items[1], tabs.SelectedItem);
        Assert.True(tabs.Items[1].IsSelected);
        var indicator = Part<Border>(tabs, "PART_Indicator");
        Assert.True(Assert.IsType<TranslateTransform>(indicator.RenderTransform).X > 160);
        tabs.SelectedIndex = 0;
        Assert.True(tabs.Items[0].IsSelected);
        tabs.Variant = VelaBottomTabBarVariant.Floating;
        tabs.SurfaceMaterial = VelaSurfaceMaterial.Frosted;
        tabs.ApplyBottomSafeArea = false;
        tabs.HideProgress = 1;
        preview.Layout();
        var root = Part<Grid>(tabs, "PART_Root");
        Assert.False(root.IsHitTestVisible);
        Assert.True(Assert.IsType<TranslateTransform>(root.RenderTransform).Y >= tabs.Bounds.Height);
    }

    [AvaloniaFact]
    public void NavigationStack_NotifiesBothPageAndContextAndHandlesBackExactlyOnce()
    {
        var model = new AwarePage();
        var root = new AwarePage { DataContext = model };
        var stack = new VelaNavigationStack { RootContent = root };
        var pushed = 0;
        var popped = 0;
        stack.Pushed += (_, _) => pushed++;
        stack.Popped += (_, _) => popped++;
        using var preview = new Preview(stack);
        var detail = new AwarePage();
        stack.Push(detail);
        preview.Layout();
        Assert.Equal(1, root.Left);
        Assert.Equal(1, model.Left);
        Assert.Equal(1, detail.Entered);
        Assert.True(preview.Back());
        Assert.False(preview.Back());
        Assert.Equal(1, detail.Left);
        Assert.Equal(2, model.Entered);
        Assert.Equal(2, root.Entered);
        Assert.Equal(1, pushed);
        Assert.Equal(1, popped);
        Assert.Null(detail.GetVisualParent());
        Assert.Same(root, stack.CurrentContent);
    }

    [AvaloniaFact]
    public void NavigationStack_EdgeSwipeAndBackButtonPopOnlyWhenRequested()
    {
        var stack = new VelaNavigationStack { RootContent = new Border() };
        using var preview = new Preview(stack);
        var bar = new VelaNavigationBar { Title = "Detail", ShowBackButton = true };
        VelaSafeArea.SetSimulatedInsets(stack, new Thickness(0, 30, 0, 0));
        stack.Push(bar);
        preview.Layout();
        Assert.Equal(82, bar.Bounds.Height);
        preview.Drag(new Point(120, 200), new Point(300, 200));
        Assert.Equal(2, stack.Depth);
        preview.Drag(new Point(5, 200), new Point(250, 200));
        Assert.Equal(1, stack.Depth);
        stack.Push(bar);
        preview.Layout();
        preview.Click(Part<Button>(bar, "PART_Back"));
        Assert.Equal(1, stack.Depth);
    }

    [AvaloniaTheory]
    [InlineData(VelaSurfaceMaterial.Solid, true)]
    [InlineData(VelaSurfaceMaterial.LiquidGlass, false)]
    [InlineData(VelaSurfaceMaterial.GlassCard, true)]
    public void BottomSheet_CloseAndImmediateReuseReleaseBothParents(VelaSurfaceMaterial material, bool reduced)
    {
        var host = new VelaBottomSheetHost { Content = new Border() };
        using var preview = new Preview(host, reduced);
        var body = new Border { Height = 150 };
        var count = 0;
        for (var i = 0; i < 3; i++)
        {
            host.Show(body, new VelaBottomSheetOptions { Material = material }, () =>
            {
                Assert.Null(body.Parent);
                Assert.Null(body.GetVisualParent());
                count++;
            });
            preview.Layout();
            Assert.NotNull(body.GetVisualParent());
            if (reduced)
                Assert.Equal(178, Part<Border>(host, "PART_Sheet").Bounds.Height);
            if (i == 0)
                Assert.True(preview.Back());
            else
                host.Close();
            Assert.False(host.IsSheetOpen);
            host.Close();
        }
        Assert.Equal(3, count);
    }

    [AvaloniaFact]
    public void BottomSheet_RespectsNestedScrollOffsetDetentsAndScrim()
    {
        var host = new VelaBottomSheetHost();
        using var preview = new Preview(host);
        var scroll = new ScrollViewer { Content = new Border { Height = 1200, Background = Brushes.Transparent } };
        var options = new VelaBottomSheetOptions
        {
            Detents = [VelaSheetDetent.Fraction(0.5), VelaSheetDetent.Fraction(0.8)],
            IsDragDismissEnabled = false,
        };
        host.Show(scroll, options);
        preview.Layout();
        var panel = Part<Border>(host, "PART_Sheet");
        Assert.Equal(300, panel.Bounds.Height);
        preview.Drag(new Point(100, 314), new Point(100, 130));
        Assert.Equal(480, panel.Bounds.Height);
        scroll.Offset = new Vector(0, 100);
        preview.Layout();
        preview.Drag(new Point(120, 210), new Point(120, 410));
        Assert.Equal(480, panel.Bounds.Height);
        scroll.Offset = default;
        preview.Layout();
        preview.Drag(new Point(120, 210), new Point(120, 410));
        Assert.Equal(300, panel.Bounds.Height);
        preview.Click(new Point(40, 40));
        Assert.False(host.IsSheetOpen);
    }

    [AvaloniaFact]
    public void ActionSheet_DisabledActionIsInertAndCancelReleasesHeader()
    {
        var host = new VelaBottomSheetHost();
        using var preview = new Preview(host);
        var header = new TextBlock { Text = "Track preview" };
        var command = new TestCommand();
        var clicks = 0;
        VelaActionSheetItem[] actions =
        [
            new() { Title = "Disabled", IsEnabled = false, OnClick = () => clicks++ },
            new() { Title = "Remove", Subtitle = "From queue", IsDestructive = true, Command = command, OnClick = () => clicks++ },
        ];
        host.ShowActionSheet(actions, header);
        preview.Layout();
        var rows = Part<StackPanel>(host, "PART_Actions").Children;
        preview.Click(rows[0]);
        Assert.True(host.IsSheetOpen);
        Assert.Equal(0, clicks);
        preview.Click(rows[1]);
        Assert.Equal(1, clicks);
        Assert.Equal(1, command.Calls);
        Assert.False(host.IsSheetOpen);
        Assert.Null(header.GetVisualParent());
        host.ShowActionSheet(actions, header);
        preview.Layout();
        preview.Click(Part<Button>(host, "PART_Cancel"));
        Assert.Null(header.Parent);
        Assert.False(host.IsSheetOpen);
        Assert.Equal(1, clicks);
    }

    [AvaloniaFact]
    public void ExpandableSheet_TapsDragsAndBackPrioritizeTheFrontmostLayer()
    {
        var sheet = new VelaExpandableSheet { CollapsedContent = "Mini", ExpandedContent = "Now playing", BottomOffset = 60 };
        var stack = new VelaNavigationStack { RootContent = "Home" };
        var host = new VelaBottomSheetHost { Content = new Grid { Children = { stack, sheet } } };
        using var preview = new Preview(host);
        stack.Push("Detail");
        preview.Click(new Point(160, 510));
        Assert.True(sheet.IsExpanded);
        Assert.Equal(1, sheet.ExpansionProgress);
        Assert.Equal(600, Part<Border>(sheet, "PART_Sheet").Bounds.Height);
        host.Show(new Border { Height = 80 });
        Assert.True(preview.Back());
        Assert.False(host.IsSheetOpen);
        Assert.True(sheet.IsExpanded);
        Assert.True(preview.Back());
        Assert.False(sheet.IsExpanded);
        Assert.Equal(2, stack.Depth);
        Assert.True(preview.Back());
        Assert.False(preview.Back());
        preview.Layout();
        preview.Drag(new Point(160, 510), new Point(160, 100));
        Assert.True(sheet.IsExpanded);
        preview.Drag(new Point(160, 100), new Point(160, 510));
        Assert.False(sheet.IsExpanded);
        Assert.Equal(0, sheet.ExpansionProgress);
    }

    [AvaloniaFact]
    public void PullToRefresh_RequiresThresholdAndDoesNotReenter()
    {
        var command = new TestCommand();
        var refresh = new VelaPullToRefresh { Content = new Border { Background = Brushes.Transparent }, RefreshCommand = command };
        using var preview = new Preview(refresh);
        preview.Drag(new Point(100, 40), new Point(100, 80));
        Assert.False(refresh.IsRefreshing);
        preview.Drag(new Point(100, 40), new Point(100, 150));
        Assert.True(refresh.IsRefreshing);
        Assert.True(Part<VelaSpinnerRing>(refresh, "PART_Spinner").IsActive);
        preview.Drag(new Point(100, 80), new Point(100, 200));
        Assert.Equal(1, command.Calls);
        refresh.IsRefreshing = false;
        Assert.False(Part<VelaSpinnerRing>(refresh, "PART_Spinner").IsActive);
    }

    [AvaloniaFact]
    public void SwipeActionItem_RevealsBothSidesAndExecutesOnlyOnTap()
    {
        var leading = new TestCommand();
        var trailing = new TestCommand();
        var row = new VelaSwipeActionItem
        {
            Content = "Track", LeadingActionContent = "Save", TrailingActionContent = "Remove",
            LeadingCommand = leading, TrailingCommand = trailing,
        };
        using var preview = new Preview(row);
        var translation = Assert.IsType<TranslateTransform>(row.Presenter!.RenderTransform);
        preview.Drag(new Point(150, 100), new Point(260, 100));
        Assert.True(translation.X >= row.SwipeThreshold);
        Assert.Equal(0, leading.Calls);
        preview.Click(Part<Button>(row, "PART_Leading"));
        Assert.Equal(1, leading.Calls);
        Assert.Equal(0, translation.X);
        preview.Drag(new Point(150, 100), new Point(40, 100));
        Assert.True(translation.X <= -row.SwipeThreshold);
        preview.Click(Part<Button>(row, "PART_Trailing"));
        Assert.Equal(1, trailing.Calls);
        row.Close();
        Assert.Equal(0, translation.X);
    }

    [AvaloniaFact]
    public void TouchPull_RefreshesOnlyAtTopOfScrollViewer()
    {
        var command = new TestCommand();
        var scroll = new ScrollViewer { Content = new Border { Height = 1500, Background = Brushes.Transparent } };
        var refresh = new VelaPullToRefresh { Content = scroll, RefreshCommand = command };
        using var preview = new Preview(refresh);
        scroll.Offset = new Vector(0, 500);
        preview.Layout();
        preview.TouchDrag(new Point(100, 40), new Point(100, 160));
        Assert.Equal(0, command.Calls);
        scroll.Offset = default;
        preview.Layout();
        preview.TouchDrag(new Point(100, 40), new Point(100, 160));
        Assert.Equal(1, command.Calls);
    }

    [AvaloniaFact]
    public void BottomSheet_TouchDragDismissesAndReleasesBody()
    {
        var host = new VelaBottomSheetHost();
        var body = new Border { Height = 220 };
        host.Show(body);
        using var preview = new Preview(host);
        Assert.True(host.IsSheetOpen);
        preview.TouchDrag(new Point(160, 365), new Point(160, 555));
        Assert.False(host.IsSheetOpen);
        Assert.Null(body.Parent);
        Assert.Null(body.GetVisualParent());
    }

    [AvaloniaFact]
    public void OpticalMaterial_FallsBackWithoutARegisteredProvider()
    {
        VelaSurfaceRegistry.Unregister(VelaGlassSurfaceProvider.Instance);
        try
        {
            var host = new VelaBottomSheetHost();
            using var preview = new Preview(host);
            var body = new Border { Height = 140 };
            host.Show(body, new VelaBottomSheetOptions { Material = VelaSurfaceMaterial.LiquidGlass });
            preview.Layout();
            Assert.IsType<Border>(Part<Border>(host, "PART_Surface").Child);
            Assert.Equal(140, body.Bounds.Height);
            host.Close();
            Assert.Null(body.GetVisualParent());
        }
        finally
        {
            VelaGlassSurfaceProvider.EnsureRegistered();
        }
    }

    [AvaloniaFact]
    public void Springs_ReverseInFlightAndSettleOnTheCurrentDestination()
    {
        var root = new Border();
        var detail = new Border();
        var stack = new VelaNavigationStack { RootContent = root };
        var player = new VelaExpandableSheet { CollapsedContent = "Mini", ExpandedContent = "Full" };
        using var preview = new Preview(new Grid { Children = { stack, player } }, reducedMotion: false);
        stack.Push(detail);
        player.Expand();
        preview.Layout();
        Assert.InRange(player.ExpansionProgress, 0.00001, 0.99999);
        Assert.InRange(Part<Border>(stack, "PART_Dim").Opacity, 0.00001, 0.16);
        Assert.NotNull(root.GetVisualParent());

        player.Collapse();
        stack.Pop();
        VelaMotionOptions.ReducedMotion = true;
        preview.Layout();
        Assert.Equal(0, player.ExpansionProgress);
        Assert.Null(detail.GetVisualParent());
        Assert.Same(root, stack.CurrentContent);
        Assert.False(Part<Border>(stack, "PART_Under").IsVisible);
    }

    [AvaloniaFact]
    public void Gallery_CompactPreviewConnectsNavigationSheetsAndTabs()
    {
        var page = new MobilePage();
        using var preview = new Preview(page);
        var stack = Part<VelaNavigationStack>(page, "Navigation");
        var player = Part<VelaExpandableSheet>(page, "Player");
        var tabs = Part<VelaBottomTabBar>(page, "Tabs");
        var track = Part<VelaSwipeActionItem>(page, "Track");
        Assert.Equal(72, tabs.Bounds.Height);
        preview.Click(track);
        Assert.True(stack.CanGoBack);
        Assert.True(preview.Back());
        preview.Layout();
        preview.Click(tabs.Items[1]);
        Assert.Equal(1, tabs.SelectedIndex);
        Assert.False(track.IsVisible);
        player.Expand();
        Assert.Equal(1, tabs.HideProgress);
        Assert.True(preview.Back());
        Assert.Equal(0, tabs.HideProgress);
    }

    private static T Part<T>(Control parent, string name) where T : Control =>
        parent.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    private sealed class AwarePage : Border, IVelaNavigationAware
    {
        public int Entered { get; private set; }
        public int Left { get; private set; }
        public void OnNavigatedTo() => Entered++;
        public void OnNavigatedFrom() => Left++;
    }

    private sealed class TestCommand : ICommand
    {
        public int Calls { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => Calls++;
    }

    private sealed class Preview : IDisposable
    {
        private readonly Window _window;
        private readonly bool _previous = VelaMotionOptions.ReducedMotion;

        public Preview(Control content, bool reducedMotion = true)
        {
            VelaMotionOptions.ReducedMotion = reducedMotion;
            _window = new Window { Width = 320, Height = 600, Content = content };
            _window.Show();
            Layout();
        }

        public void Layout() => HeadlessLeakVerifier.FlushLayoutAndRender(_window);

        public bool Back()
        {
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            _window.RaiseEvent(args);
            return args.Handled;
        }

        public void Click(Control target) => Click(target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), _window)!.Value);

        public void Click(Point point)
        {
            _window.MouseDown(point, MouseButton.Left);
            _window.MouseUp(point, MouseButton.Left);
            Layout();
        }

        public void TouchDrag(Point start, Point end)
        {
            using var finger = _window.TouchBegin(start);
            _window.TouchMove(finger, end);
            _window.TouchEnd(finger, end);
            Layout();
        }

        public void Drag(Point start, Point end)
        {
            _window.MouseDown(start, MouseButton.Left);
            _window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            _window.MouseUp(end, MouseButton.Left);
            Layout();
        }

        public void Dispose()
        {
            _window.Close();
            VelaMotionOptions.ReducedMotion = _previous;
        }
    }
}
