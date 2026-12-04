using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class OverlayReuseAndReparentHeadlessTests
{
    [AvaloniaTheory]
    [InlineData(false, false, VelaSurfaceMaterial.GlassCard)]
    [InlineData(false, true, VelaSurfaceMaterial.GlassCard)]
    [InlineData(true, false, VelaSurfaceMaterial.GlassCard)]
    [InlineData(true, true, VelaSurfaceMaterial.Solid)]
    [InlineData(false, false, VelaSurfaceMaterial.LiquidGlass)]
    [InlineData(false, false, VelaSurfaceMaterial.Frosted)]
    public void VelaDrawerHost_ReopeningSameBodyAndHeaderAction_DoesNotThrow(
        bool wrapInScrollViewer,
        bool reducedMotion,
        VelaSurfaceMaterial material)
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = reducedMotion;
        try
        {
            var window = new Window { Width = 640, Height = 480 };
            var host = new VelaDrawerHost { Content = new TextBlock { Text = "Base" } };
            window.Content = host;
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var body = new Border { Child = new TextBlock { Text = "Reused Drawer Body" } };
            var headerAction = new Button { Content = "Action" };

            VelaDrawerOptions MakeOptions() => new()
            {
                Title = "Queue",
                Side = VelaDrawerSide.Right,
                Width = 380,
                Material = material,
                ShowHeader = true,
                WrapInScrollViewer = wrapInScrollViewer,
                HeaderAction = headerAction,
            };

            _ = host.ShowAsync(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close();
            HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 1);

            // Rapid reopen (mid-exit when !reducedMotion, post-FinishClose when reducedMotion)
            _ = host.ShowAsync(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            // Reopen while already open
            _ = host.ShowAsync(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close();
            if (reducedMotion)
            {
                Assert.Null(body.Parent);
                Assert.Null(body.GetVisualParent());
                Assert.Null(headerAction.Parent);
                Assert.Null(headerAction.GetVisualParent());
            }

            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void VelaDrawerHost_ReopeningSameBodyWithoutHeaderAction_DoesNotThrow(bool wrapInScrollViewer, bool reducedMotion)
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = reducedMotion;
        try
        {
            var window = new Window { Width = 640, Height = 480 };
            var host = new VelaDrawerHost { Content = new TextBlock { Text = "Base" } };
            window.Content = host;
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var body = new Border { Child = new TextBlock { Text = "Queue Body" } };

            VelaDrawerOptions MakeOptions() => new()
            {
                Title = "播放列表",
                Side = VelaDrawerSide.Right,
                Width = 380,
                Material = VelaSurfaceMaterial.GlassCard,
                ShowHeader = true,
                WrapInScrollViewer = wrapInScrollViewer,
            };

            _ = host.ShowAsync(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close();
            HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 1);

            _ = host.ShowAsync(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close();
            if (reducedMotion)
            {
                Assert.Null(body.Parent);
                Assert.Null(body.GetVisualParent());
            }

            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaTheory]
    [InlineData(VelaDialogStyle.Standard, false, VelaSurfaceMaterial.GlassCard)]
    [InlineData(VelaDialogStyle.Standard, true, VelaSurfaceMaterial.GlassCard)]
    [InlineData(VelaDialogStyle.Centered, false, VelaSurfaceMaterial.GlassCard)]
    [InlineData(VelaDialogStyle.Centered, true, VelaSurfaceMaterial.Solid)]
    [InlineData(VelaDialogStyle.Standard, false, VelaSurfaceMaterial.LiquidGlass)]
    [InlineData(VelaDialogStyle.Standard, false, VelaSurfaceMaterial.Frosted)]
    public void VelaDialogHost_ReopeningSameBody_DoesNotThrow(
        VelaDialogStyle style,
        bool reducedMotion,
        VelaSurfaceMaterial material)
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = reducedMotion;
        try
        {
            var window = new Window { Width = 640, Height = 480 };
            var host = new VelaDialogHost { Content = new TextBlock { Text = "Base" } };
            window.Content = host;
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var body = new Border { Child = new TextBlock { Text = "Reused Dialog Body" } };

            VelaDialogOptions MakeOptions() => new()
            {
                Title = "Dialog",
                Description = "Description",
                Style = style,
                Material = material,
            };

            _ = host.ShowAsync<object?>(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close();
            HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 1);

            // Rapid reopen (mid-exit when !reducedMotion, post-FinishCloseCleanup when reducedMotion)
            _ = host.ShowAsync<object?>(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            // Replace while already open with same body
            _ = host.ShowAsync<object?>(body, MakeOptions());
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close();
            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void VelaDialogHost_ShowConfirmAsync_ReusingSameBody_DoesNotThrow(bool reducedMotion)
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = reducedMotion;
        try
        {
            var window = new Window { Width = 640, Height = 480 };
            var host = new VelaDialogHost { Content = new TextBlock { Text = "Base" } };
            window.Content = host;
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var body = new TextBlock { Text = "Reused Confirm Body" };

            _ = host.ShowConfirmAsync(new VelaConfirmDialogOptions { Title = "Confirm 1", Body = body });
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close(false);
            HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 1);

            _ = host.ShowConfirmAsync(new VelaConfirmDialogOptions { Title = "Confirm 2", Body = body });
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            // Cross-method reuse: ShowConfirmAsync -> ShowAsync -> ShowConfirmAsync with the same Control
            _ = host.ShowAsync<object?>(body, new VelaDialogOptions { Title = "Dialog 3", Material = VelaSurfaceMaterial.GlassCard });
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            _ = host.ShowConfirmAsync(new VelaConfirmDialogOptions { Title = "Confirm 4", Body = body });
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            host.Close(true);
            if (reducedMotion)
            {
                Assert.Null(body.Parent);
                Assert.Null(body.GetVisualParent());
            }

            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void VelaToastHost_ReusingSameCustomContentAfterDismiss_DoesNotThrow(bool reducedMotion)
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = reducedMotion;
        try
        {
            var window = new Window { Width = 640, Height = 480 };
            var host = new VelaToastHost();
            window.Content = host;
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var content = new Border { Child = new TextBlock { Text = "Reused Toast Content" } };

            var handle1 = host.ShowWithHandle(new VelaToastOptions
            {
                Title = "First",
                Content = content,
                Duration = TimeSpan.Zero,
            });
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            handle1.Dispose();
            Dispatcher.UIThread.RunJobs();
            HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 1);

            var handle2 = host.ShowWithHandle(new VelaToastOptions
            {
                Title = "Second",
                Content = content,
                Duration = TimeSpan.Zero,
            });
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            // Evict via MaxVisible and immediately re-show the same content while the evicted toast is dismissing
            host.MaxVisible = 1;
            var blocker = host.ShowWithHandle(new VelaToastOptions { Title = "Blocker", Duration = TimeSpan.Zero });
            HeadlessLeakVerifier.FlushLayoutAndRender(window, renderTicks: 1);

            var handle3 = host.ShowWithHandle(new VelaToastOptions
            {
                Title = "Third",
                Content = content,
                Duration = TimeSpan.Zero,
            });
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            handle2.Dispose();
            blocker.Dispose();
            handle3.Dispose();
            Dispatcher.UIThread.RunJobs();
            if (reducedMotion)
            {
                Assert.Null(content.Parent);
                Assert.Null(content.GetVisualParent());
            }

            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaTrayFlyoutWindow_ReopeningSameHeaderPopoverFooter_DoesNotThrow()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var header = new Border { Child = new TextBlock { Text = "Tray Header" } };
            var footer = new Border { Child = new TextBlock { Text = "Tray Footer" } };
            var tray = new VelaTrayIcon
            {
                Presentation = VelaTrayPresentation.VelaMenu,
                FlyoutHeader = header,
                FlyoutFooter = footer,
            };
            tray.MenuItems.Add(new VelaMenuItem { Header = "Show" });

            var flyout = new VelaTrayFlyoutWindow();
            flyout.Present(tray, new PixelPoint(200, 200));
            HeadlessLeakVerifier.FlushLayoutAndRender(flyout);

            flyout.RequestDismiss();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(header.Parent);
            Assert.Null(header.GetVisualParent());
            Assert.Null(footer.Parent);
            Assert.Null(footer.GetVisualParent());

            // Present again with the exact same header & footer instances (and GlassCard material)
            tray.SurfaceMaterial = VelaSurfaceMaterial.GlassCard;
            flyout.Present(tray, new PixelPoint(200, 200));
            HeadlessLeakVerifier.FlushLayoutAndRender(flyout);

            // Re-present directly while still open without RequestDismiss in between
            flyout.Present(tray, new PixelPoint(240, 240));
            HeadlessLeakVerifier.FlushLayoutAndRender(flyout);

            flyout.RequestDismiss();
            Assert.Null(header.Parent);
            Assert.Null(footer.Parent);
            flyout.Close();
            tray.Dispose();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaContextMenu_OpeningSubmenuAndClearingItems_DoesNotThrowOrLeakLogicalChildren()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var target = new Border { Width = 120, Height = 40 };
            var window = new Window { Width = 480, Height = 360, Content = target };
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var menu = new VelaContextMenu();
            var child1 = new VelaMenuItem { Header = "Singer A" };
            var child2 = new VelaMenuItem { Header = "Singer B" };
            var parentItem = new VelaMenuItem { Header = "View Singer" };
            parentItem.Items.Add(child1);
            parentItem.Items.Add(child2);
            menu.Items.Add(parentItem);

            menu.ShowAt(target, showAtPointer: false);
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            // Navigate to parentItem and press Right to open submenu
            var surface = menu.GetType()
                .GetField("_surface", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .GetValue(menu) as VelaPopupSurface;
            Assert.NotNull(surface);

            surface!.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Down });
            surface.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Right });
            Dispatcher.UIThread.RunJobs();

            var activeSubmenu = menu.GetType()
                .GetField("_activeSubmenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .GetValue(menu) as VelaContextMenu;
            Assert.NotNull(activeSubmenu);
            Assert.True(activeSubmenu!.IsOpen);

            // Submenu must NOT steal logical parent ownership from parentItem
            Assert.Same(parentItem, child1.Parent);
            Assert.Same(parentItem, child2.Parent);

            menu.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Same(parentItem, child1.Parent);
            Assert.Same(parentItem, child2.Parent);

            // Clear items and ensure LogicalChildren are actually cleared (not leaked on Reset)
            menu.Items.Clear();
            Assert.Empty(((ILogical)menu).LogicalChildren);
            Assert.Null(parentItem.Parent);

            // Clear parentItem.Items and ensure child logical parents are also cleared
            parentItem.Items.Clear();
            Assert.Empty(((ILogical)parentItem).LogicalChildren);
            Assert.Null(child1.Parent);

            // Re-adding previously cleared item to another menu must succeed
            var otherMenu = new VelaContextMenu();
            otherMenu.Items.Add(parentItem);
            Assert.Same(otherMenu, parentItem.Parent);

            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaGlassMenu_ClearingItems_RemovesLogicalChildren()
    {
        var glassMenu = new VelaGlassMenu();
        var item = new VelaMenuItem { Header = "Lyrics" };
        glassMenu.Items.Add(item);
        Assert.Same(glassMenu, item.Parent);

        glassMenu.Items.Clear();
        Assert.Empty(((ILogical)glassMenu).LogicalChildren);
        Assert.Null(item.Parent);
    }

    [AvaloniaFact]
    public void VelaTrayIcon_ClearingMenuItems_RemovesLogicalChildren()
    {
        using var tray = new VelaTrayIcon();
        var item = new VelaMenuItem { Header = "Show" };
        tray.MenuItems.Add(item);
        Assert.Same(tray, item.Parent);

        tray.MenuItems.Clear();
        Assert.Empty(((ILogical)tray).LogicalChildren);
        Assert.Null(item.Parent);
    }

    [AvaloniaFact]
    public void VelaDragList_ReapplyingTemplateWithControlItems_DoesNotThrow()
    {
        var item1 = new Border { Child = new TextBlock { Text = "Item 1" } };
        var item2 = new VelaDragItem { Content = new TextBlock { Text = "Item 2" } };
        var list = new VelaDragList { ItemsSource = new object[] { item1, item2 } };

        var window = new Window { Width = 500, Height = 300, Content = list };
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        var origTemplate = list.Template;
        list.Template = null;
        list.ApplyTemplate();
        list.Template = origTemplate;
        list.ApplyTemplate();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        window.Content = null;
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void VelaResizablePanels_ChangingOrientationWithControlContent_DoesNotThrow()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var pane1Content = new Border { Child = new TextBlock { Text = "Pane 1" } };
            var pane2Content = new Border { Child = new TextBlock { Text = "Pane 2" } };
            var panels = new VelaResizablePanels { Width = 500, Height = 300 };
            panels.Panes.Add(new VelaResizablePane { Content = pane1Content });
            panels.Panes.Add(new VelaResizablePane { Content = pane2Content });

            var window = new Window { Width = 600, Height = 400, Content = panels };
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            // Re-configure layout panel while pane contents are Controls already mounted in old ContentPresenters
            panels.Orientation = Orientation.Vertical;
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            panels.Orientation = Orientation.Horizontal;
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaSettingsGroup_ReapplyingTemplate_DoesNotThrow()
    {
        var group = new VelaSettingsGroup { Header = "Test" };
        group.Items.Add(new VelaSettingsRow { Title = "Row 1" });
        group.Items.Add(new VelaSettingsRow { Title = "Row 2" });

        var window = new Window { Width = 500, Height = 400, Content = group };
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        var origTemplate = group.Template;
        group.Template = null;
        group.ApplyTemplate();
        group.Template = origTemplate;
        group.ApplyTemplate();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        window.Content = null;
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void VelaTagInput_ReapplyingTemplate_DoesNotThrow()
    {
        var input = new VelaTagInput();
        input.Tags.Add("Avalonia");

        var window = new Window { Width = 500, Height = 200, Content = input };
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        var origTemplate = input.Template;
        input.Template = null;
        input.ApplyTemplate();
        input.Template = origTemplate;
        input.ApplyTemplate();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        window.Content = null;
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void VelaAvatarGroup_ReapplyingTemplate_DoesNotThrow()
    {
        var group = new VelaAvatarGroup();
        group.Items.Add(new VelaAvatar { Initials = "AA" });
        group.Items.Add(new VelaAvatar { Initials = "BB" });

        var window = new Window { Width = 500, Height = 200, Content = group };
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        var origTemplate = group.Template;
        group.Template = null;
        group.ApplyTemplate();
        group.Template = origTemplate;
        group.ApplyTemplate();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        window.Content = null;
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void VelaPageDeck_NoneMode_ReusingSameControlAcrossDifferentKeys_DoesNotThrow()
    {
        var window = new Window { Width = 500, Height = 400 };
        var deck = new VelaPageDeck { PageCacheMode = VelaPageCacheMode.None };
        window.Content = deck;
        window.Show();
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        var sharedPage = new Border { Child = new TextBlock { Text = "Shared Page" } };

        deck.Activate("key-1", () => sharedPage);
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        // Switching to a different key whose factory returns the same Control instance
        deck.Activate("key-2", () => sharedPage);
        HeadlessLeakVerifier.FlushLayoutAndRender(window);

        window.Content = null;
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }
}
