using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Charts;

public sealed record VelaHeatmapEntry(DateTime Date, int Count);

/// <summary>
/// Port of Arc UI's ActivityHeatmap:
/// Crisp rounded activity grid colored across 5 intensity steps derived live from VelaAccent,
/// with weekday/month labels and an interactive hover readout.
/// </summary>
public class VelaActivityHeatmap : Control
{
    public static readonly StyledProperty<IReadOnlyList<VelaHeatmapEntry>?> EntriesProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, IReadOnlyList<VelaHeatmapEntry>?>(nameof(Entries));

    public static readonly StyledProperty<int> WeeksProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, int>(nameof(Weeks), 26);

    public static readonly StyledProperty<double> CellSizeProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, double>(nameof(CellSize), 13.0);

    public static readonly StyledProperty<double> CellGapProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, double>(nameof(CellGap), 3.5);

    /// <summary>
    /// Seven weekday row labels ordered from <see cref="FirstDayOfWeek"/> downward. Empty strings hide a row label.
    /// When null, English "Mon" / "Wed" / "Fri" labels are placed on their matching rows.
    /// </summary>
    public static readonly StyledProperty<IReadOnlyList<string>?> DayLabelsProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, IReadOnlyList<string>?>(nameof(DayLabels));

    /// <summary>Weekday rendered on the top row of every column. Defaults to Sunday.</summary>
    public static readonly StyledProperty<DayOfWeek> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, DayOfWeek>(nameof(FirstDayOfWeek), DayOfWeek.Sunday);

    /// <summary>Formats the month header for the first day of a column. When null, uses invariant "MMM".</summary>
    public static readonly StyledProperty<Func<DateTime, string>?> MonthLabelFormatterProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, Func<DateTime, string>?>(nameof(MonthLabelFormatter));

    /// <summary>Formats the hover readout from (date, count). When null, uses the English "{n} contributions on MMM dd, yyyy".</summary>
    public static readonly StyledProperty<Func<DateTime, int, string>?> TooltipFormatterProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, Func<DateTime, int, string>?>(nameof(TooltipFormatter));

    /// <summary>Footer hint shown while no cell is hovered. When null, uses the English default hint.</summary>
    public static readonly StyledProperty<string?> HoverHintTextProperty =
        AvaloniaProperty.Register<VelaActivityHeatmap, string?>(nameof(HoverHintText));

    public IReadOnlyList<VelaHeatmapEntry>? Entries { get => GetValue(EntriesProperty); set => SetValue(EntriesProperty, value); }
    public int Weeks { get => GetValue(WeeksProperty); set => SetValue(WeeksProperty, Math.Clamp(value, 4, 53)); }
    public double CellSize { get => GetValue(CellSizeProperty); set => SetValue(CellSizeProperty, Math.Clamp(value, 8.0, 24.0)); }
    public double CellGap { get => GetValue(CellGapProperty); set => SetValue(CellGapProperty, Math.Clamp(value, 1.0, 8.0)); }
    public IReadOnlyList<string>? DayLabels { get => GetValue(DayLabelsProperty); set => SetValue(DayLabelsProperty, value); }
    public DayOfWeek FirstDayOfWeek { get => GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }
    public Func<DateTime, string>? MonthLabelFormatter { get => GetValue(MonthLabelFormatterProperty); set => SetValue(MonthLabelFormatterProperty, value); }
    public Func<DateTime, int, string>? TooltipFormatter { get => GetValue(TooltipFormatterProperty); set => SetValue(TooltipFormatterProperty, value); }
    public string? HoverHintText { get => GetValue(HoverHintTextProperty); set => SetValue(HoverHintTextProperty, value); }

    private static readonly string[] DefaultSundayDayLabels = ["", "Mon", "", "Wed", "", "Fri", ""];
    private const string DefaultHoverHint = "Hover any square to inspect daily activity";
    private const double DayLabelFontSize = 10.5;
    private const double DefaultLeftPad = 30.0;
    private const double DayLabelGap = 8.0;
    private const double TopPad = 22.0;

    private readonly Dictionary<DateTime, int> _lookup = new();
    private int _maxCount = 1;
    private bool _lookupDirty = true;

    private bool _paletteDirty = true;
    private IBrush _mutedBrush = Brushes.Gray;
    private IBrush _fgBrush = Brushes.Black;
    private Pen _hoverPen = new(Brushes.Black, 1.4);
    private readonly SolidColorBrush[] _levelBrushes = new SolidColorBrush[5];

    private int _hoveredCol = -1;
    private int _hoveredRow = -1;
    private DateTime _cachedStart;
    private DateTime _cachedToday;

    private double _leftPad = DefaultLeftPad;
    private bool _leftPadDirty = true;

    static VelaActivityHeatmap()
    {
        AffectsMeasure<VelaActivityHeatmap>(WeeksProperty, CellSizeProperty, CellGapProperty, DayLabelsProperty, FirstDayOfWeekProperty);
        AffectsRender<VelaActivityHeatmap>(EntriesProperty, WeeksProperty, CellSizeProperty, CellGapProperty,
            DayLabelsProperty, FirstDayOfWeekProperty, MonthLabelFormatterProperty, TooltipFormatterProperty, HoverHintTextProperty);
        EntriesProperty.Changed.AddClassHandler<VelaActivityHeatmap>((h, _) => h._lookupDirty = true);
        DayLabelsProperty.Changed.AddClassHandler<VelaActivityHeatmap>((h, _) => h._leftPadDirty = true);
        FirstDayOfWeekProperty.Changed.AddClassHandler<VelaActivityHeatmap>((h, _) => h._leftPadDirty = true);
    }

    /// <summary>
    /// First (top-left) date of the grid: the <paramref name="firstDayOfWeek"/> of the week that is
    /// <paramref name="weeks"/> - 1 weeks before the week containing <paramref name="today"/>,
    /// so today's week always occupies the right-most column.
    /// </summary>
    internal static DateTime ComputeGridStart(DateTime today, int weeks, DayOfWeek firstDayOfWeek)
    {
        var date = today.Date;
        var offset = ((int)date.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        return date.AddDays(-offset - (Math.Max(1, weeks) - 1) * 7);
    }

    /// <summary>
    /// Resolves the seven row labels: custom labels are used as-is (missing entries become empty),
    /// otherwise English "Mon" / "Wed" / "Fri" are placed on the rows matching those weekdays.
    /// </summary>
    internal static string[] ResolveDayLabels(IReadOnlyList<string>? custom, DayOfWeek firstDayOfWeek)
    {
        var result = new string[7];
        for (var r = 0; r < 7; r++)
        {
            if (custom is not null)
            {
                result[r] = r < custom.Count ? custom[r] ?? string.Empty : string.Empty;
                continue;
            }

            var dow = (DayOfWeek)(((int)firstDayOfWeek + r) % 7);
            result[r] = DefaultSundayDayLabels[(int)dow];
        }

        return result;
    }

    /// <summary>Left gutter width: the classic 30px, widened when the widest label (plus a gap) needs more room.</summary>
    internal static double ComputeLeftPad(double maxLabelWidth)
        => maxLabelWidth <= 0 ? DefaultLeftPad : Math.Max(DefaultLeftPad, Math.Ceiling(maxLabelWidth + DayLabelGap));

    internal double LeftPad
    {
        get
        {
            EnsureLeftPad();
            return _leftPad;
        }
    }

    private void EnsureLeftPad()
    {
        if (!_leftPadDirty)
            return;

        _leftPadDirty = false;
        if (DayLabels is null)
        {
            // Built-in English labels always fit the classic gutter; keep it exact for backward compatibility.
            _leftPad = DefaultLeftPad;
            return;
        }

        var maxWidth = 0.0;
        foreach (var label in ResolveDayLabels(DayLabels, FirstDayOfWeek))
        {
            if (string.IsNullOrEmpty(label)) continue;
            maxWidth = Math.Max(maxWidth, ChartPalette.MakeText(label, DayLabelFontSize, Brushes.Gray).WidthIncludingTrailingWhitespace);
        }

        _leftPad = ComputeLeftPad(maxWidth);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _paletteDirty = true;
        ActualThemeVariantChanged += OnRefresh;
        VelaTheme.AccentChanged += OnAccentRefresh;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ActualThemeVariantChanged -= OnRefresh;
        VelaTheme.AccentChanged -= OnAccentRefresh;
    }

    private void OnRefresh(object? sender, EventArgs e)
    {
        _paletteDirty = true;
        InvalidateVisual();
    }

    private void OnAccentRefresh(object? sender, VelaAccent e)
    {
        _paletteDirty = true;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var step = CellSize + CellGap;
        var w = LeftPad + 2.0 + Weeks * step + 8.0;
        var h = 24.0 + 7 * step + 26.0;
        return new Size(w, h);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var pt = e.GetPosition(this);
        var step = CellSize + CellGap;
        var nextCol = -1;
        var nextRow = -1;

        var leftPad = LeftPad;
        var relX = pt.X - leftPad;
        var relY = pt.Y - TopPad;
        if (relX >= 0 && relY >= 0 && step > 0)
        {
            var col = (int)(relX / step);
            var row = (int)(relY / step);
            var inCellX = relX - col * step;
            var inCellY = relY - row * step;
            if (col >= 0 && col < Weeks && row >= 0 && row < 7 && inCellX <= CellSize && inCellY <= CellSize)
            {
                var day = _cachedStart.AddDays(col * 7 + row);
                if (day <= _cachedToday)
                {
                    nextCol = col;
                    nextRow = row;
                }
            }
        }

        if (nextCol != _hoveredCol || nextRow != _hoveredRow)
        {
            _hoveredCol = nextCol;
            _hoveredRow = nextRow;
            InvalidateVisual();
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_hoveredCol >= 0 || _hoveredRow >= 0)
        {
            _hoveredCol = -1;
            _hoveredRow = -1;
            InvalidateVisual();
        }
    }

    private void EnsureLookup()
    {
        if (!_lookupDirty)
            return;

        _lookupDirty = false;
        _lookup.Clear();
        _maxCount = 1;
        if (Entries is not null)
        {
            foreach (var e in Entries)
            {
                var d = e.Date.Date;
                _lookup[d] = e.Count;
                if (e.Count > _maxCount) _maxCount = e.Count;
            }
        }
    }

    private void EnsurePalette()
    {
        if (!_paletteDirty)
            return;

        _paletteDirty = false;
        _mutedBrush = ChartPalette.ResolveBrush(this, "VelaTextMutedBrush", Brushes.Gray);
        _fgBrush = ChartPalette.ResolveBrush(this, "VelaForegroundBrush", Brushes.Black);
        var emptyColor = ChartPalette.ResolveColor(this, "VelaSurfaceMutedColor", Colors.LightGray);
        var accent = ChartPalette.ResolveSeriesColor(this, 0);

        _hoverPen = new Pen(_fgBrush, 1.4);
        _levelBrushes[0] = new SolidColorBrush(emptyColor);
        _levelBrushes[1] = new SolidColorBrush(accent, 0.24);
        _levelBrushes[2] = new SolidColorBrush(accent, 0.48);
        _levelBrushes[3] = new SolidColorBrush(accent, 0.74);
        _levelBrushes[4] = new SolidColorBrush(accent, 1.0);
    }

    public override void Render(DrawingContext context)
    {
        EnsureLookup();
        EnsurePalette();

        var step = CellSize + CellGap;
        var leftPad = LeftPad;
        var firstDay = FirstDayOfWeek;
        var monthFormatter = MonthLabelFormatter;

        // Weekday labels (Mon, Wed, Fri by default)
        var dayLabels = ResolveDayLabels(DayLabels, firstDay);
        for (var r = 0; r < 7; r++)
        {
            if (string.IsNullOrEmpty(dayLabels[r])) continue;
            var ft = ChartPalette.MakeText(dayLabels[r], DayLabelFontSize, _mutedBrush);
            context.DrawText(ft, new Point(0, TopPad + r * step + (CellSize - ft.Height) / 2.0));
        }

        // End on the last day of the current week (Saturday when the week starts on Sunday)
        var today = DateTime.Today;
        var start = ComputeGridStart(today, Weeks, firstDay);
        _cachedToday = today;
        _cachedStart = start;

        var lastMonth = -1;
        var invMax = 4.0 / _maxCount;

        for (var col = 0; col < Weeks; col++)
        {
            var colDate = start.AddDays(col * 7);
            if (colDate.Month != lastMonth)
            {
                lastMonth = colDate.Month;
                var monthText = monthFormatter?.Invoke(colDate) ?? colDate.ToString("MMM", CultureInfo.InvariantCulture);
                var mFt = ChartPalette.MakeText(monthText, 10.5, _mutedBrush);
                context.DrawText(mFt, new Point(leftPad + col * step, 4));
            }

            var x = leftPad + col * step;
            for (var row = 0; row < 7; row++)
            {
                var day = start.AddDays(col * 7 + row);
                if (day > today) continue;

                _lookup.TryGetValue(day, out var count);
                var rect = new Rect(x, TopPad + row * step, CellSize, CellSize);
                var level = count <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(count * invMax), 1, 4);
                var isHovered = _hoveredCol == col && _hoveredRow == row;
                context.DrawRectangle(_levelBrushes[level], isHovered ? _hoverPen : null, new RoundedRect(rect, 3.5));
            }
        }

        // Bottom live readout / legend line
        var footerY = TopPad + 7 * step + 6;
        if (_hoveredCol >= 0 && _hoveredRow >= 0)
        {
            var hoveredDay = start.AddDays(_hoveredCol * 7 + _hoveredRow);
            _lookup.TryGetValue(hoveredDay, out var hoveredCount);
            var text = FormatTooltip(TooltipFormatter, hoveredDay, hoveredCount);
            context.DrawText(ChartPalette.MakeText(text, 11.5, _fgBrush, FontWeight.Medium), new Point(leftPad, footerY));
        }
        else
        {
            context.DrawText(ChartPalette.MakeText(HoverHintText ?? DefaultHoverHint, 11.5, _mutedBrush), new Point(leftPad, footerY));
        }
    }

    /// <summary>Hover readout text: custom formatter when provided, otherwise the classic English sentence.</summary>
    internal static string FormatTooltip(Func<DateTime, int, string>? formatter, DateTime date, int count)
        => formatter?.Invoke(date, count)
           ?? $"{count} contributions on {date.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture)}";
}
