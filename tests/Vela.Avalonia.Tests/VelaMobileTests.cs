using Avalonia;
using Avalonia.Controls;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Primitives;
using Xunit;

namespace Vela.Avalonia.Tests;

public class VelaMobileTests
{
    [Fact]
    public void MobileTheme_LoadsIndependentlyOfGlassAndSkia()
    {
        var theme = new VelaMobileTheme();
        var resources = theme.Resources;
        foreach (var type in new[]
        {
            typeof(VelaSafeArea), typeof(VelaBottomTabBar), typeof(VelaBottomTabItem), typeof(VelaNavigationBar),
            typeof(VelaNavigationStack), typeof(VelaBottomSheetHost), typeof(VelaActionSheet),
            typeof(VelaExpandableSheet), typeof(VelaPullToRefresh), typeof(VelaSwipeActionItem),
        })
            Assert.True(resources.TryGetResource(type, null, out _), type.Name);

        Assert.True(resources.TryGetResource("VelaMobileSheetRadius", null, out var radius));
        Assert.Equal(new CornerRadius(24, 24, 0, 0), radius);
        Assert.DoesNotContain(typeof(VelaMobileTheme).Assembly.GetReferencedAssemblies(),
            name => name.Name is "Avalonia.Skia" or "SkiaSharp" or "Vela.Avalonia.Glass");
    }

    [Theory]
    [InlineData("VelaMobileTouchTargetMin", 44)]
    [InlineData("VelaMobileTabBarHeight", 60)]
    [InlineData("VelaMobileNavBarHeight", 44)]
    [InlineData("VelaMobileMiniSheetHeight", 64)]
    [InlineData("VelaMobileSheetHandleWidth", 36)]
    [InlineData("VelaMobileSheetHandleHeight", 4)]
    public void MobileTheme_ContainsSizingTokens(string key, double expected)
    {
        Assert.True(new VelaMobileTheme().Resources.TryGetResource(key, null, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SafeArea_FiltersEdgesAndAvoidsDoubleCountingTheKeyboard()
    {
        var area = new VelaSafeArea { AvoidKeyboard = true };
        VelaSafeArea.SetSimulatedInsets(area, new Thickness(6, 30, 7, 20));
        VelaSafeArea.SetSimulatedKeyboardHeight(area, 10);
        Assert.Equal(new Thickness(6, 30, 7, 20), area.Padding);
        area.Edges = VelaSafeAreaEdges.Vertical;
        VelaSafeArea.SetSimulatedKeyboardHeight(area, 200);
        Assert.Equal(new Thickness(0, 30, 0, 200), area.Padding);
        area.Edges = VelaSafeAreaEdges.Horizontal;
        Assert.Equal(new Thickness(6, 0, 7, 0), area.Padding);
        area.Edges = VelaSafeAreaEdges.None;
        Assert.Equal(default, area.Padding);
    }

    [Fact]
    public void TabBar_KeepsSelectionByIdentityWhenItemsMove()
    {
        var bar = new VelaBottomTabBar { SelectedIndex = 1 };
        var first = new VelaBottomTabItem { Header = "Home" };
        var second = new VelaBottomTabItem { Header = "Library" };
        bar.Items.Add(first);
        bar.Items.Add(second);
        Assert.Same(second, bar.SelectedItem);
        bar.Items.Move(1, 0);
        Assert.Equal(0, bar.SelectedIndex);
        Assert.True(second.IsSelected);
        bar.SelectedItem = first;
        Assert.Equal(1, bar.SelectedIndex);
        bar.Items.Remove(first);
        Assert.False(first.IsSelected);
        Assert.Same(second, bar.SelectedItem);
        bar.HideProgress = -1;
        Assert.Equal(0, bar.HideProgress);
        bar.HideProgress = 2;
        Assert.Equal(1, bar.HideProgress);
    }

    [Fact]
    public void TabBar_ResolvesAnItemSuppliedBeforeItsCollection()
    {
        var item = new VelaBottomTabItem();
        var bar = new VelaBottomTabBar { SelectedItem = item, Items = { new VelaBottomTabItem(), item } };
        Assert.Same(item, bar.SelectedItem);
        Assert.Equal(1, bar.SelectedIndex);
        Assert.True(item.IsSelected);
    }

    [Fact]
    public void ReleaseVelocity_FiltersJitterClampsFlicksAndExpiresAfterHolding()
    {
        var velocity = new MobileVelocity();
        velocity.Reset(100);
        velocity.Sample(16, 116);
        Assert.Equal(1000, velocity.Release(116));
        velocity.Sample(15, 120);
        Assert.InRange(velocity.Release(120), 800, 900);
        velocity.Sample(200, 120);
        Assert.InRange(velocity.Release(120), 800, 900);
        Assert.Equal(0, velocity.Release(220));
        velocity.Reset(300);
        velocity.Sample(-150, 301);
        Assert.Equal(-4000, velocity.Release(301));
    }

    [Fact]
    public void ScrollTracker_UsesExcursionsRatherThanIndividualSamples()
    {
        var tracker = new VelaMobileScrollTracker();
        foreach (var offset in new[] { 0, 30, 28, 45, 46 })
        {
            tracker.Update(offset);
            Assert.False(tracker.IsMinimized);
        }
        tracker.Update(52);
        Assert.True(tracker.IsMinimized);
        Assert.Equal(VelaMobileScrollDirection.Down, tracker.ScrollDirection);
        foreach (var offset in new[] { 70, 67, 68, 53 })
        {
            tracker.Update(offset);
            Assert.True(tracker.IsMinimized);
        }
        tracker.Update(50);
        Assert.False(tracker.IsMinimized);
        Assert.Equal(VelaMobileScrollDirection.Up, tracker.ScrollDirection);
        tracker.Update(80);
        Assert.False(tracker.IsMinimized);
        tracker.Update(85);
        Assert.True(tracker.IsMinimized);
        tracker.Update(-2);
        Assert.Equal(0, tracker.ScrollOffset);
        Assert.False(tracker.IsMinimized);
    }

    [Fact]
    public void ScrollTracker_IgnoresSubpixelReversalsAndPublishesContinuousOffset()
    {
        var tracker = new VelaMobileScrollTracker();
        tracker.Update(0.2);
        Assert.Equal(0.2, tracker.ScrollOffset);
        Assert.Equal(VelaMobileScrollDirection.None, tracker.ScrollDirection);
        tracker.Update(0);
        Assert.Equal(0, tracker.ScrollOffset);
        Assert.Equal(VelaMobileScrollDirection.None, tracker.ScrollDirection);

        tracker.Update(20);
        tracker.Update(19.75);
        Assert.Equal(19.75, tracker.ScrollOffset);
        Assert.Equal(VelaMobileScrollDirection.Down, tracker.ScrollDirection);
        tracker.Update(19.5);
        Assert.Equal(19.5, tracker.ScrollOffset);
        Assert.Equal(VelaMobileScrollDirection.Up, tracker.ScrollDirection);
        tracker.Update(0.3);
        Assert.Equal(0.3, tracker.ScrollOffset);
        tracker.Update(0);
        Assert.Equal(0, tracker.ScrollOffset);
    }

    [Fact]
    public void MobileChrome_EnablesOpticalRefractionForGlassAndScrubLensesByDefault()
    {
        var glass = new VelaLiquidGlass();
        var lens = Assert.IsType<VelaLiquidGlassLens>(VelaGlassSurfaceProvider.Instance.CreateLens(new VelaLensRequest()));
        Assert.True(glass.EnableRefraction);
        Assert.True(glass.Refraction > 0 && glass.Dispersion > 0);
        Assert.True(lens.EnableRefraction);
        Assert.True(lens.Refraction > 0 && lens.Dispersion > 0);
    }

    [Fact]
    public void FloatingChrome_ResolvesOffTreeAndKeepsDockedDefaults()
    {
        var tabs = new VelaBottomTabBar { IsMinimized = true };
        Assert.Equal(0, tabs.MinimizeProgress);
        tabs.Variant = VelaBottomTabBarVariant.Floating;
        Assert.Equal(1, tabs.MinimizeProgress);
        tabs.IsMinimized = false;
        Assert.Equal(0, tabs.MinimizeProgress);
        var sheet = new VelaExpandableSheet();
        Assert.False(sheet.IsFloatingCollapsed);
        Assert.Equal(0, sheet.CollapsedHorizontalMargin);
        Assert.Equal(new CornerRadius(24), sheet.CollapsedCornerRadius);
        Assert.Equal(default, sheet.ExpandedCornerRadius);
        Assert.Equal(76, sheet.MinimizedLeadingOffset);
        Assert.Equal(0, sheet.MinimizedTrailingOffset);
        Assert.Equal(12, sheet.MinimizedBottomOffset);
        sheet.MinimizeProgress = 2;
        Assert.Equal(1, sheet.MinimizeProgress);
        sheet.MinimizeProgress = -1;
        Assert.Equal(0, sheet.MinimizeProgress);
    }

    [Fact]
    public void LargeTitle_MapsScrollOffsetToClampedProgress()
    {
        var bar = new VelaNavigationBar { DisplayMode = VelaNavigationBarDisplayMode.LargeTitle };
        Assert.Equal(0, bar.CollapseProgress);
        bar.ScrollOffset = 24;
        Assert.Equal(0.5, bar.CollapseProgress);
        bar.ScrollOffset = 24.01;
        Assert.Equal(0.5, bar.CollapseProgress);
        bar.ScrollOffset = 47.99;
        Assert.True(bar.CollapseProgress < 1);
        bar.ScrollOffset = 48;
        Assert.Equal(1, bar.CollapseProgress);
        bar.ScrollOffset = 24;
        bar.CollapseDistance = 12;
        Assert.Equal(1, bar.CollapseProgress);
        bar.ScrollOffset = -42;
        Assert.Equal(0, bar.CollapseProgress);
        bar.DisplayMode = VelaNavigationBarDisplayMode.Inline;
        Assert.Equal(1, bar.CollapseProgress);
    }

    [Fact]
    public void Stack_ReportsDepthAndRestoresRootWithoutIntermediateActivations()
    {
        var root = new Page();
        var middle = new Page();
        var stack = new VelaNavigationStack { RootContent = root };
        Assert.False(stack.Pop());
        Assert.Equal(1, stack.Depth);
        Assert.Equal(0, stack.DetailProgress);
        stack.Push(middle);
        Assert.Equal(1, stack.DetailProgress);
        stack.Push("detail");
        Assert.Equal(3, stack.Depth);
        Assert.Equal(1, stack.DetailProgress);
        Assert.True(stack.PopToRoot());
        Assert.Equal(0, stack.DetailProgress);
        Assert.Same(root, stack.CurrentContent);
        Assert.Equal(2, root.Entered);
        Assert.Equal(1, middle.Entered);
        Assert.Equal(1, middle.Left);
        Assert.False(stack.CanGoBack);
        stack.RootContent = null;
        Assert.Null(stack.CurrentContent);
        Assert.Equal(0, stack.Depth);
        Assert.Equal(0, stack.DetailProgress);
    }

    [Fact]
    public void DetailProgress_OnlyChangesWhenCrossingTheRootOffTree()
    {
        var stack = new VelaNavigationStack();
        var changes = new List<double>();
        stack.PropertyChanged += (_, e) =>
        {
            if (e.Property == VelaNavigationStack.DetailProgressProperty)
                changes.Add(stack.DetailProgress);
        };
        stack.Push("root");
        stack.Push("album");
        stack.Push("track");
        Assert.True(stack.Pop());
        Assert.Equal(1, stack.DetailProgress);
        Assert.True(stack.Pop());
        Assert.Equal(0, stack.DetailProgress);
        Assert.Equal([1d, 0d], changes);
    }

    [Theory]
    [InlineData(0.1, 800, true)]
    [InlineData(0.8, -800, false)]
    [InlineData(0.39, 0, false)]
    [InlineData(0.4, 0, true)]
    public void EdgeSwipe_UsesVelocityAndProgress(double progress, double velocity, bool commit)
        => Assert.Equal(commit, VelaNavigationStack.ShouldPop(progress, velocity));

    [Fact]
    public void SheetDetents_ResolveAgainstViewportAndRejectInvalidFractions()
    {
        Assert.Equal(240, VelaSheetDetent.Auto.Resolve(640, 240));
        Assert.Equal(640, VelaSheetDetent.Auto.Resolve(640, 900));
        Assert.Equal(320, VelaSheetDetent.Fraction(0.5).Resolve(640, 240));
        Assert.Equal(640, VelaSheetDetent.Fraction(1).Resolve(640, 240));
        foreach (var invalid in new[] { 0, -1, 1.1, double.NaN, double.PositiveInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() => VelaSheetDetent.Fraction(invalid));

        var host = new VelaBottomSheetHost();
        Assert.Throws<ArgumentException>(() => host.Show(new Border(), new VelaBottomSheetOptions { Detents = [] }));
        Assert.False(host.IsSheetOpen);
    }

    [Fact]
    public void ExpandableSheet_UpdatesOffTreeAndHonorsMobileDefaults()
    {
        var sheet = new VelaExpandableSheet();
        Assert.Equal(64, sheet.CollapsedHeight);
        Assert.True(sheet.IsSheetVisible);
        sheet.Expand();
        Assert.Equal(1, sheet.ExpansionProgress);
        sheet.Toggle();
        Assert.Equal(0, sheet.ExpansionProgress);
        Assert.Equal(72, new VelaPullToRefresh().RefreshThreshold);
    }

    private sealed class Page : IVelaNavigationAware
    {
        public int Entered { get; private set; }
        public int Left { get; private set; }
        public void OnNavigatedTo() => Entered++;
        public void OnNavigatedFrom() => Left++;
    }
}
