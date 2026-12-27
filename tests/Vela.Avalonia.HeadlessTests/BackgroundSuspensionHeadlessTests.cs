using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public sealed class BackgroundSuspensionHeadlessTests
{
    [AvaloniaFact]
    public void VelaLiquidGlass_And_GlassCard_And_GlassMenu_ReleaseBackdropOnAppBackgroundAndWindowMinimize()
    {
        var liquidGlass = new VelaLiquidGlass { Width = 160, Height = 56, BlurRadius = 12, Content = new TextBlock { Text = "Glass" } };
        var glassCard = new VelaGlassCard { Width = 160, Height = 80, BlurRadius = 24, Content = new TextBlock { Text = "Card" } };
        var glassMenu = new VelaGlassMenu { TriggerLabel = "Menu", BlurRadius = 20 };
        var busy = new VelaBusyOverlay { Width = 160, Height = 80, IsBusy = true, BlurRadius = 10, Content = new Border() };

        var panel = new StackPanel { Children = { liquidGlass, glassCard, glassMenu, busy } };
        var window = new Window { Width = 360, Height = 420, Content = panel };
        try
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Show();
            window.UpdateLayout();

            var liquidHost = FindDescendant<Border>(liquidGlass, "PART_BackdropHost");
            var cardHost = FindDescendant<Border>(glassCard, "PART_BlurBackdrop");
            var menuHost = FindDescendant<Border>(glassMenu, "PART_BlurBackdrop");
            var busyHost = FindDescendant<Border>(busy, "PART_Backdrop");

            Assert.NotNull(liquidHost.BackdropEffectCache);
            Assert.NotNull(cardHost.BackdropEffectCache);
            Assert.NotNull(menuHost.BackdropEffectCache);
            Assert.NotNull(busyHost.BackdropEffectCache);

            // Mobile/App background suspension releases all retained GPU backdrop caches.
            VelaAppLifecycle.SetBackgroundSuspended(true);
            Assert.Null(liquidHost.BackdropEffect);
            Assert.Null(liquidHost.BackdropEffectCache);
            Assert.Null(cardHost.BackdropEffect);
            Assert.Null(cardHost.BackdropEffectCache);
            Assert.Null(menuHost.BackdropEffect);
            Assert.Null(menuHost.BackdropEffectCache);
            Assert.Null(busyHost.BackdropEffect);
            Assert.Null(busyHost.BackdropEffectCache);

            // Returning to foreground restores active backdrop caches.
            VelaAppLifecycle.SetBackgroundSuspended(false);
            Assert.NotNull(liquidHost.BackdropEffectCache);
            Assert.NotNull(cardHost.BackdropEffectCache);
            Assert.NotNull(menuHost.BackdropEffectCache);
            Assert.NotNull(busyHost.BackdropEffectCache);

            // Desktop window minimize also releases retained GPU backdrop caches.
            window.WindowState = WindowState.Minimized;
            Assert.Null(liquidHost.BackdropEffectCache);
            Assert.Null(cardHost.BackdropEffectCache);
            Assert.Null(menuHost.BackdropEffectCache);
            Assert.Null(busyHost.BackdropEffectCache);

            window.WindowState = WindowState.Normal;
            Assert.NotNull(liquidHost.BackdropEffectCache);
            Assert.NotNull(cardHost.BackdropEffectCache);
            Assert.NotNull(menuHost.BackdropEffectCache);
            Assert.NotNull(busyHost.BackdropEffectCache);
        }
        finally
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaNavigationView_And_DockBar_ReleaseBackdropOnHideToTrayAndRestoreOnShow()
    {
        var dock = new VelaDockBar { Material = VelaSurfaceMaterial.Frosted };
        dock.Items.Add(new VelaDockItem { Header = "Home" });
        var nav = new VelaNavigationView { PaneVariant = VelaNavigationPaneVariant.Frosted, FrostedBlurRadius = 18 };
        nav.Items.Add(new VelaNavItem { Header = "Discover" });

        var window = new Window
        {
            Width = 800,
            Height = 500,
            Content = new Grid { Children = { nav, dock } }
        };
        try
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Show();
            window.UpdateLayout();

            var navPane = FindDescendant<Border>(nav, "PART_Pane");
            var dockTabs = FindDescendant<Border>(dock, "PART_TabsBackdrop");
            Assert.NotNull(navPane.BackdropEffectCache);
            Assert.NotNull(dockTabs.BackdropEffectCache);

            window.Hide();
            Assert.Null(navPane.BackdropEffectCache);
            Assert.Null(dockTabs.BackdropEffectCache);

            window.Show();
            Assert.NotNull(navPane.BackdropEffectCache);
            Assert.NotNull(dockTabs.BackdropEffectCache);
        }
        finally
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PageDeck_HiddenTabGlass_RemainsSuspendedAfterAppBackgroundRoundTrip()
    {
        var tab0Glass = new VelaLiquidGlass { Width = 140, Height = 52, BlurRadius = 12, Content = new TextBlock { Text = "Tab 0" } };
        var tab1Glass = new VelaLiquidGlass { Width = 140, Height = 52, BlurRadius = 12, Content = new TextBlock { Text = "Tab 1" } };

        var deck = new VelaPageDeck { PageCacheMode = VelaPageCacheMode.KeepAlive };
        var window = new Window { Width = 360, Height = 360, Content = deck };
        try
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Show();
            deck.Activate(0, () => tab0Glass);
            window.UpdateLayout();
            deck.Activate(1, () => tab1Glass);
            window.UpdateLayout();

            var hiddenHost = FindDescendant<Border>(tab0Glass, "PART_BackdropHost");
            var activeHost = FindDescendant<Border>(tab1Glass, "PART_BackdropHost");

            Assert.Null(hiddenHost.BackdropEffectCache);
            Assert.NotNull(activeHost.BackdropEffectCache);

            // Background releases the active tab's glass cache.
            VelaAppLifecycle.SetBackgroundSuspended(true);
            Assert.Null(hiddenHost.BackdropEffectCache);
            Assert.Null(activeHost.BackdropEffectCache);

            // Foreground restores ONLY the active tab; the hidden KeepAlive tab stays released.
            VelaAppLifecycle.SetBackgroundSuspended(false);
            Assert.Null(hiddenHost.BackdropEffect);
            Assert.Null(hiddenHost.BackdropEffectCache);
            Assert.NotNull(activeHost.BackdropEffectCache);
        }
        finally
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Skeleton_Progress_And_SpinnerRing_PauseInBackgroundAndResumeOnForeground()
    {
        var skeleton = new VelaSkeleton { Width = 120, Height = 24, IsLoading = true };
        var progress = new VelaProgress { Width = 160, IsIndeterminate = true };
        var spinner = new VelaSpinnerRing { Width = 24, Height = 24, IsActive = true };

        var window = new Window
        {
            Width = 320,
            Height = 240,
            Content = new StackPanel { Children = { skeleton, progress, spinner } }
        };
        try
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Show();
            window.UpdateLayout();

            Assert.DoesNotContain(":paused", skeleton.Classes);
            Assert.DoesNotContain(":paused", progress.Classes);

            VelaAppLifecycle.SetBackgroundSuspended(true);
            Assert.Contains(":paused", skeleton.Classes);
            Assert.Contains(":paused", progress.Classes);
            Assert.True(GetPrivateField<bool>(spinner, "_renderSuspended"));

            VelaAppLifecycle.SetBackgroundSuspended(false);
            Assert.DoesNotContain(":paused", skeleton.Classes);
            Assert.DoesNotContain(":paused", progress.Classes);
            Assert.False(GetPrivateField<bool>(spinner, "_renderSuspended"));
        }
        finally
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SpringRunner_PausesWhileBackgroundedAndResumesToSettleOnForeground()
    {
        var host = new Border { Width = 100, Height = 100 };
        var window = new Window { Width = 200, Height = 200, Content = host };
        var channel = new SpringChannel(0.0, VelaMotionTokens.Springs.Snappy);
        var ticks = 0;
        var runner = new SpringRunner(host, dt =>
        {
            ticks++;
            return channel.Step(dt);
        });

        try
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Show();

            channel.SetTarget(1.0);
            runner.Wake();
            Assert.True(runner.IsRunning);

            // Suspend immediately: active spring stays registered, no frames advance while suspended.
            VelaAppLifecycle.SetBackgroundSuspended(true);
            var ticksAtSuspend = ticks;
            Dispatcher.UIThread.RunJobs();
            Assert.True(runner.IsRunning);
            Assert.Equal(ticksAtSuspend, ticks);

            // Resume foreground: pump restarts and settles smoothly when frames tick.
            VelaAppLifecycle.SetBackgroundSuspended(false);
            for (var i = 0; i < 60 && runner.IsRunning; i++)
            {
                window.CaptureRenderedFrame();
                Dispatcher.UIThread.RunJobs();
            }

            Assert.True(ticks > ticksAtSuspend);
        }
        finally
        {
            runner.Stop();
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaShaderBackground_SuspendsAndResumesCleanlyWithoutLeaking()
    {
        HeadlessLeakVerifier.AssertCollected(() =>
        {
            var shader = new VelaShaderBackground
            {
                Width = 240,
                Height = 160,
                IsAnimated = true,
                ForceSoftwareRendering = true
            };
            shader.AttachedToVisualTree += (_, _) =>
            {
                VelaAppLifecycle.SetBackgroundSuspended(true);
                VelaAppLifecycle.SetBackgroundSuspended(false);
            };
            return shader;
        }, "VelaShaderBackground_SuspendResume");

        VelaAppLifecycle.SetBackgroundSuspended(false);
    }

    [AvaloniaFact]
    public void VelaLiquidGlass_SuspendsRefractionLensPixelsAlongsideBackdropBlur()
    {
        const int width = 160;
        const int height = 64;
        var glass = new VelaLiquidGlass
        {
            Width = width,
            Height = height,
            BlurRadius = 12,
            CornerRadius = new CornerRadius(24),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var window = new Window
        {
            Width = width,
            Height = height,
            Content = new Grid
            {
                Children =
                {
                    new Border { Background = Brushes.White },
                    new Border { Height = 6, VerticalAlignment = VerticalAlignment.Top, Background = Brushes.Black },
                    glass,
                }
            }
        };

        try
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Show();
            window.UpdateLayout();

            var host = FindDescendant<Border>(glass, "PART_BackdropHost");
            Assert.NotNull(host.BackdropEffect);

            var active = CapturePixels();
            glass.EnableRefraction = false;
            var flat = CapturePixels();
            Assert.True(Green(active, 3) > Green(flat, 3) + 20);
            glass.EnableRefraction = true;
            Assert.Equal(active, CapturePixels());

            // Background suspension must clear BOTH backdrop blur and the retained refraction DrawOp
            // so the lens never refracts an unblurred backdrop while suspended.
            VelaAppLifecycle.SetBackgroundSuspended(true);
            Assert.Null(host.BackdropEffect);
            Assert.Null(host.BackdropEffectCache);
            var suspended = CapturePixels();
            Assert.True(Green(active, 3) > Green(suspended, 3) + 20);

            // Returning to foreground restores both blur and optical refraction.
            VelaAppLifecycle.SetBackgroundSuspended(false);
            Assert.NotNull(host.BackdropEffect);
            Assert.NotNull(host.BackdropEffectCache);
            Assert.Equal(active, CapturePixels());
        }
        finally
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Close();
        }

        static int Green(int[] pixels, int y) => (pixels[y * width + width / 2] >> 8) & 255;

        int[] CapturePixels()
        {
            using var frame = window.CaptureRenderedFrame()!;
            using var locked = frame.Lock();
            var result = new int[width * height];
            for (var y = 0; y < height; y++)
                Marshal.Copy(locked.Address + locked.RowBytes * y, result, y * width, width);
            return result;
        }
    }

    [AvaloniaFact]
    public void VelaAppLifecycle_IgnoresActivatableLifetimeOnDesktop_AndTracksOnMobileAndBrowser()
    {
        Assert.False(VelaAppLifecycle.ShouldAutoTrackActivatableLifetime(isAndroid: false, isIOS: false, isBrowser: false));
        Assert.True(VelaAppLifecycle.ShouldAutoTrackActivatableLifetime(isAndroid: true, isIOS: false, isBrowser: false));
        Assert.True(VelaAppLifecycle.ShouldAutoTrackActivatableLifetime(isAndroid: false, isIOS: true, isBrowser: false));
        Assert.True(VelaAppLifecycle.ShouldAutoTrackActivatableLifetime(isAndroid: false, isIOS: false, isBrowser: true));

        var fakeLifetime = new FakeActivatableLifetime();
        var glass = new VelaLiquidGlass { Width = 160, Height = 56, BlurRadius = 12, Content = new TextBlock { Text = "Glass" } };
        var window = new Window { Width = 240, Height = 120, Content = glass };

        try
        {
            VelaAppLifecycle.SetBackgroundSuspended(false);
            VelaAppLifecycle.ActivatableLifetimeSourceProviderForTests = () => fakeLifetime;

            // Desktop (macOS focus loss sends Deactivated(Background) via applicationDidResignActive:):
            // must NOT suspend or strip glass blur while the window remains visible.
            VelaAppLifecycle.AutoTrackActivatableLifetimeOverrideForTests = () => false;
            window.Show();
            window.UpdateLayout();
            VelaAppLifecycle.RefreshLifetimeHookForTests();

            var host = FindDescendant<Border>(glass, "PART_BackdropHost");
            Assert.NotNull(host.BackdropEffect);

            fakeLifetime.RaiseDeactivated(ActivationKind.Background);
            Assert.False(VelaAppLifecycle.IsBackgroundSuspended);
            Assert.NotNull(host.BackdropEffect);
            Assert.NotNull(host.BackdropEffectCache);

            // Mobile / Browser: automatic IActivatableLifetime tracking stays active.
            VelaAppLifecycle.AutoTrackActivatableLifetimeOverrideForTests = () => true;
            VelaAppLifecycle.RefreshLifetimeHookForTests();

            fakeLifetime.RaiseDeactivated(ActivationKind.Background);
            Assert.True(VelaAppLifecycle.IsBackgroundSuspended);
            Assert.Null(host.BackdropEffect);
            Assert.Null(host.BackdropEffectCache);

            fakeLifetime.RaiseActivated(ActivationKind.Background);
            Assert.False(VelaAppLifecycle.IsBackgroundSuspended);
            Assert.NotNull(host.BackdropEffect);
            Assert.NotNull(host.BackdropEffectCache);
        }
        finally
        {
            VelaAppLifecycle.AutoTrackActivatableLifetimeOverrideForTests = null;
            VelaAppLifecycle.ActivatableLifetimeSourceProviderForTests = null;
            VelaAppLifecycle.RefreshLifetimeHookForTests();
            VelaAppLifecycle.SetBackgroundSuspended(false);
            window.Close();
        }
    }

    private sealed class FakeActivatableLifetime : VelaAppLifecycle.IActivatableLifetimeSource
    {
        public event EventHandler<ActivatedEventArgs>? Activated;
        public event EventHandler<ActivatedEventArgs>? Deactivated;

        public void RaiseActivated(ActivationKind kind) => Activated?.Invoke(this, new ActivatedEventArgs(kind));
        public void RaiseDeactivated(ActivationKind kind) => Deactivated?.Invoke(this, new ActivatedEventArgs(kind));
    }

    private static T FindDescendant<T>(Visual root, string name) where T : Control =>
        Assert.Single(root.GetVisualDescendants().OfType<T>(), c => c.Name == name);

    private static T GetPrivateField<T>(object target, string name)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return (T)field!.GetValue(target)!;
    }
}
