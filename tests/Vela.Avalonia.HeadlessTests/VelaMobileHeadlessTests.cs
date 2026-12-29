using System.Runtime.InteropServices;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Gallery.Views;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaMobileHeadlessTests
{
    [AvaloniaFact]
    public void Spring_InjectsReleaseVelocityAndRetainsMomentumWhenRetargeted()
    {
        var owner = new Border();
        using var preview = new Preview(owner, reducedMotion: false);
        var spring = new MobileSpring(owner, _ => { });
        spring.Jump(0.25);
        spring.Animate(1, 2.5);
        Assert.Equal(2.5, spring.Velocity);
        preview.Layout();
        Assert.True(spring.Value > 0.25);
        var velocity = spring.Velocity;
        Assert.True(velocity > 0);
        spring.Animate(0);
        Assert.Equal(velocity, spring.Velocity);
        spring.Jump(0);
        Assert.Equal(0, spring.Velocity);
    }

    [AvaloniaFact]
    public void ScrollChrome_DiscoversListViewerAndStopsTrackingOnDetach()
    {
        var host = new Grid();
        var list = new ListBox { ItemsSource = Enumerable.Range(0, 100).ToArray() };
        VelaMobileChrome.SetTrackScroll(list, true);
        host.Children.Add(list);
        using var preview = new Preview(host);
        var viewer = list.FindDescendantOfType<ScrollViewer>()!;
        viewer.Offset = new Vector(0, 100);
        preview.Layout();
        Assert.True(VelaMobileChrome.GetIsMinimized(list));
        Assert.Equal(viewer.Offset.Y, VelaMobileChrome.GetScrollOffset(list));
        viewer.Offset = new Vector(0, 93);
        Assert.True(VelaMobileChrome.GetIsMinimized(list));
        Assert.Equal(VelaMobileScrollDirection.Up, VelaMobileChrome.GetScrollDirection(list));
        viewer.Offset = new Vector(0, 60);
        Assert.False(VelaMobileChrome.GetIsMinimized(list));
        host.Children.Remove(list);
        viewer.Offset = default;
        Assert.Equal(60, VelaMobileChrome.GetScrollOffset(list));
        host.Children.Add(list);
        preview.Layout();
        Assert.Equal(viewer.Offset.Y, VelaMobileChrome.GetScrollOffset(list));
        VelaMobileChrome.SetTrackScroll(list, false);
        viewer.Offset = new Vector(0, 110);
        Assert.Equal(0, VelaMobileChrome.GetScrollOffset(list));
    }

    [AvaloniaFact]
    public void ScrollChrome_ReportsSubpixelOffsetsOnlyInTheTrackedWindow()
    {
        var viewer = new ScrollViewer { Content = new Border { Height = 1500 } };
        VelaMobileChrome.SetTrackScroll(viewer, true);
        using var first = new Preview(viewer);
        var other = new Grid();
        using var second = new Preview(other);
        var state = VelaGlassInteractionState.For(TopLevel.GetTopLevel(viewer)!);
        var otherState = VelaGlassInteractionState.For(TopLevel.GetTopLevel(other)!);
        state.SuspendRefractionOnScroll = true;
        viewer.Offset = new Vector(0, 0.25);
        Assert.Equal(0.25, VelaMobileChrome.GetScrollOffset(viewer));
        Assert.Equal(VelaMobileScrollDirection.None, VelaMobileChrome.GetScrollDirection(viewer));
        Assert.True(state.IsRefractionSuspended);
        Assert.False(otherState.IsScrolling);
        Assert.False(otherState.SuspendRefractionOnScroll);
        state.SuspendRefractionOnScroll = false;
        Assert.False(state.IsRefractionSuspended);
        Assert.True(state.IsScrolling);
    }

    [AvaloniaFact]
    public async Task ScrollChrome_OptOutCancelsIdleNotificationsButPreservesRecentScrollActivity()
    {
        var viewer = new ScrollViewer { Content = new Border { Height = 1500 } };
        VelaMobileChrome.SetTrackScroll(viewer, true);
        using var preview = new Preview(viewer);
        var state = VelaGlassInteractionState.For(TopLevel.GetTopLevel(viewer)!);
        var changes = new List<bool>();
        state.Changed += (_, _) => changes.Add(state.IsRefractionSuspended);

        viewer.Offset = new Vector(0, 1);
        Assert.True(state.IsScrolling);
        Assert.Empty(changes);
        state.SuspendRefractionOnScroll = true;
        Assert.True(state.IsRefractionSuspended);
        state.SuspendRefractionOnScroll = false;
        Assert.True(state.IsScrolling);
        viewer.Offset = new Vector(0, 100);
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.False(state.IsScrolling);
        Assert.Equal([true, false], changes);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ScrollChrome_KeepsFullRefractionAcrossScrollAndIdleUnlessSuspensionIsEnabled(bool isMobile)
    {
        const int width = 160, height = 64;
        var viewer = new ScrollViewer { Content = new Border { Height = 1500 } };
        VelaMobileChrome.SetTrackScroll(viewer, true);
        var surface = new Border
        {
            Width = width, Height = height,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        // Simulate the platform blur setting used by mobile chrome with the real glass provider.
        MobileChrome.ApplySurface(surface, VelaSurfaceMaterial.LiquidGlass, new CornerRadius(24), reduceBlur: isMobile);
        var glass = Assert.IsType<VelaLiquidGlass>(surface.Child);
        // Hold the pattern fixed above the tracked viewer so only an optical change can alter the pixels.
        var content = new Grid
        {
            Children =
            {
                viewer,
                new Border { Height = height, VerticalAlignment = VerticalAlignment.Top, Background = Brushes.White },
                new Border { Height = 6, VerticalAlignment = VerticalAlignment.Top, Background = Brushes.Black },
                surface,
            },
        };
        using var preview = new Preview(content);
        var window = Assert.IsType<Window>(TopLevel.GetTopLevel(viewer));
        var state = VelaGlassInteractionState.For(window);
        var backdrop = Part<Border>(glass, "PART_BackdropHost");
        var blur = Assert.IsType<BlurEffect>(backdrop.BackdropEffect);
        Assert.Equal(isMobile ? 6 : 14, blur.Radius);
        Assert.False(state.IsScrolling);
        Assert.False(state.SuspendRefractionOnScroll);
        var changes = new List<bool>();
        state.Changed += (_, _) => changes.Add(state.IsRefractionSuspended);
        var refracted = ReadLens();
        glass.EnableRefraction = false;
        var flat = ReadLens();
        Assert.NotEqual(flat, refracted);
        // The lens bends white into the black stripe several pixels below the specular lip.
        Assert.True(Green(refracted, 3) > Green(flat, 3) + 20);
        glass.EnableRefraction = true;
        Assert.Equal(refracted, ReadLens());
        foreach (var offset in new[] { 0.25, 0.5, 120, 300 })
        {
            viewer.Offset = new Vector(0, offset);
            Assert.True(state.IsScrolling);
            Assert.False(state.IsRefractionSuspended);
            Assert.Equal(refracted, ReadLens());
        }
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.False(state.IsScrolling);
        Assert.Empty(changes);
        Assert.Equal(refracted, ReadLens());

        state.SuspendRefractionOnScroll = true;
        Assert.False(state.IsRefractionSuspended);
        Assert.Equal(refracted, ReadLens());
        viewer.Offset = new Vector(0, 24);
        Assert.True(state.IsRefractionSuspended);
        var rimOnly = ReadLens();
        Assert.True(Green(refracted, 3) > Green(rimOnly, 3) + 20);
        Assert.True(Green(rimOnly, 0) > Green(flat, 0));
        Assert.Same(blur, backdrop.BackdropEffect);
        Assert.NotNull(backdrop.BackdropEffectCache);

        var idle = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        state.Changed += (_, _) =>
        {
            if (!state.IsScrolling)
                idle.TrySetResult(Environment.TickCount64);
        };
        var lastOffsetAt = Environment.TickCount64;
        viewer.Offset = new Vector(0, 36);
        Assert.Equal(rimOnly, ReadLens());
        var idleAt = await idle.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        Assert.True(idleAt - lastOffsetAt >= 140);
        Assert.False(state.IsRefractionSuspended);
        Assert.Equal(refracted, ReadLens());

        static int Green(int[] lens, int y) => (lens[y * width + width / 2] >> 8) & 255;

        int[] ReadLens()
        {
            using var frame = window.CaptureRenderedFrame()!;
            using var pixels = frame.Lock();
            var lens = new int[width * height];
            for (var y = 0; y < height; y++)
                Marshal.Copy(pixels.Address + pixels.RowBytes * y, lens, y * width, width);
            return lens;
        }
    }

    [AvaloniaFact]
    public void LargeTitle_SharesRootRowWithTrailingActionWithoutReflowOnScroll()
    {
        var command = new TestCommand();
        var action = new Button { Width = 44, Height = 44, Command = command };
        var bar = new CountingNavigationBar
        {
            Title = "A long library title that must be trimmed", DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            TrailingContent = action, UseGlassChrome = true, SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
        };
        VelaSafeArea.SetSimulatedInsets(bar, new Thickness(0, 20, 0, 0));
        using var preview = new Preview(bar);
        var large = Part<Border>(bar, "PART_LargeTitle");
        var inline = Part<StackPanel>(bar, "PART_InlineTitle");
        var surface = Part<Border>(bar, "PART_Surface");
        var offset = Assert.IsType<TranslateTransform>(large.RenderTransform);
        Assert.False(bar.CollapseLayoutHeight);
        Assert.Equal(68, bar.Bounds.Height);
        Assert.Equal(48, large.Bounds.Height);
        Assert.Equal(16, large.Child!.TranslatePoint(default, bar)!.Value.X);
        Assert.Equal(44, action.Bounds.Height);
        var centerY = action.TranslatePoint(new Rect(action.Bounds.Size).Center, bar)!.Value.Y;
        Assert.Equal(44, centerY);
        Assert.Equal(centerY, large.TranslatePoint(new Rect(large.Bounds.Size).Center, bar)!.Value.Y);
        Assert.Equal(bar.Bounds.Width - action.Bounds.Width - 12, large.Bounds.Width);
        action.Content = "切换模式";
        action.Width = 116;
        preview.Layout();
        Assert.Equal(bar.Bounds.Width - action.Bounds.Width - 12, large.Bounds.Width);
        Assert.True(large.TranslatePoint(new Point(large.Bounds.Width, 0), bar)!.Value.X <
                    action.TranslatePoint(default, bar)!.Value.X);
        preview.Click(action);
        Assert.Equal(1, command.Calls);

        var layout = (bar.Measures, bar.Arranges);
        foreach (var p in new[] { 0, 0.25, 0.5, 0.75, 1, 0 })
        {
            bar.ScrollOffset = bar.CollapseDistance * p;
            preview.Layout();
            Assert.Equal(p, bar.CollapseProgress);
            Assert.Equal(68, bar.Bounds.Height);
            Assert.Equal(layout, (bar.Measures, bar.Arranges));
            Assert.Equal(-48 * (1 - large.Opacity), offset.Y, 5);
            Assert.Equal(p > 0.25, surface.IsVisible);
            if (surface.IsVisible)
                Assert.Equal(bar.Bounds.Size, surface.Bounds.Size);
            if (p is 0 or 1)
                Assert.Equal((1 - p, p, p), (large.Opacity, inline.Opacity, surface.Opacity));
        }
    }

    [AvaloniaFact]
    public void LargeTitle_MovesBelowBackOrLeadingContentAndReturnsToPrimaryRow()
    {
        var bar = new VelaNavigationBar
        {
            Title = "Library", DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            TrailingContent = new Button { Width = 100, Height = 44 },
        };
        using var preview = new Preview(bar);
        var large = Part<Border>(bar, "PART_LargeTitle");
        var width = large.Bounds.Width;
        bar.ShowBackButton = true;
        preview.Layout();
        AssertStacked(Part<Button>(bar, "PART_Back"));
        bar.ShowBackButton = false;
        preview.Layout();
        Assert.Equal(48, bar.Bounds.Height);
        Assert.Equal(width, large.Bounds.Width);
        var leading = new Button { Width = 80, Height = 44 };
        bar.LeadingContent = leading;
        preview.Layout();
        AssertStacked(leading);
        bar.LeadingContent = null;
        preview.Layout();
        Assert.Equal(48, bar.Bounds.Height);
        Assert.Equal(width, large.Bounds.Width);
        bar.DisplayMode = VelaNavigationBarDisplayMode.Inline;
        preview.Layout();
        Assert.Equal(44, bar.Bounds.Height);
        Assert.False(large.IsVisible);

        void AssertStacked(Button action)
        {
            Assert.Equal(84, bar.Bounds.Height);
            Assert.Equal(40, large.Bounds.Height);
            Assert.Equal(bar.Bounds.Width, large.Bounds.Width);
            Assert.Equal(44, action.Bounds.Height);
            Assert.Equal(action.TranslatePoint(new Point(0, action.Bounds.Height), bar)!.Value.Y,
                large.TranslatePoint(default, bar)!.Value.Y);
        }
    }

    [AvaloniaFact]
    public void LargeTitle_OverlaysContentWithoutRemeasuringOrArrangingTheHeader()
    {
        var bar = new CountingNavigationBar
        {
            Title = "Library", DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass, UseGlassChrome = true, ShowBackButton = true,
            LeadingContent = new Button(), TrailingContent = new Button(),
        };
        VelaSafeArea.SetSimulatedInsets(bar, new Thickness(0, 20, 0, 0));
        using var preview = new Preview(bar);
        var large = Part<Border>(bar, "PART_LargeTitle");
        var offset = Assert.IsType<TranslateTransform>(large.RenderTransform);
        var inline = Part<StackPanel>(bar, "PART_InlineTitle");
        var surface = Part<Border>(bar, "PART_Surface");
        Assert.False(surface.IsVisible);
        var glass = Assert.IsType<VelaLiquidGlass>(surface.Child);
        Assert.False(glass.IsEffectivelyVisible);
        Assert.False(bar.CollapseLayoutHeight);
        Assert.Equal(104, bar.Bounds.Height);
        foreach (var name in new[] { "PART_BackGlass", "PART_LeadingGlass", "PART_TrailingGlass" })
        {
            var action = Part<Border>(bar, name);
            Assert.True(action.IsVisible);
            Assert.NotNull(action.Background);
            Assert.NotNull(action.BorderBrush);
            Assert.Null(action.BackdropEffect);
            Assert.Null(action.Child);
        }

        var layout = (bar.Measures, bar.Arranges);
        foreach (var y in new[] { 0.48, 12, 12.01, 24, 47, 48, 100, 200, 0 })
        {
            bar.ScrollOffset = y;
            preview.Layout();
            var p = Math.Min(1, y / 48);
            Assert.Equal(104, bar.Bounds.Height);
            Assert.Equal(40, large.Bounds.Height);
            Assert.Equal(-40 * (1 - large.Opacity), offset.Y, 5);
            Assert.Equal(6 * (1 - inline.Opacity), Assert.IsType<TranslateTransform>(inline.RenderTransform).Y, 5);
            Assert.Equal(p > 0.25, surface.IsVisible);
            Assert.Same(glass, surface.Child);
            Assert.True(glass.EnableRefraction);
            if (surface.IsVisible)
                Assert.Equal(64, surface.Bounds.Height);
            Assert.Equal(layout, (bar.Measures, bar.Arranges));
        }

        bar.ScrollOffset = 100;
        bar.DisplayMode = VelaNavigationBarDisplayMode.Inline;
        preview.Layout();
        Assert.Equal(64, bar.Bounds.Height);
        Assert.Equal(64, surface.Bounds.Height);
        Assert.False(large.IsVisible);
    }

    [AvaloniaFact]
    public void LargeTitle_EasesEachPhaseWithoutOverlappingAtMidpoint()
    {
        var bar = new VelaNavigationBar { DisplayMode = VelaNavigationBarDisplayMode.LargeTitle, CollapseDistance = 100 };
        using var preview = new Preview(bar);
        var large = Part<Border>(bar, "PART_LargeTitle");
        var inline = Part<StackPanel>(bar, "PART_InlineTitle");
        var surface = Part<Border>(bar, "PART_Surface");
        var settle = Assert.IsType<TranslateTransform>(inline.RenderTransform);
        Assert.Equal((1d, 0d, 0d, 6d), (large.Opacity, inline.Opacity, surface.Opacity, settle.Y));
        bar.ScrollOffset = 25;
        Assert.Equal(0, surface.Opacity);
        bar.ScrollOffset = 32.5;
        Assert.Equal(0.5, large.Opacity, 6);
        bar.ScrollOffset = 50;
        Assert.InRange(large.Opacity, 0.13, 0.14);
        Assert.Equal(0, inline.Opacity);
        bar.ScrollOffset = 55;
        Assert.Equal(0, inline.Opacity);
        bar.ScrollOffset = 57.5;
        Assert.Equal(0.5, surface.Opacity, 6);
        bar.ScrollOffset = 65;
        Assert.Equal(0, large.Opacity);
        bar.ScrollOffset = 77.5;
        Assert.Equal(0.5, inline.Opacity, 6);
        Assert.Equal(3, settle.Y, 6);
        bar.ScrollOffset = 90;
        Assert.Equal(1, surface.Opacity);
        bar.ScrollOffset = 100;
        Assert.Equal((0d, 1d, 1d, 0d), (large.Opacity, inline.Opacity, surface.Opacity, settle.Y));
    }

    [AvaloniaTheory]
    [InlineData(false, 48, 46)]
    [InlineData(true, 84, 64)]
    public void LargeTitle_TradesHeightAndOpacityWithInlineChrome(bool showBack, double expanded, double halfway)
    {
        var bar = new VelaNavigationBar
        {
            Title = "Library", DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            CollapseLayoutHeight = true, ShowBackButton = showBack, UseGlassChrome = true, TrailingContent = new Button { Width = 44 },
        };
        using var preview = new Preview(bar);
        var large = Part<Border>(bar, "PART_LargeTitle");
        var inline = Part<StackPanel>(bar, "PART_InlineTitle");
        Assert.Equal(expanded, bar.Bounds.Height);
        Assert.Equal(0, inline.Opacity);
        Assert.False(Part<Border>(bar, "PART_Surface").IsVisible);
        bar.ScrollOffset = 24;
        preview.Layout();
        Assert.Equal(halfway, bar.Bounds.Height);
        Assert.InRange(large.Opacity, 0.13, 0.14);
        Assert.Equal(0, inline.Opacity);
        Assert.InRange(Part<Border>(bar, "PART_Surface").Opacity, 0.32, 0.34);
        bar.ScrollOffset = 100;
        preview.Layout();
        Assert.False(large.IsVisible);
        Assert.Equal(44, bar.Bounds.Height);
        Assert.Equal(1, inline.Opacity);
    }

    [AvaloniaFact]
    public void LiquidGlass_ReplaysTheLensAgainstTheCurrentBackdrop()
    {
        var backdrop = new Border { Background = Brushes.White };
        var lens = new VelaLiquidGlassLens { CornerRadius = new CornerRadius(12, 24, 18, 22) };
        var content = new Grid
        {
            Width = 160, Height = 64,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Children =
            {
                backdrop,
                new Border { Height = 6, VerticalAlignment = VerticalAlignment.Top, Background = Brushes.Black },
                lens,
            }
        };
        using var preview = new Preview(content);
        var window = Assert.IsType<Window>(TopLevel.GetTopLevel(lens));
        var white = ReadBezel();
        backdrop.Background = Brushes.Red;
        var red = ReadBezel();
        Assert.NotEqual(white, red);
        backdrop.Background = Brushes.White;
        Assert.Equal(white, ReadBezel());

        // A new draw operation must also pick up changes to the geometry and optics.
        lens.Width = 64;
        Assert.NotEqual(white, ReadBezel());
        lens.Width = 160;
        Assert.Equal(white, ReadBezel());
        lens.Refraction = 0;
        lens.Dispersion = 0;
        Assert.NotEqual(white, ReadBezel());

        int ReadBezel()
        {
            using var frame = window.CaptureRenderedFrame()!;
            using var pixels = frame.Lock();
            // This row is black in the source. Refraction bends the colored area into it.
            return Marshal.ReadInt32(pixels.Address + pixels.RowBytes * 3 + 40 * 4);
        }
    }

    [AvaloniaFact]
    public void LiquidGlass_SkipsHiddenLensesAndReleasesTransparentBackdropCaches()
    {
        var glass = new VelaLiquidGlass();
        using var preview = new Preview(glass);
        var host = Part<Border>(glass, "PART_BackdropHost");
        var lens = Assert.IsType<VelaLiquidGlassLens>(host.Child);
        Assert.True(lens.Bounds.Width > 1 && lens.Bounds.Height > 1);
        Assert.NotNull(host.BackdropEffectCache);
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            lens.Opacity = 0;
            lens.Render(context);
            lens.Opacity = 0.01;
            lens.Render(context);
            lens.Opacity = 1;
            glass.IsVisible = false;
            Assert.False(lens.IsEffectivelyVisible);
            lens.Render(context);
        }
        Assert.Empty(group.Children);
        Assert.Null(host.BackdropEffectCache);
        glass.IsVisible = true;
        Assert.NotNull(host.BackdropEffect);
        glass.Opacity = 0.01;
        Assert.Null(host.BackdropEffect);
        Assert.Null(host.BackdropEffectCache);
        Assert.False(lens.IsEffectivelyVisible);
        glass.Opacity = 0.5;
        preview.Layout();
        Assert.True(lens.IsEffectivelyVisible);
        Assert.NotNull(host.BackdropEffectCache);
        Assert.Equal(glass.BlurRadius, Assert.IsType<BlurEffect>(host.BackdropEffect).Radius);
    }

    [AvaloniaFact]
    public void MobileBlur_CapsFrostedFallbackAndKeepsGlassTintAndBezel()
    {
        var surface = new Border();
        MobileChrome.ApplySurface(surface, VelaSurfaceMaterial.Frosted, reduceBlur: true);
        var frost = Assert.IsType<Border>(Assert.IsType<Border>(surface.Child).Child);
        Assert.Equal(6, Assert.IsType<BlurEffect>(frost.BackdropEffect).Radius);
        MobileChrome.ApplySurface(surface, VelaSurfaceMaterial.LiquidGlass, reduceBlur: true);
        var glass = Assert.IsType<VelaLiquidGlass>(surface.Child);
        Assert.Equal(6, glass.BlurRadius);
        using var preview = new Preview(surface);
        Assert.NotNull(glass.GlassTint);
        var backdrop = Part<Border>(glass, "PART_BackdropHost");
        Assert.Equal(6, Assert.IsType<BlurEffect>(backdrop.BackdropEffect).Radius);
        Assert.True(Assert.IsType<VelaLiquidGlassLens>(backdrop.Child).Specular > 0);
    }

    [AvaloniaFact]
    public void FloatingTabs_ScrubUnderFingerMinimizeAndReopenBesideAnIndependentOrb()
    {
        var clicks = 0;
        var action = new Button { Width = 56, Height = 56 };
        action.Click += (_, _) => clicks++;
        var tabs = new VelaBottomTabBar
        {
            Variant = VelaBottomTabBarVariant.Floating, SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
            TrailingOrbContent = action,
            Items = { new VelaBottomTabItem { Header = "A" }, new VelaBottomTabItem { Header = "B" },
                new VelaBottomTabItem { Header = "C", Icon = Geometry.Parse("M0 0L10 0L10 10Z") } },
        };
        using var preview = new Preview(tabs);
        var surface = Part<Border>(tabs, "PART_Surface");
        var glass = Assert.IsType<VelaLiquidGlass>(surface.Child);
        Assert.Equal(new CornerRadius(31), glass.CornerRadius);
        Assert.Equal(232, surface.Bounds.Width);
        var orb = Part<Grid>(tabs, "PART_TrailingOrb");
        Assert.Equal(new Size(56, 56), orb.Bounds.Size);
        Assert.IsType<VelaLiquidGlass>(Part<Border>(tabs, "PART_OrbSurface").Child);
        var indicator = Part<Border>(tabs, "PART_Indicator");
        var lens = Part<Border>(tabs, "PART_Lens");
        preview.TouchDrag(new Point(45, 555), new Point(186, 555), () =>
        {
            Assert.Equal(2, tabs.SelectedIndex);
            Assert.Equal(1.07, Assert.IsType<ScaleTransform>(lens.RenderTransform).ScaleX);
            Assert.Equal(174, Assert.IsType<TranslateTransform>(indicator.RenderTransform).X + indicator.Width / 2, 1);
            Assert.True(lens.Child!.IsVisible);
        });
        Assert.Same(tabs.Items[2], tabs.SelectedItem);
        Assert.Equal(1, Assert.IsType<ScaleTransform>(lens.RenderTransform).ScaleX);
        Assert.Equal(232 * 2.5 / 3, Assert.IsType<TranslateTransform>(indicator.RenderTransform).X + indicator.Width / 2, 1);
        tabs.IsMinimized = true;
        preview.Layout();
        Assert.Equal(1, tabs.MinimizeProgress);
        Assert.Equal(new Size(56, 56), surface.Bounds.Size);
        Assert.Same(glass, surface.Child);
        Assert.Equal(new CornerRadius(28), glass.CornerRadius);
        Assert.Equal(0, Part<Control>(tabs.Items[0], "PART_Item").Opacity);
        Assert.Equal(0, Part<Control>(tabs.Items[2], "PART_Label").Opacity);
        var icon = Part<PathIcon>(tabs.Items[2], "PART_Icon");
        var center = icon.TranslatePoint(new Point(10, 10), surface)!.Value;
        Assert.InRange(center.X, 27, 29);
        Assert.InRange(center.Y, 27, 29);
        preview.Click(action);
        Assert.Equal(1, clicks);
        Assert.True(tabs.IsMinimized);
        preview.Click(surface);
        Assert.False(tabs.IsMinimized);
        Assert.Equal(0, tabs.MinimizeProgress);
        Assert.Equal(2, tabs.SelectedIndex);
        tabs.IsTrailingOrbVisible = false;
        preview.Layout();
        Assert.False(orb.IsVisible);
        Assert.False(Part<Border>(tabs, "PART_OrbSurface").IsVisible);
        Assert.Equal(296, surface.Bounds.Width);
    }

    [AvaloniaFact]
    public void FloatingTabs_HideBothSurfacesAndApplyDeferredMinimizeOnReturn()
    {
        var tabs = new VelaBottomTabBar
        {
            Variant = VelaBottomTabBarVariant.Floating, SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
            TrailingOrbContent = new Button(), Items = { new VelaBottomTabItem() },
        };
        using var preview = new Preview(tabs);
        var root = Part<Grid>(tabs, "PART_Root");
        var surface = Part<Border>(tabs, "PART_Surface");
        var orb = Part<Border>(tabs, "PART_OrbSurface");
        var pill = Part<Grid>(tabs, "PART_Pill");
        var width = pill.Width;
        tabs.HideProgress = 1;
        tabs.IsMinimized = true;
        preview.Layout();
        Assert.False(root.IsVisible);
        Assert.False(surface.IsVisible);
        Assert.False(orb.IsVisible);
        Assert.False(surface.Child!.IsEffectivelyVisible);
        Assert.False(orb.Child!.IsEffectivelyVisible);
        Assert.Equal(width, pill.Width);
        tabs.HideProgress = 0;
        preview.Layout();
        Assert.True(root.IsVisible);
        Assert.True(surface.IsVisible);
        Assert.True(orb.IsVisible);
        Assert.Equal(56, pill.Width);
        Assert.Equal(56, pill.Height);
    }

    [AvaloniaFact]
    public void FloatingTabs_MinimizeProgressSpringsAndReverses()
    {
        var tabs = new VelaBottomTabBar { Variant = VelaBottomTabBarVariant.Floating, Items = { new VelaBottomTabItem() } };
        using var preview = new Preview(tabs, reducedMotion: false);
        tabs.IsMinimized = true;
        preview.Layout();
        Assert.InRange(tabs.MinimizeProgress, 0.00001, 0.99999);
        var width = Part<Grid>(tabs, "PART_Pill").Width;
        Assert.Equal(double.Lerp(296, 56, tabs.MinimizeProgress), width, 5);
        tabs.IsMinimized = false;
        VelaMotionOptions.ReducedMotion = true;
        preview.Layout();
        Assert.Equal(0, tabs.MinimizeProgress);
    }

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
    public void NavigationStack_StagesFirstLayoutAndReversesWithoutJumping()
    {
        var root = new VelaNavigationBar { Title = "Library" };
        var stack = new VelaNavigationStack { RootContent = root };
        var bar = new VelaNavigationBar { Title = "Track", ShowBackButton = true };
        var detail = new Grid { Children = { bar } };
        using var preview = new Preview(stack, reducedMotion: false);
        var front = Assert.IsType<TranslateTransform>(Part<Border>(stack, "PART_Front").RenderTransform);
        stack.Push(detail);
        Assert.True(stack.CanGoBack);
        Assert.Equal(0, stack.DetailProgress);
        Assert.Equal(320, front.X);
        stack.UpdateLayout();
        Assert.Equal(320, detail.Bounds.Width);
        Assert.Equal(0, stack.DetailProgress);
        var title = Part<StackPanel>(bar, "PART_InlineTitle");
        var glide = Assert.IsType<TranslateTransform>(title.RenderTransform);
        var back = Part<Button>(bar, "PART_Back");
        Assert.Equal((24d, 0d, 0d), (glide.X, title.Opacity, back.Opacity));

        preview.Layout();
        var progress = stack.DetailProgress;
        Assert.InRange(progress, 0.00001, 0.99999);
        Assert.Equal(320 * (1 - progress), front.X, 5);
        Assert.Equal(24 * (1 - progress), glide.X, 5);
        Assert.Equal(progress, title.Opacity, 5);
        Assert.Equal(progress, back.Opacity, 5);
        Assert.True(stack.Pop());
        Assert.Equal(progress, stack.DetailProgress);
        VelaMotionOptions.ReducedMotion = true;
        preview.Layout();
        Assert.Equal(0, stack.DetailProgress);
        Assert.Equal(1, Part<StackPanel>(root, "PART_InlineTitle").Opacity);

        stack.Push(detail);
        Assert.Equal(1, stack.DetailProgress);
        VelaMotionOptions.ReducedMotion = false;
        Assert.True(stack.Pop());
        Assert.False(stack.CanGoBack);
        Assert.Equal(1, stack.DetailProgress);
        preview.Layout();
        Assert.InRange(stack.DetailProgress, 0.00001, 0.99999);
        VelaMotionOptions.ReducedMotion = true;
        preview.Layout();
        Assert.Equal(0, stack.DetailProgress);
    }

    [AvaloniaFact]
    public void NavigationStack_PopBeforeLayoutCancelsPendingPush()
    {
        var root = new Border();
        var stack = new VelaNavigationStack { RootContent = root };
        using var preview = new Preview(stack, reducedMotion: false);
        stack.Push(new Border());
        Assert.True(stack.Pop());
        preview.Layout();
        Assert.Same(root, Part<Border>(stack, "PART_Front").Child);
        Assert.False(Part<Border>(stack, "PART_Under").IsVisible);
        Assert.Equal(0, stack.DetailProgress);
    }

    [AvaloniaTheory]
    [InlineData(false, 48)]
    [InlineData(true, 40)]
    public void NavigationStack_SwipeDrivesTabsAndComposesHeaderMotionWithCollapse(bool hasLeading, double titleHeight)
    {
        var root = new VelaNavigationBar
        {
            DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            LeadingContent = hasLeading ? new Button { Width = 44, Height = 44 } : null,
        };
        var stack = new VelaNavigationStack { RootContent = root };
        var tabs = new VelaBottomTabBar
        {
            [!VelaBottomTabBar.HideProgressProperty] = stack[!VelaNavigationStack.DetailProgressProperty],
        };
        using var preview = new Preview(new Grid { Children = { stack, tabs } });
        var detail = new VelaNavigationBar { ShowBackButton = true, UseGlassChrome = true };
        stack.Push(detail);
        stack.Push(new Border());
        preview.Layout();
        Assert.Equal(1, tabs.HideProgress);
        preview.TouchDrag(new Point(8, 200), new Point(168, 200), () =>
        {
            Assert.Equal(1, stack.DetailProgress);
            Assert.Equal(1, tabs.HideProgress);
        });
        Assert.Equal(2, stack.Depth);

        preview.TouchDrag(new Point(8, 200), new Point(88, 200), () =>
        {
            Assert.Equal(0.75, stack.DetailProgress);
            stack.IsSwipeBackEnabled = false;
        });
        Assert.Equal(2, stack.Depth);
        Assert.Equal(1, tabs.HideProgress);
        stack.IsSwipeBackEnabled = true;
        var title = Part<StackPanel>(detail, "PART_InlineTitle");
        var glide = Assert.IsType<TranslateTransform>(title.RenderTransform);
        preview.TouchDrag(new Point(8, 200), new Point(168, 200), () =>
        {
            Assert.Equal(0.5, stack.DetailProgress);
            Assert.Equal(0.5, tabs.HideProgress);
            Assert.Equal(0.5, title.Opacity);
            Assert.Equal(12, glide.X);
            Assert.Equal(0.5, Part<Button>(detail, "PART_Back").Opacity);
            Assert.Equal(0.5, Part<Border>(detail, "PART_BackGlass").Opacity);
            var large = Part<Border>(root, "PART_LargeTitle");
            Assert.InRange(large.Opacity, 0.6, 0.7);
            var offset = Assert.IsType<TranslateTransform>(large.RenderTransform);
            Assert.Equal(-6, offset.X);
            root.ScrollOffset = 24;
            Assert.Equal(-6, offset.X);
            Assert.InRange(offset.Y, -titleHeight, -titleHeight / 2);
            Assert.InRange(large.Opacity, 0.08, 0.1);
            Assert.Equal(0, Part<StackPanel>(root, "PART_InlineTitle").Opacity);
        });
        Assert.Equal(1, stack.Depth);
        Assert.Equal(0, tabs.HideProgress);
        Assert.Equal(0, stack.DetailProgress);
        Assert.Equal(0, glide.X);
        Assert.Equal(1, title.Opacity);
        Assert.InRange(Part<Border>(root, "PART_LargeTitle").Opacity, 0.13, 0.14);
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
        Assert.Equal(74, bar.Bounds.Height);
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
    public void ExpandableSheet_ExpansionFramesDoNotReflowPlayerOrSharedArtwork()
    {
        var mini = new Border { Width = 40, Height = 40, HorizontalAlignment = HorizontalAlignment.Left };
        var cover = new Border { Width = 200, Height = 200 };
        VelaExpandableSheet.SetIsSharedAnchor(mini, true);
        VelaExpandableSheet.SetIsSharedAnchor(cover, true);
        var expanded = new CountingBorder { Child = cover };
        var copy = new CountingBorder { Background = Brushes.Red };
        var backdrop = new Border();
        var player = new CountingExpandableSheet
        {
            IsFloatingCollapsed = true, BottomOffset = 84, CollapsedHeight = 56, BackdropTarget = backdrop,
            SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass, SharedElementContent = copy,
            CollapsedContent = new Grid { Children = { mini } }, ExpandedContent = expanded,
        };
        using var preview = new Preview(new Grid { Children = { backdrop, player } });
        var window = Assert.IsType<Window>(TopLevel.GetTopLevel(player));
        var sheet = Part<Border>(player, "PART_Sheet");
        var surface = Part<Border>(player, "PART_Surface");
        var glass = Assert.IsType<VelaLiquidGlass>(surface.Child);
        var presenter = Part<Control>(player, "PART_Expanded");
        var fill = Part<Border>(player, "PART_Fill");
        var artwork = Part<Border>(player, "PART_SharedElement");
        var scrim = Part<Border>(player, "PART_Scrim");
        Assert.Equal(new Size(320, 600), presenter.Bounds.Size);
        Assert.Equal(cover.Bounds.Size, artwork.Bounds.Size);
        Assert.Equal(0.5, Part<Border>(player, "PART_Tint").Opacity);
        Assert.Equal(0, presenter.Opacity);
        Assert.Same(presenter.RenderTransform, fill.RenderTransform);
        Assert.True(glass.IsEffectivelyVisible);
        var layout = Counts();
        using var finger = window.TouchBegin(new Point(160, 490));
        foreach (var p in new[] { 0.1, 0.3, 0.5, 0.7, 0.9, 1, 0.9, 0.7, 0.5, 0.3, 0.1, 0 })
        {
            window.TouchMove(finger, new Point(160, 490 - 460 * p));
            Assert.True(sheet.IsMeasureValid && sheet.IsArrangeValid);
            Assert.True(presenter.IsMeasureValid && presenter.IsArrangeValid);
            Assert.True(artwork.IsMeasureValid && artwork.IsArrangeValid);
            preview.Layout();
            Assert.Equal(p, player.ExpansionProgress, 5);
            Assert.Equal(layout, Counts());
            Assert.Equal(new Rect(12, 460, 296, 56), sheet.Bounds);
            Assert.Equal(56, glass.Bounds.Height);
            Assert.Equal(p < 0.3, glass.IsEffectivelyVisible);
            Assert.Equal(p < 0.3, sheet.IsHitTestVisible);
            Assert.Equal(p >= 0.3, presenter.IsHitTestVisible);
            Assert.Equal(p < 0.3 ? KeyboardNavigationMode.None : KeyboardNavigationMode.Continue,
                KeyboardNavigation.GetTabNavigation(presenter));
            Assert.Equal(p < 0.3 ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None,
                KeyboardNavigation.GetTabNavigation(sheet));
            if (p == 0.1)
            {
                Assert.InRange(sheet.Opacity, 0.01, 0.99);
                Assert.InRange(sheet.RenderTransform!.Value.M32, -16, -0.01);
            }
            Assert.Equal(player.Bounds.Size, presenter.Bounds.Size);
            Assert.Equal(460 * (1 - p), presenter.TranslatePoint(default, player)!.Value.Y, 5);
            Assert.Equal(double.Lerp(0.96, 1, p), presenter.RenderTransform!.Value.M11, 5);
            Assert.Equal(1 - Math.Pow(1 - p, 3), presenter.Opacity, 5);
            Assert.Equal(1 - sheet.Opacity, fill.Opacity, 5);
            Assert.Equal(1 - p * player.BackdropScaleDepth, backdrop.RenderTransform?.Value.M11 ?? 1, 5);
            Assert.Equal(10 * p, backdrop.RenderTransform?.Value.M32 ?? 0, 5);
            Assert.Null(backdrop.Clip);
            Assert.Equal(p * player.BackdropDimOpacity, scrim.Opacity, 5);
            if (p is > 0 and < 1)
            {
                Assert.Equal(1, artwork.Opacity);
                var rect = RenderedBounds(artwork, player);
                Assert.Equal(double.Lerp(12, 60, p), rect.X, 5);
                Assert.Equal(double.Lerp(468, 200, p), rect.Y, 5);
                Assert.Equal(double.Lerp(40, 200, p), rect.Width, 5);
                Assert.Equal(rect.Width, rect.Height, 5);
            }
            else
                Assert.Equal(0, artwork.Opacity);
        }
        window.TouchEnd(finger, new Point(160, 490));

        (int, int, int, int, int, int) Counts() =>
            (player.Measures, player.Arranges, expanded.Measures, expanded.Arranges, copy.Measures, copy.Arranges);
    }

    private static Rect RenderedBounds(Control control, Visual relativeTo) =>
        new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(relativeTo)!.Value);

    [AvaloniaFact]
    public void ExpandableSheet_DocksThenExpandsFromTheSameBottomRow()
    {
        var player = new VelaExpandableSheet
        {
            IsFloatingCollapsed = true, BottomOffset = 84, CollapsedHeight = 56, MinimizedTrailingOffset = 76,
            SurfaceMaterial = VelaSurfaceMaterial.Frosted, CollapsedContent = "Mini", ExpandedContent = "Full",
        };
        using var preview = new Preview(player);
        var sheet = Part<Border>(player, "PART_Sheet");
        var surface = Part<Border>(player, "PART_Surface");
        var expanded = Part<Control>(player, "PART_Expanded");
        var fallback = Assert.IsType<Border>(surface.Child);
        Assert.Equal(new Rect(12, 460, 296, 56), sheet.Bounds);
        player.MinimizeProgress = 0.001;
        Assert.Equal(new Thickness(12, 0, 12, 84), sheet.Margin);
        player.MinimizeProgress = 0.5;
        preview.Layout();
        Assert.True(double.IsNaN(expanded.Width));
        Assert.True(double.IsNaN(expanded.Height));
        Assert.False(expanded.IsSet(Canvas.LeftProperty));
        Assert.Equal(new Thickness(44, 0, 44, 48), sheet.Margin);
        player.MinimizeProgress = 1;
        preview.Layout();
        Assert.Equal(new Rect(76, 532, 168, 56), sheet.Bounds);
        preview.TouchDrag(new Point(160, 552), new Point(160, 286), () =>
        {
            Assert.Equal(0.5, player.ExpansionProgress);
            Assert.Equal(new Rect(76, 532, 168, 56), sheet.Bounds);
            Assert.Equal(player.CollapsedCornerRadius, sheet.CornerRadius);
            Assert.Equal(266, expanded.TranslatePoint(default, player)!.Value.Y);
            Assert.Same(fallback, surface.Child);
            Assert.Equal(sheet.CornerRadius, fallback.CornerRadius);
            Assert.Equal(sheet.CornerRadius, Assert.IsType<Border>(fallback.Child).CornerRadius);
            Assert.False(surface.IsVisible);
            Assert.Equal(0, sheet.Opacity);
        });
        Assert.Equal(new Rect(0, 0, 320, 600), RenderedBounds(expanded, player));
        Assert.Equal(1, expanded.Opacity);
        Assert.False(surface.IsVisible);
        player.Collapse();
        preview.Layout();
        Assert.True(surface.IsVisible);
        Assert.Equal(new Rect(76, 532, 168, 56), sheet.Bounds);
        preview.TouchDrag(new Point(160, 548), new Point(160, 590), () =>
        {
            Assert.Equal(0, player.ExpansionProgress);
            Assert.InRange(sheet.RenderTransform!.Value.M32, 1, 24);
        });
        Assert.Equal(0, sheet.RenderTransform!.Value.M32);
    }

    [AvaloniaFact]
    public void ExpandableSheet_InterpolatesMeasuredArtworkAndRestoresBackdropAndAnchors()
    {
        var clip = new RectangleGeometry(new Rect(0, 0, 300, 500));
        var original = new TranslateTransform(1, 0);
        var backdrop = new Border { RenderTransform = original, Clip = clip };
        var mini = new Border
        {
            Width = 40, Height = 40, Margin = new Thickness(8, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left,
            Opacity = 0.8,
        };
        var cover = new Border { Width = 200, Height = 200 };
        VelaExpandableSheet.SetIsSharedAnchor(mini, true);
        VelaExpandableSheet.SetIsSharedAnchor(cover, true);
        var player = new VelaExpandableSheet
        {
            IsFloatingCollapsed = true, BottomOffset = 80, BackdropTarget = backdrop,
            CollapsedContent = new Grid { Children = { mini } }, ExpandedContent = new Grid { Children = { cover } },
            SharedElementContent = new Border { Background = Brushes.Red },
            SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
        };
        var root = new Grid { Children = { backdrop, player } };
        using var preview = new Preview(root);
        var artwork = Part<Border>(player, "PART_SharedElement");
        var scrim = Part<Border>(player, "PART_Scrim");
        var glass = Assert.IsType<VelaLiquidGlass>(Part<Border>(player, "PART_Surface").Child);
        Assert.Equal(0, artwork.Opacity);
        Assert.Same(original, backdrop.RenderTransform);
        preview.TouchDrag(new Point(150, 500), new Point(150, 272), () =>
        {
            Assert.Equal(0.5, player.ExpansionProgress);
            Assert.Equal(player.CollapsedCornerRadius, glass.CornerRadius);
            Assert.Equal(1, artwork.Opacity);
            Assert.Equal(new Rect(40, 334, 120, 120), RenderedBounds(artwork, player));
            Assert.Equal(19.5, artwork.CornerRadius.TopLeft * artwork.RenderTransform!.Value.M11, 5);
            Assert.Equal(0, mini.Opacity);
            Assert.Equal(0, cover.Opacity);
            Assert.Equal(0.97, backdrop.RenderTransform!.Value.M11, 5);
            Assert.Equal(5, backdrop.RenderTransform.Value.M32, 5);
            Assert.Same(clip, backdrop.Clip);
            Assert.Equal(0, clip.RadiusX);
            Assert.Equal(0.09, scrim.Opacity, 5);

            player.Width = 280;
            player.Height = 520;
            preview.Layout();
            Assert.Equal(new Rect(30, 274, 120, 120), RenderedBounds(artwork, player));
            player.MinimizeProgress = 1;
            preview.Layout();
            Assert.Equal(new Rect(62, 308, 120, 120), RenderedBounds(artwork, player));
            Assert.Equal(0, mini.Opacity);
            Assert.Equal(0, cover.Opacity);
        });
        Assert.True(player.IsExpanded);
        Assert.False(Part<Border>(player, "PART_Surface").IsVisible);
        Assert.False(glass.IsEffectivelyVisible);
        Assert.Equal(0, artwork.Opacity);
        Assert.Equal(0.8, mini.Opacity);
        Assert.Equal(1, cover.Opacity);
        Assert.Equal(0.94, backdrop.RenderTransform!.Value.M11, 5);
        player.Collapse();
        Assert.True(glass.IsEffectivelyVisible);
        Assert.Same(original, backdrop.RenderTransform);
        Assert.Same(clip, backdrop.Clip);
        Assert.Equal(0, scrim.Opacity);
        player.Expand();
        player.IsSheetVisible = false;
        Assert.Same(original, backdrop.RenderTransform);
        player.IsSheetVisible = true;
        Assert.NotSame(original, backdrop.RenderTransform);
        root.Children.Remove(player);
        Assert.Same(original, backdrop.RenderTransform);
        Assert.Same(clip, backdrop.Clip);
    }

    [AvaloniaFact]
    public void ExpandableSheet_LeavesScrolledContentInControlUntilItReachesTheTop()
    {
        var scroll = new ScrollViewer { Content = new Border { Height = 2000, Background = Brushes.Transparent } };
        var player = new VelaExpandableSheet { IsExpanded = true, ExpandedContent = scroll };
        using var preview = new Preview(player);
        scroll.Offset = new Vector(0, 800);
        preview.Layout();
        preview.TouchDrag(new Point(150, 90), new Point(150, 430));
        Assert.True(player.IsExpanded);
        scroll.Offset = default;
        preview.Layout();
        preview.TouchDrag(new Point(150, 90), new Point(150, 430));
        Assert.False(player.IsExpanded);
    }

    [AvaloniaFact]
    public void NavigationStack_DragsWithParallaxDimAndTemporaryEdgeShadow()
    {
        var stack = new VelaNavigationStack { RootContent = new Border() };
        using var preview = new Preview(stack);
        stack.Push(new Border());
        preview.Layout();
        var front = Part<Border>(stack, "PART_Front");
        var under = Part<Border>(stack, "PART_Under");
        preview.TouchDrag(new Point(8, 200), new Point(168, 200), () =>
        {
            Assert.Equal(160, Assert.IsType<TranslateTransform>(front.RenderTransform).X);
            Assert.Equal(-44.8, Assert.IsType<TranslateTransform>(under.RenderTransform).X, 5);
            Assert.Equal(0.09, Part<Border>(stack, "PART_Dim").Opacity, 5);
            Assert.Equal(1, front.BoxShadow.Count);
        });
        Assert.False(under.IsVisible);
        Assert.Equal(0, front.BoxShadow.Count);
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
        Assert.Equal(sheet.Bounds.Size, RenderedBounds(Part<Control>(sheet, "PART_Expanded"), sheet).Size);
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
        var leadingButton = Part<Button>(row, "PART_Leading");
        var trailingButton = Part<Button>(row, "PART_Trailing");
        Assert.False(leadingButton.IsVisible);
        Assert.False(trailingButton.IsVisible);
        var translation = Assert.IsType<TranslateTransform>(row.Presenter!.RenderTransform);
        preview.Drag(new Point(150, 100), new Point(260, 100));
        Assert.True(leadingButton.IsVisible);
        Assert.False(trailingButton.IsVisible);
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

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(0.5)]
    public void TouchPull_RefreshesOnlyAtTopOfScrollViewer(double topOffset)
    {
        var command = new TestCommand();
        var scroll = new ScrollViewer { Content = new Border { Height = 1500, Background = Brushes.Transparent } };
        var refresh = new VelaPullToRefresh { Content = scroll, RefreshCommand = command };
        using var preview = new Preview(refresh);
        scroll.Offset = new Vector(0, 500);
        preview.Layout();
        preview.TouchDrag(new Point(100, 40), new Point(100, 160));
        Assert.Equal(0, command.Calls);
        scroll.Offset = new Vector(0, topOffset);
        preview.Layout();
        Assert.Equal(topOffset, scroll.Offset.Y);
        preview.TouchDrag(new Point(100, 40), new Point(100, 160), () =>
        {
            var translation = Assert.IsType<TranslateTransform>(refresh.Presenter!.RenderTransform);
            Assert.True(translation.Y >= refresh.RefreshThreshold);
            Assert.Equal(0, command.Calls);
        });
        Assert.True(refresh.IsRefreshing);
        Assert.Equal(1, command.Calls);
    }

    [AvaloniaTheory]
    [InlineData(0.51)]
    [InlineData(300)]
    [InlineData(900)]
    public void TouchPull_LeavesScrolledContentInControl(double offset)
    {
        var command = new TestCommand();
        var scroll = new ScrollViewer { Content = new Border { Height = 1500, Background = Brushes.Transparent } };
        var refresh = new VelaPullToRefresh { Content = scroll, RefreshCommand = command };
        using var preview = new Preview(refresh);
        scroll.Offset = new Vector(0, offset);
        preview.Layout();
        Assert.Equal(offset, scroll.Offset.Y);
        preview.TouchDrag(new Point(100, 40), new Point(100, 160), () => AssertNoPull(refresh));
        Assert.True(scroll.Offset.Y < offset);
        AssertNoPull(refresh);
        Assert.Equal(0, command.Calls);
    }

    [AvaloniaFact]
    public void TouchPull_ReachingTopRequiresANewPressToRefresh()
    {
        var command = new TestCommand();
        var scroll = new ScrollViewer { Content = new Border { Height = 1500, Background = Brushes.Transparent } };
        var refresh = new VelaPullToRefresh { Content = scroll, RefreshCommand = command };
        using var preview = new Preview(refresh);
        var window = Assert.IsType<Window>(TopLevel.GetTopLevel(refresh));
        scroll.Offset = new Vector(0, 40);
        preview.Layout();
        Assert.Equal(40, scroll.Offset.Y);
        using (var finger = window.TouchBegin(new Point(100, 40)))
        {
            window.TouchMove(finger, new Point(100, 110));
            preview.Layout();
            Assert.Equal(0, scroll.Offset.Y);
            window.TouchMove(finger, new Point(100, 230));
            preview.Layout();
            AssertNoPull(refresh);
            window.TouchEnd(finger, new Point(100, 230));
        }
        preview.Layout();
        AssertNoPull(refresh);
        Assert.Equal(0, command.Calls);

        preview.TouchDrag(new Point(100, 40), new Point(100, 160));
        Assert.Equal(1, command.Calls);
    }

    [AvaloniaTheory]
    [InlineData(false, 40, 0)]
    [InlineData(true, 40, 0)]
    [InlineData(true, 0, 40)]
    public void PullToRefresh_ChecksViewerAtPressAndBeforeCapture(bool onOverlay, double initialOffset, double currentOffset)
    {
        var command = new TestCommand();
        var scroll = new ScrollViewer { Content = new Border { Height = 1500, Background = Brushes.Transparent } };
        var shelf = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var overlay = new Border { Background = Brushes.Transparent, IsVisible = onOverlay };
        var refresh = new VelaPullToRefresh
        {
            Content = new Grid { Children = { shelf, scroll, overlay } }, RefreshCommand = command,
        };
        using var preview = new Preview(refresh);
        var window = Assert.IsType<Window>(TopLevel.GetTopLevel(refresh));
        IPointer? pointer = null;
        refresh.AddHandler(InputElement.PointerPressedEvent, (_, e) => pointer = e.Pointer, RoutingStrategies.Tunnel);
        scroll.Offset = new Vector(0, initialOffset);
        preview.Layout();
        Assert.Equal(initialOffset, scroll.Offset.Y);

        // Move the viewport independently so the scroll recognizer cannot consume the next move.
        window.MouseDown(new Point(100, 40), MouseButton.Left);
        if (initialOffset > 0)
            window.MouseMove(new Point(100, 80), RawInputModifiers.LeftMouseButton);
        scroll.Offset = new Vector(0, currentOffset);
        preview.Layout();
        Assert.Equal(currentOffset, scroll.Offset.Y);
        window.MouseMove(new Point(100, 200), RawInputModifiers.LeftMouseButton);
        Assert.NotNull(pointer);
        Assert.NotSame(refresh, pointer.Captured);
        AssertNoPull(refresh);
        window.MouseUp(new Point(100, 200), MouseButton.Left);
        Assert.Equal(0, command.Calls);
    }

    [AvaloniaTheory]
    [InlineData(40, 130)]
    [InlineData(220, 160)]
    public void TouchPull_IgnoresHorizontalAndDownwardDragsOnAShelf(double x, double y)
    {
        var command = new TestCommand();
        var shelf = new ScrollViewer
        {
            Height = 200, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new Border { Width = 900, Background = Brushes.Transparent },
        };
        var scroll = new ScrollViewer { Content = new StackPanel { Children = { shelf, new Border { Height = 1500 } } } };
        var refresh = new VelaPullToRefresh { Content = scroll, RefreshCommand = command };
        using var preview = new Preview(refresh);
        preview.TouchDrag(new Point(220, 40), new Point(x, y), () => AssertNoPull(refresh));
        if (x < 220)
            Assert.True(shelf.Offset.X > 0);
        AssertNoPull(refresh);
        Assert.Equal(0, command.Calls);
    }

    [AvaloniaFact]
    public void ScrollViewer_BindsScrollGestureRecognizerBoundaryMetricsAndAvoidsEdgeJump()
    {
        var shelf = new ScrollViewer
        {
            Height = 200,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new Border { Width = 900, Background = Brushes.Transparent },
        };
        var outer = new ScrollViewer
        {
            Content = new StackPanel
            {
                Children =
                {
                    new Border { Height = 200, Background = Brushes.Transparent },
                    shelf,
                    new Border { Height = 1500, Background = Brushes.Transparent },
                }
            }
        };
        using var preview = new Preview(outer);
        outer.Offset = new Vector(0, 100);
        preview.Layout();

        var presenter = Assert.IsType<global::Avalonia.Controls.Presenters.ScrollContentPresenter>(shelf.Presenter);
        var recognizer = Assert.Single(presenter.GestureRecognizers.OfType<global::Avalonia.Input.GestureRecognizers.ScrollGestureRecognizer>());
        Assert.Equal(presenter.Offset, recognizer.Offset);
        Assert.Equal(presenter.Viewport, recognizer.Viewport);
        Assert.Equal(presenter.Extent, recognizer.Extent);

        // Dragging right while the horizontal shelf is already at X=0 should not falsely jump the outer vertical scroll.
        preview.TouchDrag(new Point(80, 160), new Point(200, 162));
        Assert.Equal(0, shelf.Offset.X);
        Assert.InRange(Math.Abs(outer.Offset.Y - 100), 0, 2);
    }

    [AvaloniaFact]
    public void TouchPull_WithoutACommandDoesNotMoveContent()
    {
        var refresh = new VelaPullToRefresh { Content = new Border { Background = Brushes.Transparent } };
        using var preview = new Preview(refresh);
        preview.TouchDrag(new Point(100, 40), new Point(100, 160), () => AssertNoPull(refresh));
        AssertNoPull(refresh);
    }

    private static void AssertNoPull(VelaPullToRefresh refresh)
    {
        Assert.Equal(0, Assert.IsType<TranslateTransform>(refresh.Presenter!.RenderTransform).Y);
        Assert.False(Part<VelaSpinnerRing>(refresh, "PART_Spinner").IsActive);
        Assert.False(refresh.IsRefreshing);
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
        Assert.InRange(Part<Border>(stack, "PART_Dim").Opacity, 0.00001, 0.18);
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
        Assert.Equal(VelaBottomTabBarVariant.Floating, tabs.Variant);
        Assert.Equal(80, tabs.Bounds.Height);
        var scroll = Part<ScrollViewer>(page, "QueueScroll");
        var surface = Part<Border>(player, "PART_Surface");
        var glass = Assert.IsType<VelaLiquidGlass>(surface.Child);
        Assert.True(glass.IsEffectivelyVisible && glass.EnableRefraction);
        var header = stack.GetVisualDescendants().OfType<VelaNavigationBar>().Single();
        scroll.Offset = new Vector(0, 120);
        preview.Layout();
        Assert.Equal(1, header.CollapseProgress);
        Assert.True(tabs.IsMinimized);
        Assert.Equal(1, player.MinimizeProgress);
        Assert.Same(glass, surface.Child);
        Assert.True(glass.IsEffectivelyVisible && glass.EnableRefraction);
        Assert.Equal(1, surface.Opacity);
        Assert.Equal(player.CollapsedHeight, glass.Bounds.Height);
        Assert.Equal(new Thickness(76, 0, 76, 12), Part<Border>(player, "PART_Sheet").Margin);
        preview.Click(Part<Border>(tabs, "PART_Surface"));
        Assert.False(tabs.IsMinimized);
        Assert.False(VelaMobileChrome.GetIsMinimized(scroll));
        scroll.Offset = default;
        preview.Layout();
        Assert.Equal(0, header.CollapseProgress);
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

    [AvaloniaFact]
    public void NavigationBar_SoftScrollEdgeRendersGradientWithoutBlurOrLayoutReflow()
    {
        var bar = new CountingNavigationBar
        {
            Title = "Discover", DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            ScrollEdgeStyle = VelaScrollEdgeStyle.Soft, SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
            UseGlassChrome = true, TrailingContent = new Button { Width = 44, Height = 44 },
        };
        VelaSafeArea.SetSimulatedInsets(bar, new Thickness(0, 20, 0, 0));
        using var preview = new Preview(bar);

        var surface = Part<Border>(bar, "PART_Surface");
        Assert.False(surface.IsVisible);
        var scrim = Assert.IsType<Border>(surface.Child);
        Assert.IsType<LinearGradientBrush>(scrim.Background);
        Assert.Null(scrim.BackdropEffect);
        Assert.Equal(0, scrim.BoxShadow.Count);
        Assert.Equal(68, bar.Bounds.Height);

        var layout = (bar.Measures, bar.Arranges);
        foreach (var y in new[] { 12.5, 24d, 48d, 100d, 0d })
        {
            bar.ScrollOffset = y;
            preview.Layout();
            Assert.Equal(68, bar.Bounds.Height);
            Assert.Equal(y > 12, surface.IsVisible);
            if (surface.IsVisible)
                Assert.Equal(88, surface.Bounds.Height);
            Assert.Equal(layout, (bar.Measures, bar.Arranges));
        }

        bar.ScrollEdgeStyle = VelaScrollEdgeStyle.None;
        preview.Layout();
        Assert.IsType<VelaLiquidGlass>(surface.Child);
    }

    [AvaloniaFact]
    public void NavigationBar_SoftBlurScrollEdgeRendersProgressiveBlurWithoutBordersOrLayoutReflow()
    {
        var bar = new CountingNavigationBar
        {
            Title = "Discover", DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            ScrollEdgeStyle = VelaScrollEdgeStyle.SoftBlur, SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
            UseGlassChrome = true, TrailingContent = new Button { Width = 44, Height = 44 },
        };
        VelaSafeArea.SetSimulatedInsets(bar, new Thickness(0, 20, 0, 0));
        using var preview = new Preview(bar);

        var surface = Part<Border>(bar, "PART_Surface");
        Assert.False(surface.IsVisible);
        var blur = Assert.IsType<VelaProgressiveBlur>(surface.Child);
        Assert.Equal(VelaProgressiveBlurEdge.Top, blur.Edge);
        Assert.True(blur.BlurRadius >= 12);
        Assert.NotNull(blur.TintBrush);
        Assert.Equal(68, bar.Bounds.Height);

        var layout = (bar.Measures, bar.Arranges);
        foreach (var y in new[] { 12.5, 24d, 48d, 100d, 0d })
        {
            bar.ScrollOffset = y;
            preview.Layout();
            Assert.Equal(68, bar.Bounds.Height);
            Assert.Equal(y > 12, surface.IsVisible);
            if (surface.IsVisible)
                Assert.Equal(108, surface.Bounds.Height);
            Assert.Equal(layout, (bar.Measures, bar.Arranges));
        }

        bar.ScrollEdgeStyle = VelaScrollEdgeStyle.None;
        preview.Layout();
        Assert.IsType<VelaLiquidGlass>(surface.Child);
    }

    [AvaloniaFact]
    public void NavigationBar_SoftBlurFeatherRendersSmoothlyPastBarBoundsWithoutHardClip()
    {
        var stripes = new StackPanel { Orientation = Orientation.Horizontal };
        for (var i = 0; i < 40; i++)
            stripes.Children.Add(new Border { Width = 6, Height = 160, Background = i % 2 == 0 ? Brushes.Black : Brushes.White });

        var bar = new VelaNavigationBar
        {
            Title = "Discover",
            DisplayMode = VelaNavigationBarDisplayMode.LargeTitle,
            CollapseLayoutHeight = false,
            ScrollEdgeStyle = VelaScrollEdgeStyle.SoftBlur,
            SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
            UseGlassChrome = true,
            ScrollOffset = 100,
            ZIndex = 1,
        };
        VelaSafeArea.SetSimulatedInsets(bar, new Thickness(0, 20, 0, 0));

        var root = new Grid { Width = 240, Height = 160, Children = { stripes, bar } };
        var window = new Window
        {
            Width = 240,
            Height = 160,
            Content = root,
            RequestedThemeVariant = global::Avalonia.Styling.ThemeVariant.Dark,
        };
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 3);

        try
        {
            var surface = Part<Border>(bar, "PART_Surface");
            var blur = Assert.IsType<VelaProgressiveBlur>(surface.Child);
            var frame = window.CaptureRenderedFrame()!;

            byte ReadR(int x, int y)
            {
                using var fb = frame.Lock();
                var px = unchecked((uint)System.Runtime.InteropServices.Marshal.ReadInt32(fb.Address, y * fb.RowBytes + x * 4));
                return frame.Format == global::Avalonia.Platform.PixelFormats.Rgba8888
                    ? (byte)(px & 0xFF)
                    : (byte)((px >> 16) & 0xFF);
            }

            // bar.Bounds.Height == 68 (20 safe + 48 title), surface/blur must extend 40px past bar (to y=108)
            // without a hard clip cliff at y=67 -> y=68!
            var at67 = ReadR(9, 67);
            var at68 = ReadR(9, 68);
            var at69 = ReadR(9, 69);
            var at80 = ReadR(9, 80);
            var at125 = ReadR(9, 125);
            Assert.False(bar.ClipToBounds);
            Assert.True(Math.Abs(at67 - at69) <= 20,
                $"Hard clip at bar bottom! barH={bar.Bounds.Height}, surfH={surface.Bounds.Height}, blurH={blur.Bounds.Height}, R(67)={at67}, R(68)={at68}, R(69)={at69}, R(80)={at80}, R(125)={at125}");
            // At y=80 (12px below bar bottom, inside the 40px feather zone), white stripe must still be visibly blurred/tinted (< 235)
            // and monotonically lighter than y=67, while y=125 is completely unblurred raw white (255).
            Assert.True(at80 > at67 && at80 < 235,
                $"Expected monotonic soft feather below bar bottom, got R(67)={at67}, R(80)={at80}, R(125)={at125}");
            Assert.True(at125 > 250);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaProgressiveBlur_BlursTopFeathersBottomSmoothlyAndHasNoEdgeBorderHalo()
    {
        // High-contrast vertical stripes on left half (x: 0..119) to verify real blur & smooth feather;
        // solid purple backdrop on right half (x: 120..199) to verify zero white border or dark halo on all edges.
        var stripes = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
            Width = 120,
        };
        for (var i = 0; i < 20; i++)
        {
            stripes.Children.Add(new Border
            {
                Width = 6,
                Background = i % 2 == 0 ? Brushes.Black : Brushes.White,
            });
        }

        var solidBackdrop = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Stretch,
            Width = 80,
            Background = new SolidColorBrush(Color.FromRgb(90, 56, 118)),
        };

        var progressiveBlur = new VelaProgressiveBlur
        {
            Edge = VelaProgressiveBlurEdge.Top,
            BlurRadius = 16,
            FeatherStart = 0.50,
            TintBrush = null,
            Height = 100,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        var root = new Panel
        {
            Width = 200,
            Height = 140,
            Children = { stripes, solidBackdrop, progressiveBlur },
        };

        var window = new Window
        {
            Width = 200,
            Height = 140,
            Content = root,
            RequestedThemeVariant = global::Avalonia.Styling.ThemeVariant.Dark,
        };
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 3);

        try
        {
            (byte R, byte G, byte B) ReadRgb(global::Avalonia.Media.Imaging.WriteableBitmap bmp, int x, int y)
            {
                using var fb = bmp.Lock();
                var px = unchecked((uint)System.Runtime.InteropServices.Marshal.ReadInt32(fb.Address, y * fb.RowBytes + x * 4));
                var b0 = (byte)(px & 0xFF);
                var b1 = (byte)((px >> 8) & 0xFF);
                var b2 = (byte)((px >> 16) & 0xFF);
                return bmp.Format == global::Avalonia.Platform.PixelFormats.Rgba8888
                    ? (b0, b1, b2)
                    : (b2, b1, b0);
            }

            var frame = window.CaptureRenderedFrame()!;

            // 1. Top region (y=12) genuinely blurs the black/white stripes (x=3 black stripe, x=9 white stripe).
            var blurredBlack = ReadRgb(frame, 3, 12).R;
            var blurredWhite = ReadRgb(frame, 9, 12).R;
            Assert.InRange(blurredBlack, 40, 215);
            Assert.InRange(blurredWhite, 40, 215);
            Assert.True(blurredWhite - blurredBlack < 120,
                $"Expected significant blur reduction at top, got white={blurredWhite}, black={blurredBlack}");

            // 2. Unblurred region below (y=120) keeps full sharp black/white contrast.
            Assert.True(ReadRgb(frame, 3, 120).R < 5);
            Assert.True(ReadRgb(frame, 9, 120).R > 250);

            // 3. Bottom feather edge (y=98..101) transitions smoothly without a hard jump or white rim line.
            var blackY98 = ReadRgb(frame, 3, 98).R;
            var blackY100 = ReadRgb(frame, 3, 100).R;
            Assert.True(Math.Abs(blackY98 - blackY100) <= 18,
                $"Expected smooth bottom feather without sharp seam, got y98={blackY98}, y100={blackY100}");

            // 4. Solid purple region (90, 56, 118) shows zero white border line or dark clamp halo on top/right/bottom edges.
            foreach (var (px, py) in new[] { (160, 0), (160, 1), (199, 12), (160, 50), (160, 99), (160, 100) })
            {
                var (r, g, b) = ReadRgb(frame, px, py);
                Assert.True(Math.Abs(r - 90) <= 3 && Math.Abs(g - 56) <= 3 && Math.Abs(b - 118) <= 3,
                    $"Unexpected border/halo pixel at ({px},{py}): rgb({r},{g},{b})");
            }

            // 5. Background suspension stops blurring cleanly.
            VelaAppLifecycle.SetBackgroundSuspended(true);
            try
            {
                HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 3);
                var suspendedFrame = window.CaptureRenderedFrame()!;
                Assert.True(ReadRgb(suspendedFrame, 3, 12).R < 5);
                Assert.True(ReadRgb(suspendedFrame, 9, 12).R > 250);
            }
            finally
            {
                VelaAppLifecycle.SetBackgroundSuspended(false);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaLiquidGlass_DarkModeSpecularRimIsRestrainedAndMobileRimIsThemeAware()
    {
        var backdrop = new Border { Background = new SolidColorBrush(Color.FromRgb(25, 25, 28)) };
        var glass = new VelaLiquidGlass
        {
            Width = 120,
            Height = 56,
            CornerRadius = new CornerRadius(28),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var root = new Grid { Width = 160, Height = 96, Children = { backdrop, glass } };
        var window = new Window
        {
            Width = 160,
            Height = 96,
            Content = root,
            RequestedThemeVariant = global::Avalonia.Styling.ThemeVariant.Dark,
        };
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 3);

        try
        {
            byte ReadMaxChannel(global::Avalonia.Media.Imaging.WriteableBitmap bmp, int x, int y)
            {
                using var fb = bmp.Lock();
                var px = unchecked((uint)System.Runtime.InteropServices.Marshal.ReadInt32(fb.Address, y * fb.RowBytes + x * 4));
                var b0 = (byte)(px & 0xFF);
                var b1 = (byte)((px >> 8) & 0xFF);
                var b2 = (byte)((px >> 16) & 0xFF);
                return Math.Max(b0, Math.Max(b1, b2));
            }

            // Sample peak brightness along the top-left bezel in Dark mode.
            var darkFrame = window.CaptureRenderedFrame()!;
            byte darkPeak = 0;
            for (var y = 20; y < 48; y++)
                for (var x = 20; x < 64; x++)
                    darkPeak = Math.Max(darkPeak, ReadMaxChannel(darkFrame, x, y));

            // Dark-mode rim must stay smoky & restrained (never blowing out to chalk white > 125 on a #19191C backdrop)
            // while still showing a visible specular catchlight above the #19191C (28) base.
            Assert.InRange(darkPeak, 38, 120);

            // Switch to Light theme: specular rim is noticeably brighter than Dark mode on the same dark backdrop.
            window.RequestedThemeVariant = global::Avalonia.Styling.ThemeVariant.Light;
            HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 3);
            var lightFrame = window.CaptureRenderedFrame()!;
            byte lightPeak = 0;
            for (var y = 20; y < 48; y++)
                for (var x = 20; x < 64; x++)
                    lightPeak = Math.Max(lightPeak, ReadMaxChannel(lightFrame, x, y));

            Assert.True(lightPeak > darkPeak + 40,
                $"Expected Light-mode rim ({lightPeak}) to be brighter than Dark-mode rim ({darkPeak}).");

            // VelaMobileRimBrush resolves to distinct Light and Dark gradients (Dark top stop stays restrained).
            Assert.True(Application.Current!.TryFindResource("VelaMobileRimBrush", global::Avalonia.Styling.ThemeVariant.Dark, out var darkRimObj));
            Assert.True(Application.Current!.TryFindResource("VelaMobileRimBrush", global::Avalonia.Styling.ThemeVariant.Light, out var lightRimObj));
            var darkRim = Assert.IsType<LinearGradientBrush>(darkRimObj);
            var lightRim = Assert.IsType<LinearGradientBrush>(lightRimObj);
            Assert.True(darkRim.GradientStops[0].Color.A <= 0x30,
                $"Expected restrained Dark VelaMobileRimBrush peak alpha, got 0x{darkRim.GradientStops[0].Color.A:X2}");
            Assert.True(lightRim.GradientStops[0].Color.A > darkRim.GradientStops[0].Color.A * 2);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void FloatingMobileGlassChrome_SuppressesDuplicateInnerBoxShadow()
    {
        var tabs = new VelaBottomTabBar
        {
            Variant = VelaBottomTabBarVariant.Floating,
            SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
            TrailingOrbContent = new Button { Width = 44, Height = 44 },
        };
        tabs.Items.Add(new VelaBottomTabItem { Header = "Home" });
        tabs.Items.Add(new VelaBottomTabItem { Header = "Library" });

        var sheet = new VelaExpandableSheet
        {
            IsSheetVisible = true,
            IsFloatingCollapsed = true,
            SurfaceMaterial = VelaSurfaceMaterial.LiquidGlass,
            CollapsedContent = new TextBlock { Text = "Mini" },
            ExpandedContent = new TextBlock { Text = "Full" },
        };

        var root = new Grid { Children = { tabs, sheet } };
        using var preview = new Preview(root);

        var tabSurface = Part<Border>(tabs, "PART_Surface");
        var tabGlass = Assert.IsType<VelaLiquidGlass>(tabSurface.Child);
        Assert.NotEqual(0, tabSurface.BoxShadow.Count);
        Assert.Equal(0, tabGlass.GlassShadow.Count);

        var orbSurface = Part<Border>(tabs, "PART_OrbSurface");
        var orbGlass = Assert.IsType<VelaLiquidGlass>(orbSurface.Child);
        Assert.NotEqual(0, orbSurface.BoxShadow.Count);
        Assert.Equal(0, orbGlass.GlassShadow.Count);

        var sheetHost = Part<Border>(sheet, "PART_Sheet");
        var sheetSurface = Part<Border>(sheet, "PART_Surface");
        var sheetGlass = Assert.IsType<VelaLiquidGlass>(sheetSurface.Child);
        Assert.NotEqual(0, sheetHost.BoxShadow.Count);
        Assert.Equal(0, sheetGlass.GlassShadow.Count);
    }

    private static T Part<T>(Control parent, string name) where T : Control =>
        parent.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    private sealed class CountingNavigationBar : VelaNavigationBar
    {
        protected override Type StyleKeyOverride => typeof(VelaNavigationBar);
        public int Measures { get; private set; }
        public int Arranges { get; private set; }

        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return base.MeasureOverride(availableSize);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return base.ArrangeOverride(finalSize);
        }
    }

    private sealed class CountingExpandableSheet : VelaExpandableSheet
    {
        protected override Type StyleKeyOverride => typeof(VelaExpandableSheet);
        public int Measures { get; private set; }
        public int Arranges { get; private set; }

        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return base.MeasureOverride(availableSize);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return base.ArrangeOverride(finalSize);
        }
    }

    private sealed class CountingBorder : Border
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }

        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return base.MeasureOverride(availableSize);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return base.ArrangeOverride(finalSize);
        }
    }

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

        public void TouchDrag(Point start, Point end, Action? duringDrag = null)
        {
            using var finger = _window.TouchBegin(start);
            _window.TouchMove(finger, end);
            if (duringDrag is not null)
            {
                Layout();
                duringDrag();
            }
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
