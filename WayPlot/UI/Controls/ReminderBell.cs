using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace WayPlot.UI.Controls;

/// <summary>
/// The shell header bell: the reminder count at a glance, so the inbox is not a tab somebody has to
/// remember. It is a Button rather than a painted Control so it gets a real accessibility peer,
/// the invoke pattern and Space/Enter activation for free; only the drawing is its own. The count is
/// in the accessible name, so it is never conveyed by colour alone.
/// </summary>
public sealed class ReminderBell : Button
{
    private int _count;
    private bool _hovered;

    public ReminderBell()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = Color.Transparent;
        FlatAppearance.MouseDownBackColor = Color.Transparent;
        UseVisualStyleBackColor = false;
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.PushButton;
        Size = new Size(LogicalToDeviceUnits(34), LogicalToDeviceUnits(34));
        UpdateAccessibility();
    }

    /// <summary>The number shown in the badge. Zero draws no badge at all.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Count
    {
        get => _count;
        set
        {
            var next = Math.Max(0, value);
            if (next == _count) return;
            _count = next;
            UpdateAccessibility();
            Invalidate();
        }
    }

    /// <summary>"9" while it fits, "99+" past the badge's room. Public so the format is testable.</summary>
    public static string BadgeText(int count) =>
        count <= 0 ? string.Empty : count > 99 ? "99+" : count.ToString(CultureInfo.InvariantCulture);

    private void UpdateAccessibility()
    {
        AccessibleName = _count == 0 ? "Reminders, none" : $"Reminders, {_count}";
        AccessibleDescription = "Opens the reminder inbox.";
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Surface);

        if (_hovered || Focused)
        {
            using var back = new SolidBrush(Theme.PrimaryTint);
            g.FillEllipse(back, 0, 0, Width - 1, Height - 1);
        }

        var size = Math.Min(Width, Height);
        var stroke = Math.Max(1.4f, (float)LogicalToDeviceUnits(2));
        var centerX = Width / 2f;
        var domeTop = size * 0.16f;
        var radius = size * 0.22f;
        var rim = size * 0.62f;

        using var pen = new Pen(Theme.TextPrimary, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var ink = new SolidBrush(Theme.TextPrimary);

        // Dome, two sides, the rim line and the clapper: the bell reads at 16 px.
        g.DrawArc(pen, centerX - radius, domeTop, radius * 2, radius * 2, 180, 180);
        g.DrawLine(pen, centerX - radius, domeTop + radius, centerX - radius, rim);
        g.DrawLine(pen, centerX + radius, domeTop + radius, centerX + radius, rim);
        g.DrawLine(pen, centerX - radius * 1.5f, rim, centerX + radius * 1.5f, rim);
        g.FillEllipse(ink, centerX - size * 0.055f, rim + stroke, size * 0.11f, size * 0.11f);

        if (Focused)
        {
            using var focusPen = new Pen(Theme.Primary, stroke) { DashStyle = DashStyle.Dot };
            g.DrawEllipse(focusPen, 1, 1, Width - 3, Height - 3);
        }

        var text = BadgeText(_count);
        if (text.Length == 0) return;

        var textSize = TextRenderer.MeasureText(text, Theme.SmallBold);
        var badgeHeight = Math.Max(LogicalToDeviceUnits(15), textSize.Height - LogicalToDeviceUnits(2));
        var badgeWidth = Math.Max(badgeHeight, textSize.Width + LogicalToDeviceUnits(5));
        var bounds = new Rectangle(Width - badgeWidth - 1, 0, badgeWidth, badgeHeight);

        using var path = RoundedRectangle(bounds, badgeHeight / 2);
        using var badge = new SolidBrush(Theme.Danger);
        g.FillPath(badge, path);
        TextRenderer.DrawText(g, text, Theme.SmallBold, bounds, Theme.OnDark,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (diameter <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
