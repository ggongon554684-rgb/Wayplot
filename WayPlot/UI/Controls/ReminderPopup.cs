using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Entities;
using WayPlot.UI.Forms;
using WayPlot.UI.Presentation;

namespace WayPlot.UI.Controls;

/// <summary>
/// The panel the header bell drops down: the few reminders that need attention now, so nothing has to
/// be hunted for in the inbox. A row opens the Actions screen with that reminder already selected, and
/// the footer opens the screen as a whole. Keyboard: Up/Down to move, Enter to open, Esc to close.
/// </summary>
public sealed class ReminderPopup : Form
{
    /// <summary>Five rows is a glance; past that the panel stops being one.</summary>
    public const int MaxRows = 5;

    private const int PanelWidth = 384;
    private const int RowHeight = 48;
    private const int EmptyHeight = 72;

    private readonly ListBox _rows;
    private readonly Label _empty;
    private int _hoverIndex = -1;

    public ReminderPopup(ActionInbox inbox)
    {
        ArgumentNullException.ThrowIfNull(inbox);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        ControlBox = false;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Surface;
        Font = Theme.Body;
        Text = "Reminders";
        KeyPreview = true;
        DoubleBuffered = true;
        Padding = new Padding(LogicalToDeviceUnits(1));

        var items = Recent(inbox.Items, MaxRows);

        var heading = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Font = Theme.Heading,
            ForeColor = Theme.TextPrimary,
            Text = "Reminders",
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var note = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = inbox.Items.Count == 0
                ? "All clear"
                : inbox.Items.Count == items.Count
                    ? $"{items.Count} open"
                    : $"{items.Count} of {inbox.Items.Count}",
            TextAlign = ContentAlignment.MiddleRight,
            UseMnemonic = false
        };

        _rows = new ListBox
        {
            BorderStyle = BorderStyle.None,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = LogicalToDeviceUnits(RowHeight),
            IntegralHeight = false,
            ScrollAlwaysVisible = false,
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            Font = Theme.Body,
            AccessibleName = "Reminders"
        };
        foreach (var item in items)
            _rows.Items.Add(new Row(item));
        _rows.Visible = items.Count > 0;
        _rows.DrawItem += DrawRow;
        _rows.MouseMove += (_, e) => TrackHover(e.Location);
        _rows.MouseLeave += (_, _) => TrackHover(Point.Empty, leave: true);
        _rows.MouseUp += (_, e) => ChooseAt(_rows.IndexFromPoint(e.Location));
        _rows.KeyDown += OnRowsKeyDown;

        _empty = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ForeColor = Theme.TextMuted,
            Text = items.Count == 0
                ? "Nothing needs attention right now."
                : inbox.Items.Count > items.Count
                    ? $"The other {inbox.Items.Count - items.Count} are in the Actions screen."
                    : "Every reminder fits here.",
            TextAlign = ContentAlignment.MiddleCenter,
            UseMnemonic = false,
            Visible = false,
            AccessibleName = "Nothing needs attention right now"
        };

        var openActions = new Button
        {
            AutoSize = false,
            Height = LogicalToDeviceUnits(Theme.ControlHeight),
            Text = "Open Actions",
            Cursor = Cursors.Hand,
            AccessibleName = "Open Actions"
        };
        ButtonStyle.Apply(openActions, ButtonKind.Link);
        openActions.Click += (_, _) =>
        {
            OpenActionsRequested?.Invoke(this, EventArgs.Empty);
            Close();
        };

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Surface,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        openActions.Width = TextRenderer.MeasureText(openActions.Text, openActions.Font).Width
            + LogicalToDeviceUnits(Theme.SpaceLg * 2);
        footer.Controls.Add(openActions);

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        header.Controls.Add(heading, 0, 0);
        header.Controls.Add(note, 1, 0);

        var body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface, Margin = Padding.Empty };
        body.Controls.Add(_rows);
        body.Controls.Add(_empty);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Surface,
            Margin = Padding.Empty,
            Padding = new Padding(
                LogicalToDeviceUnits(Theme.SpaceMd),
                LogicalToDeviceUnits(Theme.SpaceSm),
                LogicalToDeviceUnits(Theme.SpaceMd),
                LogicalToDeviceUnits(Theme.SpaceSm))
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(34)));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(items.Count == 0 ? EmptyHeight : items.Count * RowHeight)));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.ControlHeight + Theme.SpaceSm)));
        root.Controls.Add(header, 0, 0);
        root.Controls.Add(body, 0, 1);
        root.Controls.Add(footer, 0, 2);
        Controls.Add(root);

        var contentHeight = root.RowStyles[0].Height + root.RowStyles[1].Height + root.RowStyles[2].Height;
        ClientSize = new Size(
            LogicalToDeviceUnits(PanelWidth),
            root.Padding.Vertical + Padding.Vertical + LogicalToDeviceUnits(2) + (int)contentHeight);
    }

    /// <summary>Raised with the reminder the user picked; the shell navigates and selects it.</summary>
    public event EventHandler<ActionItem>? ReminderChosen;

    /// <summary>Raised when the user asks for the whole screen instead of one reminder.</summary>
    public event EventHandler? OpenActionsRequested;

    /// <summary>The rows the panel shows: the inbox is already urgent-first, so a slice is the top of it.</summary>
    public static IReadOnlyList<ActionItem> Recent(IReadOnlyList<ActionItem> items, int max = MaxRows)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (max <= 0) return Array.Empty<ActionItem>();
        return items.Count <= max ? items : items.Take(max).ToList();
    }

    /// <summary>Drops the panel under its anchor, right-aligned, and keeps it on the screen.</summary>
    public void ShowBelow(Control anchor, IWin32Window owner)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        var area = Screen.FromControl(anchor).WorkingArea;
        var origin = anchor.PointToScreen(Point.Empty);
        var gap = LogicalToDeviceUnits(Theme.SpaceSm);
        var x = Math.Clamp(origin.X + anchor.Width - Width,
            area.Left + gap, Math.Max(area.Left + gap, area.Right - Width - gap));
        var y = origin.Y + anchor.Height + gap;
        if (y + Height > area.Bottom - gap)
            y = Math.Max(area.Top + gap, origin.Y - Height - gap);

        Location = new Point(x, y);
        Show(owner);
        if (_rows.Visible) _rows.Focus();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ClassStyle |= 0x00020000;   // CS_DROPSHADOW: it has to look like it floats
            return parameters;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        // A click anywhere else dismisses the panel, like any menu.
        if (!IsDisposed && Visible) Close();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Close();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void OnRowsKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode is not (Keys.Enter or Keys.Space)) return;
        var index = _rows.SelectedIndex >= 0 ? _rows.SelectedIndex : 0;
        ChooseAt(index);
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void ChooseAt(int index)
    {
        if (index < 0 || index >= _rows.Items.Count) return;
        if (_rows.Items[index] is not Row row) return;
        ReminderChosen?.Invoke(this, row.Item);
        Close();
    }

    private void TrackHover(Point point, bool leave = false)
    {
        var index = leave ? -1 : _rows.IndexFromPoint(point);
        if (index == _hoverIndex) return;
        _hoverIndex = index;
        _rows.Invalidate();
    }

    // ------------------------------------------------------------------ drawing

    private void DrawRow(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _rows.Items.Count) return;
        if (_rows.Items[e.Index] is not Row row) return;

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var hot = selected || e.Index == _hoverIndex;
        using (var back = new SolidBrush(hot ? Theme.SurfaceHover : Theme.Surface))
            e.Graphics.FillRectangle(back, e.Bounds);

        var item = row.Item;
        var pad = LogicalToDeviceUnits(Theme.SpaceMd);
        var whenText = ReminderText.When(item);
        var whenWidth = TextRenderer.MeasureText(whenText, Theme.SmallBold).Width + pad;
        var lineHeight = TextRenderer.MeasureText("Ag", Theme.BodyBold).Height;
        var top = e.Bounds.Y + (e.Bounds.Height - lineHeight * 2) / 2;
        var textWidth = Math.Max(LogicalToDeviceUnits(40), e.Bounds.Width - pad * 2 - whenWidth);
        var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(e.Graphics, item.ContactName, Theme.BodyBold,
            new Rectangle(e.Bounds.X + pad, top, textWidth, lineHeight), Theme.TextPrimary, flags);
        TextRenderer.DrawText(e.Graphics, row.Caption, Theme.Small,
            new Rectangle(e.Bounds.X + pad, top + lineHeight, textWidth, lineHeight), Theme.TextMuted, flags);
        TextRenderer.DrawText(e.Graphics, whenText, Theme.SmallBold,
            new Rectangle(e.Bounds.Right - pad - whenWidth, e.Bounds.Y, whenWidth, e.Bounds.Height),
            item.IsUrgent ? Theme.Danger : Theme.TextMuted,
            flags | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawLine(pen,
            e.Bounds.X + pad, e.Bounds.Bottom - 1,
            e.Bounds.Right - pad, e.Bounds.Bottom - 1);
    }

    /// <summary>One row. ToString is what a screen reader announces for the list item.</summary>
    private sealed class Row
    {
        public Row(ActionItem item)
        {
            Item = item;
            Caption = string.IsNullOrWhiteSpace(item.ParcelLabel)
                ? ReminderText.KindLabel(item.Kind)
                : $"{ReminderText.KindLabel(item.Kind)}  ·  {item.ParcelLabel}";
        }

        public ActionItem Item { get; }

        public string Caption { get; }

        public override string ToString() => ReminderText.Spoken(Item);
    }
}
