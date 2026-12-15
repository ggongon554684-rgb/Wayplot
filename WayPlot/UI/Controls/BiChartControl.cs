using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;

namespace WayPlot.UI.Controls;

/// <summary>
/// One reusable dashboard chart. The kind decides the drawing (line, column, stacked column,
/// donut, funnel, horizontal bar) but the data shape is always the same: categories plus series.
/// A click resolves to a category index and raises CategoryClicked so the screen can open the
/// matching drilldown table. No chart library and no NuGet package is used.
/// </summary>
public sealed class BiChartControl : Control
{
    private static readonly Color[] Palette =
    [
        Theme.Navy, Theme.Info, Theme.Success, Theme.Warning, Theme.Viewing, Theme.Danger
    ];

    private readonly List<(Rectangle Bounds, int Index)> _zones = [];
    private BiChart? _chart;
    private int _hoverIndex = -1;

    // Pie and donut hit-testing state, captured during paint.
    private PointF _donutCenter;
    private float _donutOuter;
    private float _donutInner;
    private decimal[] _donutValues = [];

    public BiChartControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Surface;
        Cursor = Cursors.Hand;
        // Focusable so the whole table can be opened from the keyboard, like every other action.
        TabStop = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BiChart? Chart
    {
        get => _chart;
        set
        {
            _chart = value;
            _hoverIndex = -1;
            _donutCenter = PointF.Empty;
            _donutOuter = 0;
            _donutInner = 0;
            _donutValues = [];
            _zones.Clear();
            Invalidate();
        }
    }

    public event EventHandler<int>? CategoryClicked;

    /// <summary>
    /// Raised for a click that lands on no category, and for Enter or Space: the reader wants the
    /// whole chart enlarged with every row behind it.
    /// </summary>
    public event EventHandler? Activated;

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            e.Handled = true;
            Activated?.Invoke(this, EventArgs.Empty);
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Theme.Surface);
        _zones.Clear();
        _donutCenter = PointF.Empty;
        _donutOuter = 0;
        _donutInner = 0;
        _donutValues = [];

        var chart = _chart;
        if (chart is null)
        {
            DrawEmpty(g, "No data.");
            return;
        }

        var pad = LogicalToDeviceUnits(Theme.SpaceMd);
        var subtitleHeight = LogicalToDeviceUnits(18);
        var legendHeight = LogicalToDeviceUnits(20);
        const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                                     TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(g, chart.Subtitle, Theme.Small,
            new Rectangle(pad, pad, Width - pad * 2, subtitleHeight), Theme.TextMuted, left);

        if (chart.IsEmpty)
        {
            DrawEmpty(g, "No data for this filter.");
            return;
        }

        DrawLegend(g, chart, pad, pad + subtitleHeight, out var legendRows);
        // The gap keeps the topmost axis label clear of the legend row above it.
        var top = pad + subtitleHeight + legendRows * legendHeight + LogicalToDeviceUnits(10);
        var bottom = LogicalToDeviceUnits(22);
        // A gutter measured from the widest axis label, so a peso axis is never cut or overlapped.
        var leftGutter = chart.Kind is BiChartKind.HorizontalBar or BiChartKind.Funnel
            ? LogicalToDeviceUnits(96)
            : Math.Max(LogicalToDeviceUnits(48), AxisLabelWidth(g, chart) + LogicalToDeviceUnits(12));
        var plot = new Rectangle(pad + leftGutter, top,
            Math.Max(LogicalToDeviceUnits(80), Width - pad * 2 - leftGutter),
            Math.Max(LogicalToDeviceUnits(60), Height - top - bottom - pad));

        switch (chart.Kind)
        {
            case BiChartKind.Line:
                DrawLine(g, chart, plot);
                break;
            case BiChartKind.Column:
                DrawColumns(g, chart, plot);
                break;
            case BiChartKind.StackedColumn:
                DrawStacked(g, chart, plot);
                break;
            case BiChartKind.Donut:
                DrawDonut(g, chart, plot);
                break;
            case BiChartKind.Funnel:
            case BiChartKind.HorizontalBar:
                DrawRowBars(g, chart, plot);
                break;
        }

    }

    // ---------------------------------------------------------------- drawing

    private void DrawLine(Graphics g, BiChart chart, Rectangle plot)
    {
        var count = chart.Categories.Count;
        var max = AxisMax(chart, chart.Series.SelectMany(series => series.Values).DefaultIfEmpty(0).Max());
        DrawGrid(g, plot, max);

        var step = count <= 1 ? 0 : plot.Width / (double)(count - 1);
        var labelWidth = Math.Max(LogicalToDeviceUnits(60), Widest(g, chart.Categories) + LogicalToDeviceUnits(4));
        var labelEvery = LabelStep(g, chart.Categories, (int)Math.Max(1, step));

        for (var index = 0; index < count; index++)
        {
            var x = count <= 1 ? plot.Left + plot.Width / 2 : (int)Math.Round(plot.Left + index * step);
            if (index % labelEvery != 0) continue;
            TextRenderer.DrawText(g, chart.Categories[index], Theme.Small,
                new Rectangle(x - labelWidth / 2, plot.Bottom + 2, labelWidth, LogicalToDeviceUnits(18)),
                Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);

            var zoneLeft = index == 0 ? plot.Left : (int)Math.Round(x - step / 2);
            var zoneRight = index == count - 1 ? plot.Right : (int)Math.Round(x + step / 2);
            _zones.Add((new Rectangle(zoneLeft, plot.Top, Math.Max(1, zoneRight - zoneLeft), plot.Height), index));
        }

        for (var s = 0; s < chart.Series.Count; s++)
        {
            var series = chart.Series[s];
            using var pen = new Pen(Palette[s % Palette.Length], Math.Max(1.6f, LogicalToDeviceUnits(2)));
            PointF? previous = null;
            for (var index = 0; index < count && index < series.Values.Count; index++)
            {
                var x = count <= 1 ? plot.Left + plot.Width / 2 : plot.Left + index * step;
                var y = plot.Bottom - (double)series.Values[index] / (double)max * plot.Height;
                var point = new PointF((float)x, (float)y);
                if (previous is { } last) g.DrawLine(pen, last, point);
                using var dot = new SolidBrush(Palette[s % Palette.Length]);
                g.FillEllipse(dot, point.X - 3, point.Y - 3, 6, 6);
                previous = point;
            }
        }

        DrawHoverBand(g, plot);
    }

    private void DrawColumns(Graphics g, BiChart chart, Rectangle plot)
    {
        var count = chart.Categories.Count;
        var seriesCount = Math.Max(1, chart.Series.Count);
        var max = AxisMax(chart, Math.Max(1, chart.Series.SelectMany(series => series.Values).DefaultIfEmpty(0).Max()));
        DrawGrid(g, plot, max);

        var group = plot.Width / (double)count;
        var groupWidth = group * 0.62;
        var barWidth = Math.Max(3.0, groupWidth / seriesCount);
        var labelStep = LabelStep(g, chart.Categories, (int)Math.Ceiling(group));

        for (var index = 0; index < count; index++)
        {
            var groupLeft = plot.Left + index * group + (group - groupWidth) / 2;
            for (var s = 0; s < chart.Series.Count; s++)
            {
                var value = index < chart.Series[s].Values.Count ? chart.Series[s].Values[index] : 0;
                var height = (int)Math.Round((double)value / (double)max * plot.Height);
                var bar = new Rectangle((int)Math.Round(groupLeft + s * barWidth), plot.Bottom - height,
                    Math.Max(2, (int)Math.Round(barWidth) - 2), Math.Max(1, height));
                using var brush = new SolidBrush(Palette[s % Palette.Length]);
                g.FillRectangle(brush, bar);
            }

            _zones.Add((new Rectangle((int)groupLeft, plot.Top, Math.Max(1, (int)groupWidth), plot.Height), index));
            if (index % labelStep == 0)
                TextRenderer.DrawText(g, chart.Categories[index], Theme.Small,
                    new Rectangle((int)(plot.Left + index * group), plot.Bottom + 2, (int)Math.Ceiling(group), LogicalToDeviceUnits(18)),
                    Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);

            if (seriesCount == 1 && count <= 8)
            {
                var value = chart.Series[0].Values[index];
                var height = (int)Math.Round((double)value / (double)max * plot.Height);
                TextRenderer.DrawText(g, Compact(value), Theme.Small,
                    new Rectangle((int)(plot.Left + index * group), Math.Max(plot.Top, plot.Bottom - height - LogicalToDeviceUnits(18)),
                        (int)Math.Ceiling(group), LogicalToDeviceUnits(16)),
                    Theme.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
            }
        }

        DrawHoverBand(g, plot);
    }

    private void DrawStacked(Graphics g, BiChart chart, Rectangle plot)
    {
        var count = chart.Categories.Count;
        var max = Math.Max(1m, Enumerable.Range(0, count)
            .Select(index => chart.Series.Sum(series => index < series.Values.Count ? series.Values[index] : 0))
            .DefaultIfEmpty(0)
            .Max());
        DrawGrid(g, plot, max);

        var group = plot.Width / (double)count;
        var barWidth = Math.Max(6.0, Math.Min(LogicalToDeviceUnits(38), group * 0.55));
        var labelStep = LabelStep(g, chart.Categories, (int)Math.Ceiling(group));

        for (var index = 0; index < count; index++)
        {
            var left = (int)Math.Round(plot.Left + index * group + (group - barWidth) / 2);
            var bottom = plot.Bottom;
            for (var s = 0; s < chart.Series.Count; s++)
            {
                var value = index < chart.Series[s].Values.Count ? chart.Series[s].Values[index] : 0;
                if (value == 0) continue;
                var height = Math.Max(1, (int)Math.Round((double)value / (double)max * plot.Height));
                using var brush = new SolidBrush(Palette[s % Palette.Length]);
                g.FillRectangle(brush, left, bottom - height, (int)barWidth, height);
                bottom -= height;
            }

            _zones.Add((new Rectangle((int)Math.Round(plot.Left + index * group), plot.Top,
                Math.Max(1, (int)Math.Ceiling(group)), plot.Height), index));
            if (index % labelStep == 0)
                TextRenderer.DrawText(g, chart.Categories[index], Theme.Small,
                    new Rectangle((int)(plot.Left + index * group), plot.Bottom + 2,
                        (int)Math.Ceiling(group), LogicalToDeviceUnits(18)),
                    Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
        }

        DrawHoverBand(g, plot);
    }

    private void DrawDonut(Graphics g, BiChart chart, Rectangle plot)
    {
        var values = chart.Series[0].Values;
        var total = values.Sum();
        if (total <= 0)
        {
            DrawEmpty(g, "No data for this filter.");
            return;
        }

        // The legend needs a readable column, so the ring shrinks instead of pushing the legend off
        // the card at the narrowest two-column width.
        var radius = DonutRadius(plot, DeviceDpi / 96f);
        var center = new PointF(plot.Left + radius + LogicalToDeviceUnits(6), plot.Top + plot.Height / 2f);
        _donutCenter = center;
        _donutOuter = radius;
        _donutInner = radius * 0.58f;
        _donutValues = values.ToArray();

        var bounds = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
        var start = -90f;
        for (var index = 0; index < values.Count; index++)
        {
            var sweep = (float)(values[index] / total * 360m);
            if (sweep <= 0) continue;
            using var brush = new SolidBrush(Palette[index % Palette.Length]);
            g.FillPie(brush, bounds.X, bounds.Y, bounds.Width, bounds.Height, start, sweep);
            start += sweep;
        }

        // The hole carries the total, so the ring reads as one figure rather than a slice contest.
        using (var hole = new SolidBrush(Theme.Surface))
            g.FillEllipse(hole, center.X - _donutInner, center.Y - _donutInner,
                _donutInner * 2, _donutInner * 2);

        TextRenderer.DrawText(g, total.ToString("N0"), Theme.Heading,
            new Rectangle((int)(center.X - _donutInner), (int)(center.Y - LogicalToDeviceUnits(14)),
                (int)(_donutInner * 2), LogicalToDeviceUnits(20)),
            Theme.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // Legend column on the right: swatch, label, value. The value stays next to its label
        // instead of riding the card edge, where it reads as a stray number far from its name.
        var legendLeft = (int)(center.X + radius + LogicalToDeviceUnits(16));
        var rowHeight = LogicalToDeviceUnits(22);
        var valueWidth = LogicalToDeviceUnits(46);
        var valueRight = Math.Min(plot.Right, legendLeft + LogicalToDeviceUnits(230));
        var legendWidth = valueRight - legendLeft - valueWidth;

        var maxRows = Math.Max(1, plot.Height / rowHeight);
        for (var index = 0; index < values.Count && index < maxRows; index++)
        {
            var top = plot.Top + index * rowHeight;
            using var swatch = new SolidBrush(Palette[index % Palette.Length]);
            g.FillRectangle(swatch, legendLeft, top + LogicalToDeviceUnits(5), LogicalToDeviceUnits(10), LogicalToDeviceUnits(10));
            TextRenderer.DrawText(g, chart.Categories[index], Theme.Small,
                new Rectangle(legendLeft + LogicalToDeviceUnits(16), top,
                    Math.Max(LogicalToDeviceUnits(40), legendWidth - LogicalToDeviceUnits(16)), rowHeight),
                Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, values[index].ToString("N0"), Theme.SmallBold,
                new Rectangle(valueRight - valueWidth, top, valueWidth, rowHeight),
                Theme.TextPrimary, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Funnel and horizontal-bar share one row renderer: label left, bar, value right.</summary>
    private void DrawRowBars(Graphics g, BiChart chart, Rectangle plot)
    {
        var values = chart.Series[0].Values;
        var count = values.Count;
        var max = Math.Max(1m, values.DefaultIfEmpty(0).Max());
        var rowHeight = plot.Height / (double)count;
        var labelLeft = plot.Left - LogicalToDeviceUnits(94);
        // The value sits in its own gutter to the right of the bar track, so a full-width bar can
        // never push its own label past the plot and off the card.
        var valueGutter = LogicalToDeviceUnits(72);
        var barTrack = Math.Max(LogicalToDeviceUnits(40), plot.Width - valueGutter);

        for (var index = 0; index < count; index++)
        {
            var top = (int)Math.Round(plot.Top + index * rowHeight);
            var barHeight = Math.Max(LogicalToDeviceUnits(12), (int)(rowHeight * 0.6));
            var width = (int)Math.Round((double)values[index] / (double)max * barTrack);
            var bar = new Rectangle(plot.Left, top + (int)((rowHeight - barHeight) / 2), Math.Max(2, width), barHeight);
            using (var brush = new SolidBrush(Palette[index % Palette.Length]))
            using (var path = Theme.RoundedPath(bar, Theme.TileRadius))
                g.FillPath(brush, path);

            TextRenderer.DrawText(g, Compact(values[index]), Theme.SmallBold,
                new Rectangle(plot.Left + barTrack + LogicalToDeviceUnits(6), top,
                    Math.Max(LogicalToDeviceUnits(24), valueGutter - LogicalToDeviceUnits(6)), (int)rowHeight),
                Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                                   TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, chart.Categories[index], Theme.Small,
                new Rectangle(labelLeft, top, LogicalToDeviceUnits(88), (int)rowHeight),
                Theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            _zones.Add((new Rectangle(labelLeft, top, plot.Width + LogicalToDeviceUnits(94),
                Math.Max(1, (int)rowHeight)), index));
        }
    }

    /// <summary>Draws every labelStep-th category label when a slot is narrower than its text.</summary>
    private int LabelStep(Graphics g, IReadOnlyList<string> labels, int slotWidth)
    {
        if (labels.Count == 0) return 1;
        return Math.Max(1,
            (int)Math.Ceiling((Widest(g, labels) + LogicalToDeviceUnits(6)) / (double)Math.Max(1, slotWidth)));
    }

    /// <summary>Width of the widest label in the set, measured with the caption font.</summary>
    private static int Widest(Graphics g, IReadOnlyList<string> labels) =>
        labels.Count == 0 ? 0 : labels.Max(label => TextRenderer.MeasureText(g, label, Theme.Small).Width);

    /// <summary>Radius of the donut ring, leaving a readable legend column on its right.</summary>
    public static float DonutRadius(Rectangle plot, float scale = 1f)
    {
        var legendReserve = 110 * scale;
        var byHeight = plot.Height / 2.0 - 4 * scale;
        var byWidth = (plot.Width - legendReserve - 68 * scale) / 2.0;
        return (float)Math.Max(30 * scale, Math.Min(byHeight, byWidth));
    }

    /// <summary>Width of the widest axis value label, so the plot never overlaps its own axis.</summary>
    private int AxisLabelWidth(Graphics g, BiChart chart)
    {
        var stacked = chart.Categories.Count == 0
            ? 0m
            : Enumerable.Range(0, chart.Categories.Count)
                .Select(index => chart.Series.Sum(series =>
                    index < series.Values.Count ? series.Values[index] : 0))
                .DefaultIfEmpty(0)
                .Max();
        var max = chart.Kind == BiChartKind.StackedColumn
            ? stacked
            : chart.Series.SelectMany(series => series.Values).DefaultIfEmpty(0).Max();
        return TextRenderer.MeasureText(g, Compact(AxisMax(chart, max)), Theme.Small).Width;
    }

    private void DrawGrid(Graphics g, Rectangle plot, decimal max)
    {
        using var grid = new Pen(Theme.Border);
        const int lines = 4;
        // A small integer scale repeats an axis value once rounded (0, 1, 1, 2, 2), so a value
        // already printed is not printed again; the grid line still shows.
        string? previous = null;
        for (var line = 0; line <= lines; line++)
        {
            var y = plot.Bottom - (int)Math.Round(plot.Height * (double)line / lines);
            g.DrawLine(grid, plot.Left, y, plot.Right, y);
            var label = Compact(max * line / lines);
            if (label == previous) continue;
            previous = label;
            TextRenderer.DrawText(g, label, Theme.Small,
                new Rectangle(0, y - LogicalToDeviceUnits(9), plot.Left - LogicalToDeviceUnits(6), LogicalToDeviceUnits(18)),
                Theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    private int DrawLegend(Graphics g, BiChart chart, int pad, int top, out int rows)
    {
        rows = 0;
        if (chart.Kind == BiChartKind.Donut || chart.Series.Count == 0) return 0;
        var x = pad;
        foreach (var (series, index) in chart.Series.Select((series, index) => (series, index)))
        {
            using var swatch = new SolidBrush(Palette[index % Palette.Length]);
            g.FillRectangle(swatch, x, top + LogicalToDeviceUnits(5), LogicalToDeviceUnits(10), LogicalToDeviceUnits(10));
            var text = series.Name;
            var width = TextRenderer.MeasureText(g, text, Theme.Small).Width;
            TextRenderer.DrawText(g, text, Theme.Small,
                new Rectangle(x + LogicalToDeviceUnits(14), top, width + 2, LogicalToDeviceUnits(20)),
                Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            x += LogicalToDeviceUnits(14) + width + LogicalToDeviceUnits(14);
        }
        rows = 1;
        return x - pad;
    }

    private void DrawHoverBand(Graphics g, Rectangle plot)
    {
        if (_hoverIndex < 0) return;
        var zone = _zones.FirstOrDefault(item => item.Index == _hoverIndex);
        if (zone.Bounds.IsEmpty) return;
        using var brush = new SolidBrush(Color.FromArgb(26, Theme.Primary));
        g.FillRectangle(brush, zone.Bounds.Left, plot.Top, zone.Bounds.Width, plot.Height);
    }

    private void DrawEmpty(Graphics g, string text)
    {
        TextRenderer.DrawText(g, text, Theme.Small,
            new Rectangle(LogicalToDeviceUnits(Theme.SpaceMd), LogicalToDeviceUnits(Theme.SpaceLg) + LogicalToDeviceUnits(18),
                Width - LogicalToDeviceUnits(Theme.SpaceMd) * 2, Height - LogicalToDeviceUnits(Theme.SpaceLg)),
            Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private decimal AxisMax(BiChart chart, decimal max)
    {
        if (max <= 0) return 1;
        if (!chart.IsMoney) return Math.Max(1, Math.Ceiling(max));
        var magnitude = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)max)));
        return Math.Ceiling(max / magnitude) * magnitude;
    }

    private string Compact(decimal value)
    {
        if (_chart?.IsMoney != true) return value.ToString("N0");
        return value switch
        {
            >= 1_000_000m => "₱" + (value / 1_000_000m).ToString("0.#") + "M",
            >= 1_000m => "₱" + (value / 1_000m).ToString("0.#") + "k",
            _ => "₱" + value.ToString("N0")
        };
    }

    // ---------------------------------------------------------------- interaction

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTest(e.Location);
        if (index == _hoverIndex) return;
        _hoverIndex = index;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex < 0) return;
        _hoverIndex = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left && Chart is { } && HitTest(e.Location) < 0)
        {
            // A click that names no category asks for the whole picture, not one bar.
            Activated?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        var index = HitTest(e.Location);
        if (index >= 0) CategoryClicked?.Invoke(this, index);
    }

    private int HitTest(Point point)
    {
        var chart = _chart;
        if (chart is null) return -1;
        if (chart.Kind == BiChartKind.Donut)
            return DonutSliceAt(point, _donutCenter, _donutOuter, _donutInner, _donutValues);

        foreach (var (bounds, index) in _zones)
            if (bounds.Contains(point))
                return index;
        return -1;
    }

    /// <summary>Category under an x position in a horizontal plot (line, column, stacked).</summary>
    public static int CategoryAtX(Rectangle plot, int count, int x)
    {
        if (count <= 0 || plot.Width <= 0 || x < plot.Left || x > plot.Right) return -1;
        var width = plot.Width / (double)count;
        return Math.Clamp((int)((x - plot.Left) / width), 0, count - 1);
    }

    /// <summary>Row under a y position in a vertical plot (funnel, horizontal bar).</summary>
    public static int RowAtY(Rectangle plot, int count, int y)
    {
        if (count <= 0 || plot.Height <= 0 || y < plot.Top || y > plot.Bottom) return -1;
        var height = plot.Height / (double)count;
        return Math.Clamp((int)((y - plot.Top) / height), 0, count - 1);
    }

    /// <summary>Slice under a point in a pie or donut, or -1 outside its painted area.</summary>
    public static int DonutSliceAt(
        Point point,
        PointF center,
        float outerRadius,
        float innerRadius,
        IReadOnlyList<decimal> values)
    {
        if (values.Count == 0 || outerRadius <= 0) return -1;
        var dx = point.X - center.X;
        var dy = point.Y - center.Y;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < innerRadius || distance > outerRadius) return -1;

        var total = values.Sum();
        if (total <= 0) return -1;

        var angle = Math.Atan2(dy, dx) * 180 / Math.PI;
        var fromTop = (angle + 90 + 360) % 360;
        var cumulative = 0m;
        for (var index = 0; index < values.Count; index++)
        {
            cumulative += values[index] / total * 360m;
            if (fromTop <= (double)cumulative) return index;
        }
        return values.Count - 1;
    }
}
