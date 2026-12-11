using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using WayPlot.UI.Forms;

namespace WayPlot.UI.Controls;

/// <summary>
/// The one button styling implementation. Designer buttons are styled through ButtonStyle,
/// which delegates here; code-created buttons can use this class directly. Availability is
/// applied through the existing ButtonAvailability record, so role/state decisions stay in
/// presenters and permission code.
/// </summary>
public sealed class StyledButton : Button
{
    private ButtonKind _kind = ButtonKind.Primary;
    private ToolTip? _ownToolTip;
    private bool _hovered;
    private bool _pressed;

    public StyledButton()
    {
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        ApplyCore(this, _kind);
    }

    /// <summary>The palette this button uses. Primary = navy fill, Secondary = white + navy
    /// outline, Danger = white + red outline, Link = text only.</summary>
    [DefaultValue(ButtonKind.Primary)]
    public ButtonKind Kind
    {
        get => _kind;
        set
        {
            if (_kind == value) return;
            _kind = value;
            ApplyCore(this, value);
        }
    }

    /// <summary>Backward-compatible selector: true maps to Primary, false to Secondary.</summary>
    [DefaultValue(true)]
    public bool Primary
    {
        get => _kind == ButtonKind.Primary;
        set => Kind = value ? ButtonKind.Primary : ButtonKind.Secondary;
    }

    /// <summary>Applies one availability decision to this button, including the disabled reason tooltip.</summary>
    public void ApplyAvailability(ButtonAvailability availability, ToolTip? toolTip = null)
    {
        toolTip ??= _ownToolTip ??= new ToolTip();
        ApplyAvailabilityCore([availability], toolTip);
    }

    internal static void ApplyCore(Button button, bool primary) =>
        ApplyCore(button, primary ? ButtonKind.Primary : ButtonKind.Secondary);

    internal static void ApplyCore(Button button, ButtonKind kind)
    {
        ArgumentNullException.ThrowIfNull(button);

        var height = button.LogicalToDeviceUnits(Theme.ControlHeight);
        var pad = button.LogicalToDeviceUnits(Theme.SpaceMd);

        button.FlatStyle = FlatStyle.Flat;
        button.Font = Theme.BodyBold;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderSize = kind == ButtonKind.Link ? 0 : 1;

        switch (kind)
        {
            case ButtonKind.Primary:
                button.BackColor = Theme.Navy;
                button.ForeColor = Theme.OnDark;
                button.FlatAppearance.BorderColor = Theme.Navy;
                button.FlatAppearance.MouseOverBackColor = Theme.SidebarActive;
                button.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
                break;
            case ButtonKind.Secondary:
                button.BackColor = Theme.Surface;
                button.ForeColor = Theme.TextPrimary;
                button.FlatAppearance.BorderColor = Theme.Border;
                button.FlatAppearance.MouseOverBackColor = Theme.PrimaryTint;
                button.FlatAppearance.MouseDownBackColor = Theme.PrimaryTint;
                break;
            case ButtonKind.Danger:
                button.BackColor = Theme.Surface;
                button.ForeColor = Theme.Danger;
                button.FlatAppearance.BorderColor = Theme.Danger;
                button.FlatAppearance.MouseOverBackColor = Theme.DangerTint;
                button.FlatAppearance.MouseDownBackColor = Theme.DangerTint;
                break;
            case ButtonKind.Link:
                button.BackColor = Theme.Surface;
                button.ForeColor = Theme.Primary;
                button.FlatAppearance.BorderColor = Theme.Surface;   // hidden by BorderSize=0
                button.FlatAppearance.MouseOverBackColor = Theme.PrimaryTint;
                button.FlatAppearance.MouseDownBackColor = Theme.PrimaryTint;
                break;
            case ButtonKind.Navy:
                button.BackColor = Theme.Navy;
                button.ForeColor = Theme.OnDark;
                button.FlatAppearance.BorderColor = Theme.Navy;
                button.FlatAppearance.MouseOverBackColor = Theme.SidebarActive;
                button.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
                break;
        }

        // Designer buttons start at a fixed width; growing to text + padding avoids clipping it.
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(0, height);
        button.Padding = kind == ButtonKind.Link ? Padding.Empty : new Padding(pad, 0, pad, 0);
        button.Cursor = Cursors.Hand;

        button.Invalidate();
    }

    /// <summary>
    /// Gives a row of buttons one width so they line up: each keeps its own text, and the row uses
    /// the widest measured button. Buttons that are not visible are ignored.
    /// </summary>
    public static void AlignWidths(params Button[] buttons)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        var visible = buttons.Where(button => button is { Visible: true }).ToList();
        if (visible.Count == 0) return;

        var width = visible.Max(button => Math.Max(
            button.Width, button.GetPreferredSize(Size.Empty).Width));
        foreach (var button in visible)
        {
            button.AutoSize = false;
            button.Width = width;
        }
    }

    internal static void ApplyAvailabilityCore(IEnumerable<ButtonAvailability> controls, ToolTip toolTip)
    {
        ArgumentNullException.ThrowIfNull(controls);
        ArgumentNullException.ThrowIfNull(toolTip);

        foreach (var control in controls)
        {
            var button = control.Button;
            ApplyCore(button, control.Kind);
            button.Visible = control.Visible;
            button.Enabled = control.Visible && control.Enabled;

            if (!button.Enabled)
            {
                button.BackColor = Theme.DisabledBack;
                button.ForeColor = Theme.DisabledText;
                button.Cursor = Cursors.Default;
                button.FlatAppearance.BorderColor = Theme.Border;
                button.FlatAppearance.MouseOverBackColor = Theme.DisabledBack;
                button.FlatAppearance.MouseDownBackColor = Theme.DisabledBack;

                // A disabled button receives no mouse events, so the parent shows the reason.
                var reason = control.Visible ? control.DisabledReason ?? "Unavailable." : null;
                toolTip.SetToolTip(button, string.Empty);
                if (button.Parent is { } parent)
                    DisabledToolTipTrackers.GetValue(parent, key => new DisabledButtonToolTipTracker(key, toolTip))
                        .SetReason(button, reason);
            }
            else
            {
                button.Cursor = Cursors.Hand;
                toolTip.SetToolTip(button, string.Empty);
                if (button.Parent is { } parent)
                    DisabledToolTipTrackers.GetValue(parent, key => new DisabledButtonToolTipTracker(key, toolTip))
                        .SetReason(button, null);
            }
        }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; _pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left) { _pressed = false; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Paint the corner area with the parent's colour so no square corner shows.
        g.Clear(Parent?.BackColor ?? Theme.Background);

        if (_kind != ButtonKind.Link)
        {
            var back = !Enabled ? Theme.DisabledBack
                : _pressed ? FlatAppearance.MouseDownBackColor
                : _hovered ? FlatAppearance.MouseOverBackColor
                : BackColor;

            using var path = Theme.RoundedPath(
                new Rectangle(0, 0, Width - 1, Height - 1),
                LogicalToDeviceUnits(Theme.ButtonRadius));
            using var brush = new SolidBrush(back);
            g.FillPath(brush, path);

            if (FlatAppearance.BorderSize > 0)
            {
                using var pen = new Pen(FlatAppearance.BorderColor);
                g.DrawPath(pen, path);
            }
        }

        // Honour Padding so callers (for example the nav sidebar) can place glyphs at a known
        // offset inside the button; symmetric padding keeps centred text centred.
        var textBounds = Rectangle.FromLTRB(
            ClientRectangle.Left + Padding.Left,
            ClientRectangle.Top + Padding.Top,
            ClientRectangle.Right - Padding.Right,
            ClientRectangle.Bottom - Padding.Bottom);
        TextRenderer.DrawText(g, Text, Font, textBounds, ForeColor,
            TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextAlignFlags(TextAlign));
    }

    private static TextFormatFlags TextAlignFlags(ContentAlignment align)
    {
        var flags = TextFormatFlags.NoPrefix;
        flags |= align switch
        {
            ContentAlignment.TopLeft or ContentAlignment.MiddleLeft or ContentAlignment.BottomLeft => TextFormatFlags.Left,
            ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => TextFormatFlags.Right,
            _ => TextFormatFlags.HorizontalCenter
        };
        flags |= align switch
        {
            ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => TextFormatFlags.Top,
            ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => TextFormatFlags.Bottom,
            _ => TextFormatFlags.VerticalCenter
        };
        return flags;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ownToolTip?.Dispose();
            _ownToolTip = null;
        }
        base.Dispose(disposing);
    }

    private static readonly ConditionalWeakTable<Control, DisabledButtonToolTipTracker> DisabledToolTipTrackers = new();

    private sealed class DisabledButtonToolTipTracker
    {
        private readonly Control _parent;
        private readonly ToolTip _toolTip;
        private readonly Dictionary<Button, string> _reasons = [];
        private Button? _hoveredButton;

        public DisabledButtonToolTipTracker(Control parent, ToolTip toolTip)
        {
            _parent = parent;
            _toolTip = toolTip;
            _parent.MouseMove += OnParentMouseMove;
            _parent.MouseLeave += OnParentMouseLeave;
        }

        public void SetReason(Button button, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                _reasons.Remove(button);
            else
                _reasons[button] = reason;

            if (_hoveredButton == button)
            {
                _toolTip.Hide(_parent);
                _hoveredButton = null;
            }
        }

        private void OnParentMouseMove(object? sender, MouseEventArgs e)
        {
            var child = _parent.GetChildAtPoint(e.Location, GetChildAtPointSkip.None);
            if (child is Button button && !button.Enabled && _reasons.TryGetValue(button, out var reason))
            {
                if (_hoveredButton != button)
                {
                    var offset = _parent.LogicalToDeviceUnits(Theme.SpaceMd);
                    _toolTip.Show(reason, _parent, e.X + offset, e.Y + offset, 5000);
                    _hoveredButton = button;
                }
                return;
            }

            if (_hoveredButton is not null)
            {
                _toolTip.Hide(_parent);
                _hoveredButton = null;
            }
        }

        private void OnParentMouseLeave(object? sender, EventArgs e)
        {
            _toolTip.Hide(_parent);
            _hoveredButton = null;
        }
    }
}
