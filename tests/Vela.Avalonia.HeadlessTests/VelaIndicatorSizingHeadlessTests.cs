using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaIndicatorSizingHeadlessTests
{
    [AvaloniaFact]
    public void VelaSegmentedControl_IndicatorGetsFullHeightAndWidth_OnInitialAndDeferredShow()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        var control = new VelaSegmentedControl
        {
            IsVisible = false,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = new[] { "播放页", "桌面" },
            SelectedItem = "播放页",
        };
        var window = new Window { Width = 400, Height = 160, Content = control };
        try
        {
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            control.IsVisible = true;
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var indicator = control.GetVisualDescendants()
                .OfType<Border>()
                .FirstOrDefault(b => b.Name == "PART_Indicator");
            Assert.NotNull(indicator);

            var firstItem = control.ContainerFromIndex(0);
            Assert.NotNull(firstItem);
            Assert.True(firstItem!.Bounds.Width > 20, $"Expected item width > 20, got {firstItem.Bounds.Width}");
            Assert.True(firstItem.Bounds.Height >= 30, $"Expected item height >= 30, got {firstItem.Bounds.Height}");

            Assert.False(double.IsNaN(indicator!.Height), "PART_Indicator.Height should not remain NaN.");
            Assert.InRange(Math.Abs(indicator.Height - firstItem.Bounds.Height), 0.0, 0.5);
            Assert.InRange(Math.Abs(indicator.Width - firstItem.Bounds.Width), 0.0, 0.5);
            Assert.Equal(1.0, indicator.Opacity);
        }
        finally
        {
            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaTabs_IndicatorGetsExpectedWidth_InPillAndUnderlineVariants()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        var tabs = new VelaTabs
        {
            Variant = VelaTabsVariant.Pill,
            ItemsSource = new[]
            {
                new VelaTabItem { Header = "Overview", PageContent = new TextBlock { Text = "A" } },
                new VelaTabItem { Header = "Settings", PageContent = new TextBlock { Text = "B" } },
            },
            SelectedIndex = 0,
        };
        var window = new Window { Width = 480, Height = 240, Content = tabs };
        try
        {
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var indicator = tabs.GetVisualDescendants()
                .OfType<Border>()
                .FirstOrDefault(b => b.Name == "PART_Indicator");
            Assert.NotNull(indicator);

            var firstTab = tabs.ContainerFromIndex(0);
            Assert.NotNull(firstTab);
            Assert.False(double.IsNaN(indicator!.Width), "Pill PART_Indicator.Width should not remain NaN.");
            Assert.InRange(Math.Abs(indicator.Width - firstTab!.Bounds.Width), 0.0, 0.5);

            tabs.Variant = VelaTabsVariant.Underline;
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            Assert.InRange(Math.Abs(indicator.Width - 1.0), 0.0, 1e-3);
            var group = Assert.IsType<TransformGroup>(indicator.RenderTransform);
            var scale = group.Children.OfType<ScaleTransform>().FirstOrDefault();
            Assert.NotNull(scale);
            Assert.InRange(Math.Abs(scale!.ScaleX - firstTab.Bounds.Width), 0.0, 0.5);
        }
        finally
        {
            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaElasticSlider_FillGetsRailWidth_OnInitialLayout()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        var slider = new VelaElasticSlider
        {
            Width = 240,
            Minimum = 0,
            Maximum = 100,
            Value = 50,
        };
        var window = new Window { Width = 320, Height = 120, Content = slider };
        try
        {
            window.Show();
            HeadlessLeakVerifier.FlushLayoutAndRender(window);

            var fill = slider.GetVisualDescendants()
                .OfType<Border>()
                .FirstOrDefault(b => b.Name == "PART_Fill");
            Assert.NotNull(fill);
            Assert.False(double.IsNaN(fill!.Width), "PART_Fill.Width should not remain NaN.");
            Assert.True(fill.Width > 100, $"Expected PART_Fill.Width > 100, got {fill.Width}");
        }
        finally
        {
            window.Content = null;
            window.Close();
            Dispatcher.UIThread.RunJobs();
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }
}
