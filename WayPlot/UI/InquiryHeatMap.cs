using System.Drawing.Drawing2D;
using WayPlot.domain.Contracts;

namespace WayPlot.UI;

/// <summary>
/// A heat map of where buyers are inquiring: each parcel with coordinates is a bubble sized and
/// coloured by how many inquiries it collected in the period. Parcels without coordinates fall back
/// to a ranked bar list, so the information is never lost just because a pin was not dropped.
/// </summary>
public sealed class InquiryHeatMap : Control
{
    private IReadOnlyList<BiHeatPoint> _points = [];
    private readonly Font _labelFont = new("Segoe UI", 8f);
    private readonly Font _smallFont = new("Segoe UI", 7.5f, FontStyle.Regular);

    public InquiryHeatMap()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        AccessibleName = "Where buyers are inquiring";
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<BiHeatPoint> Points
    {
        get => _points;
        set
        {
            _points = value ?? [];
            AccessibleDescription = _points.Count == 0
                ? "No inquiries in this period."
                : string.Join("; ", _points.Take(10).Select(point => $"{point.Label}: {point.Inquiries}"));
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        if (_points.Count == 0)
        {
            DrawCentred(g, "No inquiries in this period yet.");
            return;
        }

        var placed = _points.Where(point => point.Latitude is not null && point.Longitude is not null)
            .ToList();
        var legendHeight = LogicalToDeviceUnits(26);
        var mapBounds = new Rectangle(
            LogicalToDeviceUnits(8), LogicalToDeviceUnits(8),
            Math.Max(1, Width - LogicalToDeviceUnits(16)),
            Math.Max(1, Height - legendHeight - LogicalToDeviceUnits(16)));

        if (placed.Count == 0)
        {
            DrawRanked(g, mapBounds);
        }
        else
        {
            DrawBubbles(g, mapBounds, placed);
        }

        DrawLegend(g, new Rectangle(LogicalToDeviceUnits(8), Height - legendHeight,
            Math.Max(1, Width - LogicalToDeviceUnits(16)), legendHeight));
    }

    private void DrawBubbles(Graphics g, Rectangle bounds, IReadOnlyList<BiHeatPoint> placed)
    {
        var minLat = placed.Min(point => point.Latitude!.Value);
        var maxLat = placed.Max(point => point.Latitude!.Value);
        var minLng = placed.Min(point => point.Longitude!.Value);
        var maxLng = placed.Max(point => point.Longitude!.Value);
        var latSpan = Math.Max(0.0001, maxLat - minLat);
        var lngSpan = Math.Max(0.0001, maxLng - minLng);
        var max = Math.Max(1, placed.Max(point => point.Inquiries));
        var minRadius = LogicalToDeviceUnits(6);
        var maxRadius = LogicalToDeviceUnits(22);

        // A faint grid gives the eye a sense of place without pretending to be a street map.
        using var grid = new Pen(Theme.Border) { DashStyle = DashStyle.Dot };
        for (var step = 1; step < 4; step++)
        {
            var x = bounds.Left + bounds.Width * step / 4;
            var y = bounds.Top + bounds.Height * step / 4;
            g.DrawLine(grid, x, bounds.Top, x, bounds.Bottom);
            g.DrawLine(grid, bounds.Left, y, bounds.Right, y);
        }

        foreach (var point in placed.OrderBy(item => item.Inquiries))
        {
            var x = bounds.Left + (int)((point.Longitude!.Value - minLng) / lngSpan * bounds.Width);
            var y = bounds.Bottom - (int)((point.Latitude!.Value - minLat) / latSpan * bounds.Height);
            var radius = minRadius + (int)((maxRadius - minRadius) * (point.Inquiries / (double)max));
            var colour = HeatColour(point.Inquiries / (double)max);
            var circle = new Rectangle(x - radius, y - radius, radius * 2, radius * 2);

            using var fill = new SolidBrush(Color.FromArgb(170, colour));
            g.FillEllipse(fill, circle);
            using var ring = new Pen(colour, LogicalToDeviceUnits(1));
            g.DrawEllipse(ring, circle);

            if (point.Inquiries >= Math.Max(2, max / 2))
            {
                TextRenderer.DrawText(g, $"{point.Label} ({point.Inquiries})", _labelFont,
                    new Point(x + radius + LogicalToDeviceUnits(3), y - LogicalToDeviceUnits(7)),
                    Theme.TextPrimary, TextFormatFlags.NoPrefix);
            }
        }
    }

    private void DrawRanked(Graphics g, Rectangle bounds)
    {
        // No pins yet: the same demand as a heat grid, so the screen still answers "where" by parcel.
        var captionHeight = LogicalToDeviceUnits(18);
        var grid = new Rectangle(bounds.Left, bounds.Top, bounds.Width,
            Math.Max(1, bounds.Height - captionHeight));
        var columns = Math.Max(2, Math.Min(4, grid.Width / LogicalToDeviceUnits(130)));
        var rows = Math.Max(1, grid.Height / LogicalToDeviceUnits(56));
        var max = Math.Max(1, _points.Max(point => point.Inquiries));
        var shown = _points.Take(columns * rows).ToList();
        var cellWidth = Math.Max(1, grid.Width / columns);
        var cellHeight = Math.Max(1, grid.Height / rows);
        var gap = LogicalToDeviceUnits(4);

        for (var index = 0; index < shown.Count; index++)
        {
            var point = shown[index];
            var cell = new Rectangle(
                grid.Left + index % columns * cellWidth,
                grid.Top + index / columns * cellHeight,
                cellWidth, cellHeight);
            cell.Inflate(-gap, -gap);

            var colour = HeatColour(point.Inquiries / (double)max);
            using var brush = new SolidBrush(Color.FromArgb(210, colour));
            using var path = Theme.RoundedPath(cell, LogicalToDeviceUnits(Theme.CardRadius));
            g.FillPath(brush, path);

            var foreground = colour.GetBrightness() > 0.62f ? Theme.TextPrimary : Color.White;
            var text = new Rectangle(cell.Left + LogicalToDeviceUnits(6), cell.Top + LogicalToDeviceUnits(4),
                Math.Max(1, cell.Width - LogicalToDeviceUnits(12)), cell.Height - LogicalToDeviceUnits(8));
            TextRenderer.DrawText(g, point.Label, _smallFont, text, foreground,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g, $"{point.Inquiries}", _labelFont,
                new Rectangle(cell.Left + LogicalToDeviceUnits(6),
                    cell.Bottom - LogicalToDeviceUnits(22),
                    Math.Max(1, cell.Width - LogicalToDeviceUnits(12)), LogicalToDeviceUnits(18)),
                foreground, TextFormatFlags.NoPrefix | TextFormatFlags.Right);
        }

        TextRenderer.DrawText(g,
            "No parcel pins yet: demand is shown as a heat grid. Drop a pin on a parcel to place it on the map.",
            _smallFont, new Point(bounds.Left, grid.Bottom + LogicalToDeviceUnits(2)), Theme.TextMuted,
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }

    private void DrawLegend(Graphics g, Rectangle bounds)
    {
        var swatch = LogicalToDeviceUnits(10);
        var text = "Fewer inquiries";
        TextRenderer.DrawText(g, text, _smallFont,
            new Point(bounds.Left, bounds.Top + LogicalToDeviceUnits(4)), Theme.TextMuted,
            TextFormatFlags.NoPrefix);
        var start = bounds.Left + TextRenderer.MeasureText(text, _smallFont).Width + LogicalToDeviceUnits(8);
        for (var index = 0; index < 8; index++)
        {
            using var brush = new SolidBrush(HeatColour(index / 7.0));
            g.FillRectangle(brush, start + index * swatch, bounds.Top + LogicalToDeviceUnits(4), swatch, swatch);
        }
        TextRenderer.DrawText(g, "More", _smallFont,
            new Point(start + 8 * swatch + LogicalToDeviceUnits(6), bounds.Top + LogicalToDeviceUnits(4)),
            Theme.TextMuted, TextFormatFlags.NoPrefix);
    }

    private void DrawCentred(Graphics g, string message) =>
        TextRenderer.DrawText(g, message, _smallFont, ClientRectangle, Theme.TextMuted,
            TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

    /// <summary>Cool (few) to hot (many), on the palette's own colours.</summary>
    private static Color HeatColour(double fraction)
    {
        var clamped = Math.Clamp(fraction, 0, 1);
        var from = Theme.Primary;
        var to = Theme.Danger;
        return Color.FromArgb(
            (int)(from.R + (to.R - from.R) * clamped),
            (int)(from.G + (to.G - from.G) * clamped),
            (int)(from.B + (to.B - from.B) * clamped));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _labelFont.Dispose();
            _smallFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
