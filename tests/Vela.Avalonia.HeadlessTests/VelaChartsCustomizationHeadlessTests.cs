using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Vela.Avalonia.Charts;
using Xunit;

// Headless coverage for chart localization hooks: heatmap gutter sizing / Monday-first hover mapping and bar label stride.

namespace Vela.Avalonia.HeadlessTests;

public class VelaChartsCustomizationHeadlessTests
{
    private static readonly string[] ChineseMondayLabels = ["周一", "", "周三", "", "周五", "", "周日"];

    [AvaloniaFact]
    public void Heatmap_DefaultConfiguration_KeepsLegacyGutterAndDesiredWidth()
    {
        var heatmap = new VelaActivityHeatmap { Weeks = 20, CellSize = 13, CellGap = 3.5 };
        var window = new Window { Width = 800, Height = 300, Content = heatmap };
        window.Show();
        window.UpdateLayout();

        Assert.Equal(30.0, heatmap.LeftPad);
        Assert.Equal(32.0 + 20 * 16.5 + 8.0, heatmap.DesiredSize.Width, 1.0); // layout rounding tolerance
        Assert.Equal(24.0 + 7 * 16.5 + 26.0, heatmap.DesiredSize.Height, 1.0);

        window.Close();
    }

    [AvaloniaFact]
    public void Heatmap_ChineseDayLabels_WidenGutterSoLabelsAreNotClipped()
    {
        var heatmap = new VelaActivityHeatmap
        {
            Weeks = 20,
            FirstDayOfWeek = DayOfWeek.Monday,
            DayLabels = ["星期一", "", "星期三", "", "星期五", "", ""],
        };
        var window = new Window { Width = 800, Height = 300, Content = heatmap };
        window.Show();
        window.UpdateLayout();

        Assert.True(heatmap.LeftPad > 30.0, $"Expected gutter to widen for three-glyph CJK labels, got {heatmap.LeftPad}");
        Assert.Equal(heatmap.LeftPad + 2.0 + 20 * 16.5 + 8.0, heatmap.DesiredSize.Width, 1.0); // layout rounding tolerance

        // Clearing custom labels returns to the classic gutter and re-measures.
        heatmap.DayLabels = null;
        window.UpdateLayout();
        Assert.Equal(30.0, heatmap.LeftPad);
        Assert.Equal(32.0 + 20 * 16.5 + 8.0, heatmap.DesiredSize.Width, 1.0); // layout rounding tolerance

        window.Close();
    }

    [AvaloniaFact]
    public void Heatmap_MondayFirst_HoverMapsTodayCellAndUsesFormatters()
    {
        var today = DateTime.Today;
        DateTime? hoveredDate = null;
        var hoveredCount = -1;
        var monthCalls = new List<DateTime>();

        var heatmap = new VelaActivityHeatmap
        {
            Weeks = 12,
            FirstDayOfWeek = DayOfWeek.Monday,
            DayLabels = ChineseMondayLabels,
            HoverHintText = "悬停查看每日播放",
            MonthLabelFormatter = d =>
            {
                monthCalls.Add(d);
                return $"{d.Month}月";
            },
            TooltipFormatter = (d, n) =>
            {
                hoveredDate = d;
                hoveredCount = n;
                return $"{d:M月d日} 播放 {n} 首";
            },
            Entries = [new VelaHeatmapEntry(today, 7)],
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var window = new Window { Width = 800, Height = 300, Content = heatmap };
        window.Show();
        window.UpdateLayout();
        window.CaptureRenderedFrame();

        Assert.NotEmpty(monthCalls);
        Assert.All(monthCalls, d => Assert.Equal(DayOfWeek.Monday, d.DayOfWeek));

        var step = heatmap.CellSize + heatmap.CellGap;
        var row = ((int)today.DayOfWeek + 6) % 7;
        var col = heatmap.Weeks - 1;
        var point = new Point(heatmap.LeftPad + col * step + heatmap.CellSize / 2.0, 22.0 + row * step + heatmap.CellSize / 2.0);
        window.MouseMove(point);
        window.CaptureRenderedFrame();

        Assert.Equal(today, hoveredDate);
        Assert.Equal(7, hoveredCount);

        window.Close();
    }

    [AvaloniaFact]
    public void BarChart_LabelStride_IsCoercedAndRendersWithFormatters()
    {
        var axisCalls = 0;
        var chart = new VelaBarChart
        {
            Width = 600,
            Height = 240,
            LabelStride = 3,
            AxisLabelFormatter = v =>
            {
                axisCalls++;
                return $"{v:0} 首";
            },
            ValueFormatter = v => $"{v:0} 首",
            Data = Enumerable.Range(0, 24).Select(h => new VelaBarDatum($"{h}", h * 2.0)).ToArray(),
        };
        var window = new Window { Width = 700, Height = 300, Content = chart };
        window.Show();
        window.UpdateLayout();
        window.CaptureRenderedFrame();

        Assert.Equal(3, chart.LabelStride);
        Assert.True(axisCalls >= 5, $"Expected Y axis formatter per tick, got {axisCalls} calls");

        chart.SetValue(VelaBarChart.LabelStrideProperty, 0);
        Assert.Equal(1, chart.LabelStride);
        chart.LabelStride = -2;
        Assert.Equal(1, chart.LabelStride);

        window.Close();
    }
}
