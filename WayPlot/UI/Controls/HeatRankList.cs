using System.Drawing.Drawing2D;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;

namespace WayPlot.UI.Controls;

/// <summary>
/// The ranked half of the demand card: the regions with the most inquiries in the period, each with
/// its count and a bar scaled to the busiest one. It reads like the "top 5" table next to a filled
/// map, so an admin sees both where the demand is and which district is winning.
/// </summary>
public sealed class HeatRankList : Control
{
    private const int MaximumRows = 8;

    private readonly Font _heading = new(Theme.BodyBold.FontFamily, Theme.BodyBold.Size, FontStyle.Bold);
    private IReadOnlyList<BiHeatPoint> _points = [];

    public HeatRankList()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        AccessibleName = "Top regions by inquiries";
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
                : string.Join("; ", _points.Take(5).Select(point => $"{point.Label}: {point.Inquiries}"));
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var pad = LogicalToDeviceUnits(Theme.SpaceLg);
        var width = Width - pad * 2;
        if (width <= 0)
            return;

        // A hairline separates the ranking from the map it describes.
        using (var divider = new Pen(Theme.Border))
            g.DrawLine(divider, 0, pad, 0, Height - pad);

        var left = pad + LogicalToDeviceUnits(Theme.SpaceSm);
        width = Math.Max(1, Width - left - pad);
        var y = pad;
        TextRenderer.DrawText(g, "Top regions by inquiries", _heading,
            new Rectangle(left, y, width, LogicalToDeviceUnits(22)), Theme.TextPrimary,
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        y += LogicalToDeviceUnits(24);
        TextRenderer.DrawText(g, "Inquiries in the selected period", Theme.Small,
            new Rectangle(left, y, width, LogicalToDeviceUnits(18)), Theme.TextMuted,
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        y += LogicalToDeviceUnits(28);

        var ranked = _points.OrderByDescending(point => point.Inquiries)
            .ThenBy(point => point.Label, StringComparer.OrdinalIgnoreCase)
            .Take(MaximumRows)
            .ToList();
        if (ranked.Count == 0)
        {
            TextRenderer.DrawText(g, "No inquiries in this period yet.", Theme.Body,
                new Rectangle(left, y, width, LogicalToDeviceUnits(22)), Theme.TextMuted,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            return;
        }

        var max = Math.Max(1, ranked.Max(point => point.Inquiries));
        var available = Height - y - pad;
        var rowHeight = Math.Max(LogicalToDeviceUnits(30),
            Math.Min(LogicalToDeviceUnits(46), available / ranked.Count));
        var barHeight = LogicalToDeviceUnits(8);

        for (var index = 0; index < ranked.Count; index++)
        {
            var point = ranked[index];
            var top = y + index * rowHeight;
            if (top + rowHeight > Height - pad)
                break;

            var valueWidth = TextRenderer.MeasureText($"{point.Inquiries}", Theme.BodyBold).Width;
            var labelWidth = Math.Max(LogicalToDeviceUnits(40), width - valueWidth - LogicalToDeviceUnits(10));
            TextRenderer.DrawText(g, point.Label, Theme.Body,
                new Rectangle(left, top, labelWidth, LogicalToDeviceUnits(20)), Theme.TextPrimary,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, point.Inquiries.ToString(), Theme.BodyBold,
                new Rectangle(left + width - valueWidth, top, valueWidth, LogicalToDeviceUnits(20)),
                Theme.TextPrimary, TextFormatFlags.NoPrefix | TextFormatFlags.Right);

            var barTop = top + LogicalToDeviceUnits(22);
            var track = new Rectangle(left, barTop, width, barHeight);
            using (var background = new SolidBrush(Theme.Canvas))
            using (var path = Theme.RoundedPath(track, barHeight / 2))
                g.FillPath(background, path);

            var barWidth = Math.Max(barHeight, (int)(width * (point.Inquiries / (double)max)));
            using var colour = new SolidBrush(HeatColour(point.Inquiries / (double)max));
            using var fill = Theme.RoundedPath(
                new Rectangle(left, barTop, barWidth, barHeight), barHeight / 2);
            g.FillPath(colour, fill);
        }
    }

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
            _heading.Dispose();
        base.Dispose(disposing);
    }
}
