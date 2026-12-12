using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Motion;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaPopupShadowHeadlessTests
{
    [AvaloniaFact]
    public void NativeComboBox_UsesUnclippedPopupShadowAndPreservesTriggerWidth()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var select = new ComboBox
            {
                Width = 180,
                ItemsSource = new[] { "Auto", "100%", "125%", "150%" },
                SelectedIndex = 0,
            };
            var window = new Window
            {
                Width = 400,
                Height = 300,
                Content = new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = select,
                },
            };
            window.Show();
            window.UpdateLayout();

            select.IsDropDownOpen = true;
            window.UpdateLayout();

            var popup = select.GetTemplateDescendants().OfType<Popup>().FirstOrDefault(p => p.Name == "PART_Popup");
            Assert.NotNull(popup);
            Assert.False(popup!.WindowManagerAddShadowHint);
            Assert.Equal(-20.0, popup.HorizontalOffset);
            Assert.Equal(-8.0, popup.VerticalOffset);

            var surface = Assert.IsType<VelaPopupSurface>(popup.Child);
            Assert.Equal(VelaPopupSurface.DefaultShadowMargin, surface.Margin);
            Assert.True(surface.MinWidth >= 180.0, $"Expected surface MinWidth >= 180, got {surface.MinWidth}");
            Assert.True(select.TryFindResource("VelaShadowPopup", select.ActualThemeVariant, out var expectedShadow));
            Assert.Equal(expectedShadow, surface.BoxShadow);

            select.IsDropDownOpen = false;
            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaComboBox_UsesUnclippedPopupShadowAndPreservesTriggerWidth()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var combo = new VelaComboBox
            {
                Width = 220,
                ItemsSource = new[] { "Alpha", "Beta", "Gamma" },
            };
            var window = new Window
            {
                Width = 400,
                Height = 300,
                Content = new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = combo,
                },
            };
            window.Show();
            window.UpdateLayout();

            combo.IsDropDownOpen = true;
            window.UpdateLayout();

            var popup = combo.GetTemplateDescendants().OfType<Popup>().FirstOrDefault(p => p.Name == "PART_Popup");
            Assert.NotNull(popup);
            Assert.False(popup!.WindowManagerAddShadowHint);
            Assert.Equal(-20.0, popup.HorizontalOffset);
            Assert.Equal(-8.0, popup.VerticalOffset);

            var surface = Assert.IsType<VelaPopupSurface>(popup.Child);
            Assert.Equal(VelaPopupSurface.DefaultShadowMargin, surface.Margin);
            Assert.True(surface.MinWidth >= 220.0, $"Expected surface MinWidth >= 220, got {surface.MinWidth}");
            Assert.True(combo.TryFindResource("VelaShadowPopup", combo.ActualThemeVariant, out var expectedShadow));
            Assert.Equal(expectedShadow, surface.BoxShadow);

            combo.IsDropDownOpen = false;
            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaPopover_CompensatesPopupOffsetForPlacement()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var popover = new VelaPopover
            {
                Placement = PlacementMode.BottomEdgeAlignedRight,
                HorizontalOffset = 0,
                VerticalOffset = 6,
                Content = new Button { Content = "Open" },
                PopoverContent = new TextBlock { Text = "Hello" },
            };
            var window = new Window { Width = 400, Height = 300, Content = popover };
            window.Show();
            window.UpdateLayout();

            var popup = popover.GetTemplateDescendants().OfType<Popup>().FirstOrDefault(p => p.Name == "PART_Popup");
            Assert.NotNull(popup);
            Assert.Equal(20.0, popup!.HorizontalOffset);
            Assert.Equal(-8.0, popup.VerticalOffset);

            var surface = Assert.IsType<VelaPopupSurface>(popup.Child);
            Assert.Equal(VelaPopupSurface.DefaultShadowMargin, surface.Margin);

            popover.Placement = PlacementMode.TopEdgeAlignedLeft;
            popover.VerticalOffset = -6;
            Assert.Equal(-20.0, popup.HorizontalOffset);
            Assert.Equal(20.0, popup.VerticalOffset);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaColorPicker_AdaptsHorizontalOffsetWhenPlacementIsOverridden()
    {
        var picker = new VelaColorPicker();
        var window = new Window { Width = 400, Height = 300, Content = picker };
        window.Show();
        window.UpdateLayout();

        var popup = picker.GetTemplateDescendants().OfType<Popup>().FirstOrDefault(p => p.Name == "PART_Popup");
        Assert.NotNull(popup);
        Assert.Equal(-20.0, popup!.HorizontalOffset);
        Assert.Equal(-8.0, popup.VerticalOffset);

        popup.Placement = PlacementMode.BottomEdgeAlignedRight;
        window.UpdateLayout();

        Assert.Equal(20.0, popup.HorizontalOffset);
        Assert.Equal(-8.0, popup.VerticalOffset);

        window.Close();
    }
}
