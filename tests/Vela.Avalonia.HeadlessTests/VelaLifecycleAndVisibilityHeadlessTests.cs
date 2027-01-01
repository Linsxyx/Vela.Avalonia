using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Charts;
using Vela.Avalonia.Controls;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaLifecycleAndVisibilityHeadlessTests
{
    private sealed record SampleRow(string Name, string Region, string Status, string Owner);

    // ─── 1. Attach / Detach Lifecycle Symmetry ───────────────────────────

    [AvaloniaFact]
    public void VelaAccordionItem_SurvivesDetachAndReattach_TriggerStillToggles()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var item = new VelaAccordionItem
            {
                Header = "Section 1",
                Content = new TextBlock { Text = "Body" },
            };
            var host = new ContentControl { Content = item };
            var window = new Window { Width = 420, Height = 240, Content = host };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                // Detach & reattach (simulates TabControl / VelaPageDeck cached page switch)
                host.Content = null;
                Dispatcher.UIThread.RunJobs();
                host.Content = item;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var trigger = item.GetVisualDescendants().OfType<Button>().First(b => b.Name == "PART_Trigger");
                Assert.False(item.IsExpanded);

                trigger.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.True(item.IsExpanded);

                trigger.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.False(item.IsExpanded);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaAlert_SurvivesDetachAndReattach_DismissButtonStillWorks()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var dismissedCount = 0;
            var alert = new VelaAlert
            {
                Title = "Notice",
                Description = "Reattached alert",
                IsDismissible = true,
            };
            alert.Dismissed += (_, _) => dismissedCount++;

            var host = new ContentControl { Content = alert };
            var window = new Window { Width = 420, Height = 180, Content = host };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                host.Content = null;
                Dispatcher.UIThread.RunJobs();
                host.Content = alert;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var dismissBtn = alert.GetVisualDescendants().OfType<Button>().First(b => b.Name == "PART_DismissButton");
                dismissBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

                Assert.Equal(1, dismissedCount);
                Assert.False(alert.IsVisible);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaSegmentedControl_SurvivesDetachAndReattach_TrackHandlersAndIndicatorStayActive()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var seg = new VelaSegmentedControl
            {
                ItemsSource = new[] { "Day", "Week", "Month" },
                SelectedIndex = 0,
            };
            var host = new ContentControl { Content = seg };
            var window = new Window { Width = 420, Height = 160, Content = host };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                host.Content = null;
                Dispatcher.UIThread.RunJobs();
                Assert.False(GetPrivateField<bool>(seg, "_trackHandlersAttached"));

                host.Content = seg;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.True(GetPrivateField<bool>(seg, "_trackHandlersAttached"));

                var indicator = seg.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Indicator");
                var translate = Assert.IsType<TranslateTransform>(indicator.RenderTransform);
                var x0 = translate.X;

                seg.SelectedIndex = 2;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.True(translate.X > x0, $"Expected indicator X to advance after reattach (x0={x0}, x2={translate.X}).");
                Assert.Equal(1.0, indicator.Opacity, 2);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaDataGrid_SurvivesDetachAndReattach_HorizontalHeaderScrollSyncRemainsActive()
    {
        var grid = new VelaDataGrid
        {
            Width = 360,
            Height = 220,
            ItemsSource = new[]
            {
                new SampleRow("Alpha", "US-East", "Ready", "Team A"),
                new SampleRow("Beta", "EU-West", "Active", "Team B"),
            },
        };
        grid.Columns.Add(new VelaDataGridTextColumn { Header = "Name", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Name });
        grid.Columns.Add(new VelaDataGridTextColumn { Header = "Region", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Region });
        grid.Columns.Add(new VelaDataGridTextColumn { Header = "Status", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Status });
        grid.Columns.Add(new VelaDataGridTextColumn { Header = "Owner", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Owner });

        var host = new ContentControl { Content = grid };
        var window = new Window { Width = 420, Height = 280, Content = host };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // Detach & reattach
            host.Content = null;
            Dispatcher.UIThread.RunJobs();
            host.Content = grid;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var headerScroll = grid.GetVisualDescendants().OfType<ScrollViewer>().First(sv => sv.Name == "PART_HeaderScroll");
            var bodyScroll = GetPrivateField<ScrollViewer?>(grid, "_bodyScroll");
            Assert.NotNull(bodyScroll);

            bodyScroll!.Offset = new Vector(120, 0);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(bodyScroll.Offset.X, headerScroll.Offset.X, 1);
            Assert.True(headerScroll.Offset.X > 10.0, $"Expected synced horizontal scroll offset > 10, got {headerScroll.Offset.X}.");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaTreeTable_SurvivesDetachAndReattach_HorizontalHeaderScrollSyncRemainsActive()
    {
        var table = new VelaTreeTable
        {
            Width = 360,
            Height = 220,
            ItemsSource = new[]
            {
                new SampleRow("Root A", "US-East", "Ready", "Team A"),
                new SampleRow("Root B", "AP-South", "Active", "Team B"),
            },
        };
        table.Columns.Add(new VelaDataGridTextColumn { Header = "Name", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Name });
        table.Columns.Add(new VelaDataGridTextColumn { Header = "Region", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Region });
        table.Columns.Add(new VelaDataGridTextColumn { Header = "Status", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Status });
        table.Columns.Add(new VelaDataGridTextColumn { Header = "Owner", Width = new GridLength(240), ValueSelector = o => ((SampleRow)o).Owner });

        var host = new ContentControl { Content = table };
        var window = new Window { Width = 420, Height = 280, Content = host };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            host.Content = null;
            Dispatcher.UIThread.RunJobs();
            host.Content = table;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var headerScroll = table.GetVisualDescendants().OfType<ScrollViewer>().First(sv => sv.Name == "PART_HeaderScroll");
            var bodyScroll = GetPrivateField<ScrollViewer?>(table, "_bodyScroll");
            Assert.NotNull(bodyScroll);

            bodyScroll!.Offset = new Vector(120, 0);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(bodyScroll.Offset.X, headerScroll.Offset.X, 1);
            Assert.True(headerScroll.Offset.X > 10.0, $"Expected synced horizontal scroll offset > 10, got {headerScroll.Offset.X}.");
        }
        finally
        {
            window.Close();
        }
    }

    // ─── 2. Ancestor Effective-Visibility Suspension & Leak Safety ───────

    [AvaloniaFact]
    public void AncestorHide_PausesSkeletonProgressSpinnerAndShaderBackground_AndResumesOnShow()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = false;
        VelaAppLifecycle.SetBackgroundSuspended(false);
        try
        {
            var skeleton = new VelaSkeleton { Width = 120, Height = 20, IsLoading = true };
            var progress = new VelaProgress { Width = 160, IsIndeterminate = true };
            var spinner = new VelaSpinnerRing { Width = 24, Height = 24, IsActive = true };
            var shader = new VelaShaderBackground
            {
                Width = 160,
                Height = 80,
                IsAnimated = true,
                PauseWhenWindowInactive = false,
                ForceSoftwareRendering = true,
            };

            var innerPanel = new StackPanel { Children = { skeleton, progress, spinner, shader } };
            var outerHost = new Border { Child = innerPanel };
            var window = new Window { Width = 320, Height = 260, Content = outerHost };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.DoesNotContain(":paused", skeleton.Classes);
                Assert.DoesNotContain(":paused", progress.Classes);
                Assert.True(GetPrivateField<bool>(spinner, "_isEffectivelyVisible"));
                Assert.True(InvokePrivateMethod<bool>(shader, "ComputeShouldAnimate"));

                // Hide grandparent container while each child's own IsVisible stays true
                outerHost.IsVisible = false;
                Dispatcher.UIThread.RunJobs();

                Assert.True(skeleton.IsVisible);
                Assert.Contains(":paused", skeleton.Classes);
                Assert.Contains(":paused", progress.Classes);
                Assert.False(GetPrivateField<bool>(spinner, "_isEffectivelyVisible"));
                Assert.False(InvokePrivateMethod<bool>(shader, "ComputeShouldAnimate"));

                // Restore grandparent visibility: all four resume cleanly
                outerHost.IsVisible = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.DoesNotContain(":paused", skeleton.Classes);
                Assert.DoesNotContain(":paused", progress.Classes);
                Assert.True(GetPrivateField<bool>(spinner, "_isEffectivelyVisible"));
                Assert.True(InvokePrivateMethod<bool>(shader, "ComputeShouldAnimate"));
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
            VelaAppLifecycle.SetBackgroundSuspended(false);
        }
    }

    [AvaloniaFact]
    public void VelaEffectiveVisibility_DoesNotLeakDetachedControls()
    {
        HeadlessLeakVerifier.AssertCollected(
            () => new StackPanel
            {
                Children =
                {
                    new VelaSkeleton { Width = 80, Height = 16, IsLoading = true },
                    new VelaProgress { Width = 120, IsIndeterminate = true },
                    new VelaSpinnerRing { Width = 24, Height = 24, IsActive = true },
                },
            },
            nameof(VelaEffectiveVisibility));
    }

    // ─── 3. Complete Subtree IsReducedMotion Closure (XAML & C#) ─────────

    [AvaloniaFact]
    public void SubtreeReducedMotion_GatesPreviouslyUngatedXamlTransitions_WithoutLeakingToUserHeader()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        var prevBrush = VelaMotionOptions.EnableBrushTransitions;
        try
        {
            VelaMotionOptions.ReducedMotion = false;
            VelaMotionOptions.EnableBrushTransitions = true;

            var normalHeaderBorder = new Border { Background = Brushes.Transparent, Child = new TextBlock { Text = "H" } };
            var normalTextBox = new TextBox { Width = 160 };
            var normalToggle = new ToggleSwitch();
            var normalCombo = new ComboBox { Width = 140, ItemsSource = new[] { "A", "B" } };
            var normalAccordion = new VelaAccordionItem { Header = normalHeaderBorder, Content = new TextBlock { Text = "C" } };
            var normalMenuBarItem = new VelaMenuBarItem { Header = "File" };
            var normalTabs = new TabControl { ItemsSource = new[] { new TabItem { Header = "T1" } } };
            var normalSeg = new VelaSegmentedControl { ItemsSource = new[] { "S1", "S2" }, SelectedIndex = 0 };
            var normalDragList = new VelaDragList { Width = 140, Height = 60 };
            var normalGrid = new VelaDataGrid { Width = 200, Height = 100 };
            normalGrid.Columns.Add(new VelaDataGridTextColumn { Header = "Col", ValueSelector = o => o?.ToString() });

            var reducedTextBox = new TextBox { Width = 160 };
            var reducedToggle = new ToggleSwitch();
            var reducedCombo = new ComboBox { Width = 140, ItemsSource = new[] { "A", "B" } };
            var reducedAccordion = new VelaAccordionItem { Header = "H", Content = new TextBlock { Text = "C" } };
            var reducedMenuBarItem = new VelaMenuBarItem { Header = "File" };
            var reducedTabs = new TabControl { ItemsSource = new[] { new TabItem { Header = "T1" } } };
            var reducedSeg = new VelaSegmentedControl { ItemsSource = new[] { "S1", "S2" }, SelectedIndex = 0 };
            var reducedDragList = new VelaDragList { Width = 140, Height = 60 };
            var reducedGrid = new VelaDataGrid { Width = 200, Height = 100 };
            reducedGrid.Columns.Add(new VelaDataGridTextColumn { Header = "Col", ValueSelector = o => o?.ToString() });

            var reducedScope = new StackPanel
            {
                Children =
                {
                    reducedTextBox, reducedToggle, reducedCombo, reducedAccordion, reducedMenuBarItem,
                    reducedTabs, reducedSeg, reducedDragList, reducedGrid,
                },
            };
            VelaMotion.SetIsReducedMotion(reducedScope, true);

            var root = new StackPanel
            {
                Children =
                {
                    normalTextBox, normalToggle, normalCombo, normalAccordion, normalMenuBarItem,
                    normalTabs, normalSeg, normalDragList, normalGrid,
                    reducedScope,
                },
            };

            var window = new Window { Width = 600, Height = 900, Content = root };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                // Normal scope has transitions active
                Assert.NotNull(FindBorder(normalTextBox, "PART_Border").Transitions);
                Assert.NotNull(FindBorder(normalToggle, "PART_TrackOff").Transitions);
                Assert.NotNull(FindBorder(normalToggle, "PART_Thumb").Transitions);
                Assert.NotNull(FindBorder(normalCombo, "Background").Transitions);
                Assert.NotNull(FindBorder(normalAccordion, "PART_TriggerSurface").Transitions);
                Assert.NotNull(FindBorder(normalMenuBarItem, "PART_TriggerBg").Transitions);
                Assert.NotNull(FindBorder(normalDragList, "PART_Root").Transitions);
                Assert.NotNull(normalTabs.GetVisualDescendants().OfType<TabItem>().First().Transitions);
                Assert.NotNull(normalSeg.GetVisualDescendants().OfType<VelaSegmentedItem>().First().Transitions);
                Assert.NotNull(normalGrid.GetVisualDescendants().OfType<Border>().First(b => b.Classes.Contains("vela-table-header-cell")).Transitions);

                // User-provided Border inside VelaAccordionItem.Header must NOT receive leaked trigger transitions
                Assert.Null(normalHeaderBorder.Transitions);

                // Local reduced-motion subtree disables all transitions cleanly
                Assert.Null(FindBorder(reducedTextBox, "PART_Border").Transitions);
                Assert.Null(FindBorder(reducedToggle, "PART_TrackOff").Transitions);
                Assert.Null(FindBorder(reducedToggle, "PART_Thumb").Transitions);
                Assert.Null(FindBorder(reducedCombo, "Background").Transitions);
                Assert.Null(FindBorder(reducedAccordion, "PART_TriggerSurface").Transitions);
                Assert.Null(FindBorder(reducedMenuBarItem, "PART_TriggerBg").Transitions);
                Assert.Null(FindBorder(reducedDragList, "PART_Root").Transitions);
                Assert.Null(reducedTabs.GetVisualDescendants().OfType<TabItem>().First().Transitions);
                Assert.Null(reducedSeg.GetVisualDescendants().OfType<VelaSegmentedItem>().First().Transitions);
                Assert.Null(reducedGrid.GetVisualDescendants().OfType<Border>().First(b => b.Classes.Contains("vela-table-header-cell")).Transitions);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
            VelaMotionOptions.EnableBrushTransitions = prevBrush;
        }
    }

    [AvaloniaFact]
    public void SubtreeReducedMotion_SnapsCSharpControlsWithoutGlobalFlag()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        try
        {
            VelaMotionOptions.ReducedMotion = false;

            var accordionItem = new VelaAccordionItem { Header = "Item", Content = new TextBlock { Text = "Body" } };
            var alert = new VelaAlert { Title = "Notice", IsDismissible = true };
            var progress = new VelaProgress { Width = 160, Value = 10 };
            var busy = new VelaBusyOverlay { Width = 140, Height = 80, IsBusy = false, Content = new Border() };
            var gauge = new VelaGauge { Width = 120, Height = 120, Minimum = 0, Maximum = 100, Value = 20 };

            var reducedScope = new StackPanel
            {
                Children = { accordionItem, alert, progress, busy, gauge },
            };
            VelaMotion.SetIsReducedMotion(reducedScope, true);

            var window = new Window { Width = 420, Height = 520, Content = reducedScope };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                // Accordion chevron snaps immediately to 180 deg without starting runner
                accordionItem.IsExpanded = true;
                var chevronRotate = GetPrivateField<RotateTransform?>(accordionItem, "_chevronRotate");
                Assert.NotNull(chevronRotate);
                Assert.Equal(180.0, chevronRotate!.Angle, 2);
                Assert.False(GetPrivateField<SpringRunner>(accordionItem, "_runner").IsRunning);

                // Alert dismisses immediately without spring height animation
                alert.Dismiss();
                Assert.False(alert.IsVisible);
                Assert.False(GetPrivateField<SpringRunner>(alert, "_runner").IsRunning);

                // Progress snaps immediately to 75% without running spring
                progress.Value = 75;
                Assert.Equal("75%", progress.DisplayPercent);
                Assert.False(GetPrivateField<SpringRunner>(progress, "_runner").IsRunning);

                // BusyOverlay snaps immediately to full opacity without running spring
                busy.IsBusy = true;
                var overlay = busy.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "PART_Overlay");
                Assert.Equal(1.0, overlay.Opacity, 2);
                Assert.False(GetPrivateField<SpringRunner>(busy, "_runner").IsRunning);

                // VelaGauge snaps immediately without running spring
                gauge.Value = 88;
                var valueSpring = GetPrivateField<SpringChannel>(gauge, "_valueSpring");
                Assert.Equal(88.0, valueSpring.Value, 2);
                Assert.False(GetPrivateField<SpringRunner>(gauge, "_runner").IsRunning);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    private static Border FindBorder(Visual root, string name) =>
        root.GetVisualDescendants().OfType<Border>().First(b => b.Name == name);

    private static T GetPrivateField<T>(object target, string name)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return (T)field!.GetValue(target)!;
    }

    private static T InvokePrivateMethod<T>(object target, string name)
    {
        var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        return (T)method!.Invoke(target, null)!;
    }
}
