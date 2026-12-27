using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class Vela035HeadlessTests
{
    [AvaloniaFact]
    public void VelaListAssist_DefaultListBox_AttachesStateAndShowsSelectionIndicator()
    {
        // Deliberately do NOT set any VelaListAssist attached properties (all defaults)
        var list = new ListBox
        {
            Width = 260,
            Height = 200,
            ItemsSource = new[] { "Alpha", "Beta", "Gamma" },
            SelectedIndex = 1,
        };

        var window = new Window { Width = 320, Height = 260, Content = list };
        window.Show();
        window.UpdateLayout();

        Assert.Contains("card", list.Classes);
        Assert.Contains("selection-indicator", list.Classes);

        var items = list.GetRealizedContainers().OfType<ListBoxItem>().ToList();
        Assert.Equal(3, items.Count);
        foreach (var item in items)
            Assert.Contains("selection-indicator", item.Classes);

        var selectedBar = items[1].GetTemplateDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "PART_SelectionBar");
        var unselectedBar = items[0].GetTemplateDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "PART_SelectionBar");
        Assert.NotNull(selectedBar);
        Assert.NotNull(unselectedBar);
        Assert.Equal(1.0, selectedBar!.Opacity, 3);
        Assert.Equal(0.0, unselectedBar!.Opacity, 3);

        window.Close();
    }

    [AvaloniaFact]
    public void VelaBrushTransition_HonorsEnableBrushTransitions_AndUsesPremultipliedSafeDarkAmbientRest()
    {
        var app = Assert.IsType<HeadlessTestApp>(Application.Current);
        var prevTheme = app.RequestedThemeVariant;
        var prevProfile = app.Theme.SurfaceProfile;
        var prevBrushTransitions = VelaMotionOptions.EnableBrushTransitions;

        try
        {
            app.RequestedThemeVariant = ThemeVariant.Dark;
            app.Theme.SurfaceProfile = VelaSurfaceProfile.Ambient;
            VelaMotionOptions.EnableBrushTransitions = true;

            var ghostButton = new Button { Content = "Ghost", Classes = { "ghost" } };
            var settingsRow = new VelaSettingsRow { Title = "Row", IsClickable = true };
            var combo = new ComboBox { ItemsSource = new[] { "One", "Two" }, SelectedIndex = 0 };
            var panel = new StackPanel { Children = { ghostButton, settingsRow, combo } };
            var window = new Window { Width = 400, Height = 300, Content = panel };
            window.Show();
            window.UpdateLayout();

            // Dark Ambient transparent rest brushes are #00FFFFFF (no dark/gray midpoint flash)
            var ghostBorder = ghostButton.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "PART_Border");
            var rowRoot = settingsRow.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "PART_Root");
            Assert.Equal(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Assert.IsAssignableFrom<ISolidColorBrush>(ghostBorder.Background).Color);
            Assert.Equal(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Assert.IsAssignableFrom<ISolidColorBrush>(rowRoot.Background).Color);

            var transitions = ghostBorder.Transitions?.OfType<VelaBrushTransition>().ToList();
            Assert.NotNull(transitions);
            Assert.NotEmpty(transitions!);
            Assert.All(transitions!, t => Assert.True(t.Duration > TimeSpan.Zero));

            // Disabling globally detaches VelaBrushTransition from live hosts while preserving DoubleTransition
            VelaMotionOptions.EnableBrushTransitions = false;
            Assert.All(transitions!, t => Assert.Equal(TimeSpan.Zero, t.Duration));
            Assert.NotNull(ghostBorder.Transitions);
            Assert.Empty(ghostBorder.Transitions!.OfType<VelaBrushTransition>());
            Assert.NotEmpty(ghostBorder.Transitions!.OfType<global::Avalonia.Animation.DoubleTransition>());

            var comboBg = combo.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "Background");
            Assert.Null(comboBg.Transitions);

            // Re-enabling restores VelaBrushTransition entries and configured durations
            VelaMotionOptions.EnableBrushTransitions = true;
            Assert.NotNull(ghostBorder.Transitions);
            Assert.NotEmpty(ghostBorder.Transitions!.OfType<VelaBrushTransition>());
            Assert.NotNull(comboBg.Transitions);
            Assert.NotEmpty(comboBg.Transitions!.OfType<VelaBrushTransition>());
            Assert.All(transitions!, t => Assert.Equal(t.ConfiguredDuration, t.Duration));

            window.Close();
        }
        finally
        {
            VelaMotionOptions.EnableBrushTransitions = prevBrushTransitions;
            app.Theme.SurfaceProfile = prevProfile;
            app.RequestedThemeVariant = prevTheme;
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void VelaTheme_AmbientSurfaceProfile_AppliesAcrossWindowControlsPopupsFlyoutContextMenuAndTray(string variantName)
    {
        var app = Assert.IsType<HeadlessTestApp>(Application.Current);
        var prevTheme = app.RequestedThemeVariant;
        var prevProfile = app.Theme.SurfaceProfile;
        var prevReduced = VelaMotionOptions.ReducedMotion;
        var prevBrushTransitions = VelaMotionOptions.EnableBrushTransitions;

        try
        {
            VelaMotionOptions.ReducedMotion = true;
            VelaMotionOptions.EnableBrushTransitions = false;
            app.RequestedThemeVariant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
            app.Theme.SurfaceProfile = VelaSurfaceProfile.Ambient;

            var combo = new ComboBox { Width = 180, ItemsSource = new[] { "A", "B" }, SelectedIndex = 0 };
            var textBox = new TextBox { Width = 180, Text = "Hello" };
            var toggle = new ToggleSwitch();
            var segmented = new VelaSegmentedControl
            {
                Items =
                {
                    new VelaSegmentedItem { Content = "One" },
                    new VelaSegmentedItem { Content = "Two" },
                },
                SelectedIndex = 0,
            };
            var button = new Button { Content = "Secondary", Classes = { "secondary" } };
            var flyoutPresenter = new FlyoutPresenter { Content = new TextBlock { Text = "Flyout" } };
            var contextMenu = new ContextMenu { Items = { new MenuItem { Header = "Copy" } } };
            button.ContextMenu = contextMenu;

            var window = new Window
            {
                Width = 480,
                Height = 360,
                Content = new StackPanel
                {
                    Spacing = 8,
                    Children = { combo, textBox, toggle, segmented, button, flyoutPresenter },
                },
            };
            window.Show();
            window.UpdateLayout();

            // Window controls get translucent ambient surfaces
            AssertTranslucent(combo.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "Background").Background, "ComboBox");
            AssertTranslucent(textBox.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "PART_Border").Background, "TextBox");
            AssertTranslucent(toggle.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "PART_TrackOff").Background, "ToggleSwitch Track");
            AssertTranslucent(segmented.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "PART_Indicator").Background, "Segmented Indicator");
            AssertTranslucent(button.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "PART_Border").Background, "Secondary Button");

            // FlyoutPresenter gets translucent ambient raised surface
            AssertTranslucent(flyoutPresenter.Background, "FlyoutPresenter");

            // Popup surface inside ComboBox gets translucent ambient raised surface
            combo.IsDropDownOpen = true;
            window.UpdateLayout();
            var popup = combo.GetTemplateDescendants().OfType<Popup>().First(p => p.Name == "PART_Popup");
            var popupSurface = Assert.IsType<VelaPopupSurface>(popup.Child);
            AssertTranslucent(popupSurface.Background, "ComboBox Popup");
            combo.IsDropDownOpen = false;

            // ContextMenu gets translucent ambient raised surface
            contextMenu.Open(button);
            window.UpdateLayout();
            AssertTranslucent(contextMenu.Background, "ContextMenu");
            contextMenu.Close();

            // Tray popup window resolves the same VelaSurfaceRaisedBrush from VelaTheme
            Assert.True(window.TryFindResource("VelaSurfaceRaisedBrush", window.ActualThemeVariant, out var trayRes));
            AssertTranslucent(trayRes as IBrush, "Tray VelaSurfaceRaisedBrush");

            // Switching back to Opaque updates live controls back to opaque
            app.Theme.SurfaceProfile = VelaSurfaceProfile.Opaque;
            window.UpdateLayout();
            Assert.Equal(255, Assert.IsAssignableFrom<ISolidColorBrush>(combo.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "Background").Background).Color.A);
            Assert.Equal(255, Assert.IsAssignableFrom<ISolidColorBrush>(flyoutPresenter.Background).Color.A);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.EnableBrushTransitions = prevBrushTransitions;
            VelaMotionOptions.ReducedMotion = prevReduced;
            app.Theme.SurfaceProfile = prevProfile;
            app.RequestedThemeVariant = prevTheme;
        }
    }

    [AvaloniaFact]
    public void VelaSettingsGroup_DynamicallyTogglesHairlines_WithoutDoubleOrDanglingDividers()
    {
        var r0 = new VelaSettingsRow { Title = "Row 0" };
        var r1 = new VelaSettingsRow { Title = "Row 1" };
        var r2 = new VelaSettingsRow { Title = "Row 2" };
        var r3 = new VelaSettingsRow { Title = "Row 3" };

        var group = new VelaSettingsGroup { Header = "Playback" };
        group.Items.Add(r0);
        group.Items.Add(r1);
        group.Items.Add(r2);
        group.Items.Add(r3);

        var window = new Window { Width = 500, Height = 400, Content = group };
        window.Show();
        window.UpdateLayout();

        var host = group.GetTemplateDescendants().OfType<StackPanel>().First(p => p.Name == "PART_RowsHost");
        var dividers = host.Children.OfType<Border>().ToList();
        Assert.Equal(3, dividers.Count);

        // [V, V, V, V] -> [T, T, T]
        Assert.Equal([true, true, true], dividers.Select(d => d.IsVisible).ToArray());

        // Hide first row: [H, V, V, V] -> [F, T, T] (no leading dangling divider)
        r0.IsVisible = false;
        Assert.Equal([false, true, true], dividers.Select(d => d.IsVisible).ToArray());

        // Hide middle row: [H, V, H, V] -> [F, F, T] (exactly one divider between r1 and r3)
        r2.IsVisible = false;
        Assert.Equal([false, false, true], dividers.Select(d => d.IsVisible).ToArray());

        // Hide last row: [H, V, H, H] -> [F, F, F] (no trailing dangling divider)
        r3.IsVisible = false;
        Assert.Equal([false, false, false], dividers.Select(d => d.IsVisible).ToArray());

        // Hide all rows: [H, H, H, H] -> [F, F, F]
        r1.IsVisible = false;
        Assert.Equal([false, false, false], dividers.Select(d => d.IsVisible).ToArray());

        // Show outer rows only: [V, H, H, V] -> [F, F, T] (single divider between r0 and r3)
        r0.IsVisible = true;
        r3.IsVisible = true;
        Assert.Equal([false, false, true], dividers.Select(d => d.IsVisible).ToArray());

        // Removing an item rebuilds dividers and detaches PropertyChanged listener cleanly
        group.Items.Remove(r1);
        var updatedDividers = host.Children.OfType<Border>().ToList();
        Assert.Equal(2, updatedDividers.Count);
        Assert.Equal([false, true], updatedDividers.Select(d => d.IsVisible).ToArray());
        r1.IsVisible = true; // removed item should not affect remaining dividers
        Assert.Equal([false, true], updatedDividers.Select(d => d.IsVisible).ToArray());

        window.Close();
    }

    [AvaloniaFact]
    public void VelaSettingsRow_CompactBreakpoint_StacksContentOntoSecondRowWhenNarrow()
    {
        var trailing = new ComboBox { Width = 140, ItemsSource = new[] { "High", "Lossless" }, SelectedIndex = 0 };
        var row = new VelaSettingsRow
        {
            Title = "Audio Quality",
            Description = "Choose default streaming bitrate",
            CompactBreakpoint = 480,
            Content = trailing,
        };
        var defaultRow = new VelaSettingsRow
        {
            Title = "Legacy Row",
            Content = new ToggleSwitch(),
        };

        var container = new StackPanel { Children = { row, defaultRow } };
        var window = new Window { Width = 600, Height = 320, Content = container };
        window.Show();
        window.UpdateLayout();

        var textStack = row.GetTemplateDescendants().OfType<StackPanel>().First(p => p.Name == "PART_TextStack");
        var contentPresenter = row.GetTemplateDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_Content");

        // Wide layout (600 >= 480): single row, trailing content to the right
        Assert.DoesNotContain(":compact", row.Classes);
        Assert.DoesNotContain(":compact", defaultRow.Classes);
        Assert.Equal(0, Grid.GetRow(contentPresenter));

        var wideTextOrigin = textStack.TranslatePoint(default, row)!.Value;
        var wideContentOrigin = contentPresenter.TranslatePoint(default, row)!.Value;
        Assert.True(wideContentOrigin.X > wideTextOrigin.X);

        // Narrow layout (360 < 480): :compact active, trailing content stacks onto row 1 below text
        window.Width = 360;
        window.UpdateLayout();

        Assert.Contains(":compact", row.Classes);
        Assert.DoesNotContain(":compact", defaultRow.Classes);
        Assert.Equal(1, Grid.GetRow(contentPresenter));

        var narrowTextBottom = textStack.TranslatePoint(new Point(0, textStack.Bounds.Height), row)!.Value.Y;
        var narrowContentTop = contentPresenter.TranslatePoint(default, row)!.Value.Y;
        Assert.True(narrowContentTop >= narrowTextBottom, $"Expected stacked content Y ({narrowContentTop}) >= text bottom ({narrowTextBottom})");

        // Expanding back above breakpoint restores single-row horizontal layout
        window.Width = 560;
        window.UpdateLayout();
        Assert.DoesNotContain(":compact", row.Classes);
        Assert.Equal(0, Grid.GetRow(contentPresenter));

        window.Close();
    }

    [AvaloniaFact]
    public void VelaWindow_SnapHoverClass_MatchesPointerOverStyleAndAttachesSafely()
    {
        var prevBrushTransitions = VelaMotionOptions.EnableBrushTransitions;
        VelaMotionOptions.EnableBrushTransitions = false;
        try
        {
            var window = new VelaWindow
            {
                Width = 500,
                Height = 320,
                WindowChromeMode = VelaWindowChromeMode.Windows,
                UseCustomTitleBar = true,
                Content = new TextBlock { Text = "Content" },
            };
            window.Show();
            window.UpdateLayout();

            var maxBtn = window.GetTemplateDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_MaximizeButton");
            Assert.NotNull(maxBtn);

            using var attachment = VelaWindow.AttachWindowsSnapLayout(window, maxBtn!);
            Assert.NotNull(attachment);

            var bgBorder = maxBtn!.GetTemplateDescendants().OfType<Border>().First(b => b.Name == "PART_Bg");
            Assert.True(window.TryFindResource("VelaSurfaceMutedBrush", window.ActualThemeVariant, out var hoverBg));
            Assert.True(window.TryFindResource("VelaForegroundBrush", window.ActualThemeVariant, out var hoverFg));

            VelaWindow.ApplySnapHoverClass(maxBtn, true);
            window.UpdateLayout();
            Assert.Equal(hoverBg, bgBorder.Background);
            Assert.Equal(hoverFg, maxBtn.Foreground);

            VelaWindow.ApplySnapHoverClass(maxBtn, false);
            window.UpdateLayout();
            Assert.NotEqual(hoverBg, bgBorder.Background);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.EnableBrushTransitions = prevBrushTransitions;
        }
    }

    [AvaloniaFact]
    public void VelaWindow_HitTestSnapLayoutButton_SkipsDetachedHiddenOverlayAndForeignButtonsWithoutThrowing()
    {
        var detachedButton = new Button { Width = 32, Height = 28 };
        var hiddenOverlayButton = new Button { Width = 32, Height = 28 };
        var hiddenOverlayRoot = new Grid
        {
            IsVisible = false,
            Children =
            {
                new ContentControl
                {
                    Content = new Border
                    {
                        Child = new StackPanel
                        {
                            Children = { hiddenOverlayButton },
                        },
                    },
                },
            },
        };

        var window = new Window
        {
            Width = 480,
            Height = 320,
            Content = hiddenOverlayRoot,
        };
        var otherButton = new Button { Width = 32, Height = 28 };
        var otherWindow = new Window
        {
            Width = 320,
            Height = 200,
            Content = otherButton,
        };

        window.Show();
        window.UpdateLayout();
        otherWindow.Show();
        otherWindow.UpdateLayout();

        try
        {
            // 1. Completely detached button (IsEffectivelyVisible defaults to true in Avalonia 12)
            Assert.False(detachedButton.IsAttachedToVisualTree());
            Assert.True(detachedButton.IsEffectivelyVisible);
            Assert.False(VelaWindow.CanHitTestSnapLayoutButton(window, detachedButton));
            Assert.Equal(0, VelaWindow.HitTestSnapLayoutButton(window, detachedButton, new PixelPoint(10, 10), false, out var isInside, out var handled));
            Assert.False(isInside);
            Assert.False(handled);

            // 2. Button inside an unapplied ContentControl under a hidden ancestor (mirrors NowPlayingView on cold start)
            Assert.False(hiddenOverlayButton.IsAttachedToVisualTree());
            Assert.True(hiddenOverlayButton.IsEffectivelyVisible);
            Assert.False(VelaWindow.CanHitTestSnapLayoutButton(window, hiddenOverlayButton));
            Assert.Equal(0, VelaWindow.HitTestSnapLayoutButton(window, hiddenOverlayButton, new PixelPoint(10, 10), false, out isInside, out handled));
            Assert.False(isInside);
            Assert.False(handled);

            // 3. Button belonging to another TopLevel window
            Assert.True(otherButton.IsAttachedToVisualTree());
            Assert.False(VelaWindow.CanHitTestSnapLayoutButton(window, otherButton));
            Assert.Equal(0, VelaWindow.HitTestSnapLayoutButton(window, otherButton, new PixelPoint(10, 10), false, out isInside, out handled));
            Assert.False(isInside);
            Assert.False(handled);

            // 4. Once overlay becomes visible and ContentControl applies its template, hit-testing works
            hiddenOverlayRoot.IsVisible = true;
            window.UpdateLayout();
            Assert.True(hiddenOverlayButton.IsAttachedToVisualTree());
            Assert.True(VelaWindow.CanHitTestSnapLayoutButton(window, hiddenOverlayButton));

            var centerScreen = hiddenOverlayButton.PointToScreen(
                new Point(hiddenOverlayButton.Bounds.Width / 2, hiddenOverlayButton.Bounds.Height / 2));
            var hitHover = VelaWindow.HitTestSnapLayoutButton(window, hiddenOverlayButton, centerScreen, false, out isInside, out handled);
            Assert.Equal(9, hitHover);
            Assert.True(isInside);
            Assert.True(handled);

            // 5. Non-hit-testable ancestor (e.g. closing fade-out overlay) suppresses hit-test
            hiddenOverlayRoot.IsHitTestVisible = false;
            Assert.False(VelaWindow.CanHitTestSnapLayoutButton(window, hiddenOverlayButton));
            Assert.Equal(0, VelaWindow.HitTestSnapLayoutButton(window, hiddenOverlayButton, centerScreen, false, out isInside, out handled));
            Assert.False(isInside);
            Assert.False(handled);

            // 6. Hiding or detaching after attachment stays safe
            hiddenOverlayRoot.IsHitTestVisible = true;
            hiddenOverlayRoot.IsVisible = false;
            window.UpdateLayout();
            Assert.False(VelaWindow.CanHitTestSnapLayoutButton(window, hiddenOverlayButton));

            window.Content = null;
            window.UpdateLayout();
            Assert.False(hiddenOverlayButton.IsAttachedToVisualTree());
            Assert.Equal(0, VelaWindow.HitTestSnapLayoutButton(window, hiddenOverlayButton, centerScreen, false, out isInside, out handled));
            Assert.False(isInside);
            Assert.False(handled);
        }
        finally
        {
            otherWindow.Close();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaActionSheet_ColumnsGreaterThanOne_UsesUniformGridAndPreservesSingleColumnDefault()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var host = new VelaBottomSheetHost();
            var window = new Window { Width = 640, Height = 360, Content = host };
            window.Show();
            window.UpdateLayout();

            var clicks = 0;
            VelaActionSheetItem[] items =
            [
                new() { Title = "Classic", OnClick = () => clicks += 1 },
                new() { Title = "Pendolo", OnClick = () => clicks += 10 },
                new() { Title = "Fume", OnClick = () => clicks += 100 },
                new() { Title = "Koma", OnClick = () => clicks += 1000 },
            ];

            // Multi-column grid mode (Columns = 4)
            var sheet = new VelaActionSheet { Columns = 4, CancelText = "Cancel" };
            foreach (var item in items)
                sheet.Items.Add(item);

            host.Show(sheet);
            window.UpdateLayout();

            var actionsPanel = sheet.GetTemplateDescendants().OfType<StackPanel>().First(p => p.Name == "PART_Actions");
            var grid = Assert.IsType<UniformGrid>(Assert.Single(actionsPanel.Children));
            Assert.Equal(4, grid.Columns);
            Assert.Equal(4, grid.Children.Count);

            // All 4 tiles sit on the same row horizontally ordered
            var b0 = Assert.IsType<Button>(grid.Children[0]);
            var b1 = Assert.IsType<Button>(grid.Children[1]);
            var b3 = Assert.IsType<Button>(grid.Children[3]);
            var p0 = b0.TranslatePoint(default, grid)!.Value;
            var p1 = b1.TranslatePoint(default, grid)!.Value;
            var p3 = b3.TranslatePoint(default, grid)!.Value;
            Assert.True(p1.X > p0.X && p3.X > p1.X);
            Assert.Equal(p0.Y, p3.Y, 2);

            // Dynamically change to 2 columns -> 2x2 grid
            sheet.Columns = 2;
            window.UpdateLayout();
            var grid2 = Assert.IsType<UniformGrid>(Assert.Single(actionsPanel.Children));
            Assert.Equal(2, grid2.Columns);
            var row0Y = grid2.Children[0].TranslatePoint(default, grid2)!.Value.Y;
            var row1Y = grid2.Children[2].TranslatePoint(default, grid2)!.Value.Y;
            Assert.True(row1Y > row0Y);

            // Clicking a grid tile triggers OnClick and closes host
            var tileCenter = grid2.Children[1].TranslatePoint(new Rect(grid2.Children[1].Bounds.Size).Center, window)!.Value;
            window.MouseDown(tileCenter, MouseButton.Left);
            window.MouseUp(tileCenter, MouseButton.Left);
            Assert.Equal(10, clicks);
            Assert.False(host.IsSheetOpen);

            // Switching back to Columns = 1 restores direct StackPanel vertical buttons
            sheet.Columns = 1;
            host.Show(sheet);
            window.UpdateLayout();
            Assert.Equal(4, actionsPanel.Children.Count);
            Assert.All(actionsPanel.Children, c => Assert.IsType<Button>(c));

            host.Close();
            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaSettingsGroup_WithDynamicRows_DoesNotLeakAfterDetach()
    {
        HeadlessLeakVerifier.AssertControlCollected(() =>
        {
            var group = new VelaSettingsGroup { Header = "Leak Test" };
            group.Items.Add(new VelaSettingsRow { Title = "A", CompactBreakpoint = 480, Content = new ToggleSwitch() });
            group.Items.Add(new VelaSettingsRow { Title = "B", IsVisible = false });
            group.Items.Add(new VelaSettingsRow { Title = "C", CompactBreakpoint = 480, Content = new ComboBox() });
            return group;
        }, exerciseThemeAndAccentSwitch: true, label: "VelaSettingsGroup_Dynamic");
    }

    private static void AssertTranslucent(IBrush? brush, string label)
    {
        var solid = Assert.IsAssignableFrom<ISolidColorBrush>(brush);
        Assert.True(solid.Color.A is > 0 and < 255, $"Expected translucent brush for {label}, got {solid.Color}");
    }
}
