using Vela.Avalonia.Charts;
using Xunit;

// Pure-logic coverage for chart localization / customization hooks (heatmap week layout, bar label stride, formatters).

namespace Vela.Avalonia.Tests;

public class VelaChartsCustomizationTests
{
    // ─── VelaActivityHeatmap: grid start ─────────────────────────────────

    [Fact]
    public void Heatmap_GridStart_SundayDefault_MatchesLegacyEndSaturdayFormula()
    {
        var start = new DateTime(2026, 11, 1);
        for (var i = 0; i < 21; i++)
        {
            var today = start.AddDays(i);
            foreach (var weeks in new[] { 4, 26, 36, 53 })
            {
                // Legacy behavior: end on the current week's Saturday, walk back Weeks * 7 - 1 days.
                var endSat = today.AddDays(6 - (int)today.DayOfWeek);
                var legacy = endSat.AddDays(-(weeks * 7 - 1));

                Assert.Equal(legacy, VelaActivityHeatmap.ComputeGridStart(today, weeks, DayOfWeek.Sunday));
            }
        }
    }

    [Fact]
    public void Heatmap_GridStart_Monday_StartsOnMondayAndKeepsTodayInLastColumn()
    {
        var start = new DateTime(2026, 11, 1);
        for (var i = 0; i < 21; i++)
        {
            var today = start.AddDays(i);
            const int weeks = 26;
            var gridStart = VelaActivityHeatmap.ComputeGridStart(today, weeks, DayOfWeek.Monday);

            Assert.Equal(DayOfWeek.Monday, gridStart.DayOfWeek);
            var offset = (today - gridStart).Days;
            Assert.Equal(weeks - 1, offset / 7);
            // Row of today inside the last column: Monday = 0 ... Sunday = 6.
            Assert.Equal(((int)today.DayOfWeek + 6) % 7, offset % 7);
        }
    }

    [Theory]
    [InlineData(2026, 12, 3, 2026, 6, 8)]   // Thursday → Monday of the week 25 weeks earlier
    [InlineData(2026, 12, 6, 2026, 6, 8)]   // Sunday belongs to the week that started on Monday Nov 30
    [InlineData(2026, 12, 7, 2026, 6, 15)]  // Monday starts a new right-most column
    public void Heatmap_GridStart_Monday_KnownDates(int y, int m, int d, int ey, int em, int ed)
    {
        var gridStart = VelaActivityHeatmap.ComputeGridStart(new DateTime(y, m, d), 26, DayOfWeek.Monday);
        Assert.Equal(new DateTime(ey, em, ed), gridStart);
    }

    [Fact]
    public void Heatmap_GridStart_IgnoresTimeOfDay()
    {
        var withTime = new DateTime(2026, 12, 3, 23, 59, 0);
        Assert.Equal(
            VelaActivityHeatmap.ComputeGridStart(withTime.Date, 10, DayOfWeek.Monday),
            VelaActivityHeatmap.ComputeGridStart(withTime, 10, DayOfWeek.Monday));
    }

    // ─── VelaActivityHeatmap: day labels ─────────────────────────────────

    [Fact]
    public void Heatmap_DayLabels_DefaultSundayStart_IsUnchanged()
    {
        Assert.Equal(["", "Mon", "", "Wed", "", "Fri", ""], VelaActivityHeatmap.ResolveDayLabels(null, DayOfWeek.Sunday));
    }

    [Fact]
    public void Heatmap_DayLabels_DefaultMondayStart_FollowsActualWeekdays()
    {
        Assert.Equal(["Mon", "", "Wed", "", "Fri", "", ""], VelaActivityHeatmap.ResolveDayLabels(null, DayOfWeek.Monday));
    }

    [Fact]
    public void Heatmap_DayLabels_CustomAreUsedInRowOrderAndPaddedWhenShort()
    {
        string[] zh = ["周一", "", "周三", "", "周五", "", "周日"];
        Assert.Equal(zh, VelaActivityHeatmap.ResolveDayLabels(zh, DayOfWeek.Monday));

        Assert.Equal(["一", "二", "", "", "", "", ""], VelaActivityHeatmap.ResolveDayLabels(["一", "二"], DayOfWeek.Monday));
    }

    [Fact]
    public void Heatmap_LeftPad_KeepsClassicGutterAndWidensForWideLabels()
    {
        Assert.Equal(30.0, VelaActivityHeatmap.ComputeLeftPad(0));
        Assert.Equal(30.0, VelaActivityHeatmap.ComputeLeftPad(20));
        Assert.Equal(Math.Ceiling(40.5 + 8.0), VelaActivityHeatmap.ComputeLeftPad(40.5));
    }

    // ─── VelaActivityHeatmap: defaults & formatters ─────────────────────

    [Fact]
    public void Heatmap_NewProperties_DefaultsPreserveLegacyBehavior()
    {
        Assert.Null(VelaActivityHeatmap.DayLabelsProperty.GetDefaultValue(typeof(VelaActivityHeatmap)));
        Assert.Equal(DayOfWeek.Sunday, VelaActivityHeatmap.FirstDayOfWeekProperty.GetDefaultValue(typeof(VelaActivityHeatmap)));
        Assert.Null(VelaActivityHeatmap.MonthLabelFormatterProperty.GetDefaultValue(typeof(VelaActivityHeatmap)));
        Assert.Null(VelaActivityHeatmap.TooltipFormatterProperty.GetDefaultValue(typeof(VelaActivityHeatmap)));
        Assert.Null(VelaActivityHeatmap.HoverHintTextProperty.GetDefaultValue(typeof(VelaActivityHeatmap)));
    }

    [Fact]
    public void Heatmap_Tooltip_DefaultsToEnglishAndHonorsFormatter()
    {
        var date = new DateTime(2026, 3, 7);
        Assert.Equal("5 contributions on Mar 07, 2026", VelaActivityHeatmap.FormatTooltip(null, date, 5));
        Assert.Equal("2026年3月7日 · 5 首", VelaActivityHeatmap.FormatTooltip((d, n) => $"{d:yyyy年M月d日} · {n} 首", date, 5));
    }

    // ─── VelaBarChart ───────────────────────────────────────────────────

    [Fact]
    public void BarChart_NewProperties_DefaultsPreserveLegacyBehavior()
    {
        Assert.Equal(1, VelaBarChart.LabelStrideProperty.GetDefaultValue(typeof(VelaBarChart)));
        Assert.Null(VelaBarChart.ValueFormatterProperty.GetDefaultValue(typeof(VelaBarChart)));
        Assert.Null(VelaBarChart.AxisLabelFormatterProperty.GetDefaultValue(typeof(VelaBarChart)));
    }

    [Fact]
    public void BarChart_LabelStride_DefaultDrawsEveryLabel()
    {
        for (var i = 0; i < 24; i++)
            Assert.True(VelaBarChart.ShouldDrawLabel(i, 1, -1));
    }

    [Fact]
    public void BarChart_LabelStride_DrawsEveryNthPlusHovered()
    {
        var visible = Enumerable.Range(0, 24).Where(i => VelaBarChart.ShouldDrawLabel(i, 3, -1)).ToArray();
        Assert.Equal([0, 3, 6, 9, 12, 15, 18, 21], visible);

        var withHover = Enumerable.Range(0, 24).Where(i => VelaBarChart.ShouldDrawLabel(i, 3, 7)).ToArray();
        Assert.Equal([0, 3, 6, 7, 9, 12, 15, 18, 21], withHover);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    public void BarChart_LabelStride_NonPositiveIsTreatedAsOne(int stride)
    {
        Assert.All(Enumerable.Range(0, 10), i => Assert.True(VelaBarChart.ShouldDrawLabel(i, stride, -1)));
    }

    [Fact]
    public void BarChart_Formatters_DefaultToPrefixCompactSuffix()
    {
        Assert.Equal("$1.5k ms", VelaBarChart.FormatValue(null, "$", " ms", 1500));
        Assert.Equal("$1.5k", VelaBarChart.FormatAxisLabel(null, "$", 1500));
        Assert.Equal("42", VelaBarChart.FormatValue(null, string.Empty, string.Empty, 42));
    }

    [Fact]
    public void BarChart_Formatters_HonorCustomDelegates()
    {
        Assert.Equal("12 分钟", VelaBarChart.FormatValue(v => $"{v:0} 分钟", "$", "x", 12));
        Assert.Equal("1.5千", VelaBarChart.FormatAxisLabel(v => $"{v / 1000:0.#}千", "$", 1500));
    }
}
