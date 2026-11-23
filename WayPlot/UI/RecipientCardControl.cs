using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace WayPlot.UI;

/// <summary>
/// A selectable bento card for one commission recipient (or the "All recipients" total). It uses
/// only shared tokens and controls: AvatarBadge for the initial, Labels for the figures and a
/// StatusPill for the PaidNeedsReview warning count. The host owns selection and keyboard
/// navigation; this control only paints the selected state and raises Activated.
/// </summary>
public sealed class RecipientCardControl : RoundedPanel
{
    private readonly AvatarBadge _avatar = new() { BadgeSize = AvatarSize.Medium };
    private readonly Label _name = NewLabel(Theme.BodyBold, Theme.TextPrimary);
    private readonly Label _caption = NewLabel(Theme.Small, Theme.TextMuted);
    private readonly Label _currentCaption = NewLabel(Theme.Small, Theme.TextMuted);
    private readonly Label _currentValue = NewLabel(Theme.Stat, Theme.TextPrimary);
    private readonly Label _pendingCaption = NewLabel(Theme.Small, Theme.TextMuted);
    private readonly Label _pendingValue = NewLabel(Theme.Stat, Theme.Warning);
    private readonly Label _counts = NewLabel(Theme.Small, Theme.TextMuted);
    private readonly StatusPill _warning = new();
    private bool _selected;

    public RecipientCardControl()
    {
        // RoundedPanel is a Panel, so make this card selectable for arrow-key navigation.
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceMd));
        BackColor = Theme.Surface;
        BorderColor = Theme.Border;
        Radius = LogicalToDeviceUnits(Theme.CardRadius);
        MinimumSize = new Size(LogicalToDeviceUnits(280), 0);

        _name.AutoSize = true;
        _currentValue.AutoSize = true;
        _pendingValue.AutoSize = true;
        _warning.Visible = false;

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Theme.Surface,
            ColumnCount = 2,
            RowCount = 8,
            Margin = Padding.Empty
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var row = 0; row < body.RowCount; row++)
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _avatar.Margin = new Padding(0, 0, LogicalToDeviceUnits(Theme.SpaceSm), 0);
        body.Controls.Add(_avatar, 0, 0);
        body.SetRowSpan(_avatar, 2);
        body.Controls.Add(_name, 1, 0);
        body.Controls.Add(_caption, 1, 1);
        body.Controls.Add(_currentCaption, 0, 2);
        body.SetColumnSpan(_currentCaption, 2);
        body.Controls.Add(_currentValue, 0, 3);
        body.SetColumnSpan(_currentValue, 2);
        body.Controls.Add(_pendingCaption, 0, 4);
        body.SetColumnSpan(_pendingCaption, 2);
        body.Controls.Add(_pendingValue, 0, 5);
        body.SetColumnSpan(_pendingValue, 2);
        body.Controls.Add(_counts, 0, 6);
        body.SetColumnSpan(_counts, 2);
        body.Controls.Add(_warning, 0, 7);
        body.SetColumnSpan(_warning, 2);
        Controls.Add(body);

        _currentCaption.Text = "Current commission";
        _pendingCaption.Text = "Pending commission";
        _name.Text = string.Empty;
        _caption.Text = string.Empty;
        _counts.Text = string.Empty;

        // A click on any child must still select the card.
        foreach (Control child in FindChildren(this))
            child.Click += (_, _) => OnClick(EventArgs.Empty);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string PersonName
    {
        get => _avatar.PersonName;
        set
        {
            _avatar.PersonName = value ?? string.Empty;
            _name.Text = string.IsNullOrWhiteSpace(value) ? string.Empty : value;
            AccessibleName = _name.Text;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Caption
    {
        get => _caption.Text;
        set => _caption.Text = value ?? string.Empty;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string CurrentValue
    {
        get => _currentValue.Text;
        set => _currentValue.Text = value ?? string.Empty;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string PendingValue
    {
        get => _pendingValue.Text;
        set => _pendingValue.Text = value ?? string.Empty;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string CountsText
    {
        get => _counts.Text;
        set => _counts.Text = value ?? string.Empty;
    }

    /// <summary>Sets the PaidNeedsReview warning count; zero hides the pill and adds no gap.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int WarningCount
    {
        get => _warning.Visible ? _warningCount : 0;
        set
        {
            _warningCount = value;
            _warning.Visible = value > 0;
            if (value > 0)
                _warning.SetStatus("CommissionStatus", "PaidNeedsReview", $"{value} paid — review");
        }
    }

    private int _warningCount;

    /// <summary>Selected cards use a navy two-pixel outline and a PrimaryTint fill.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            BackColor = value ? Theme.PrimaryTint : Theme.Surface;
            BorderColor = value ? Theme.Navy : Theme.Border;
            Invalidate();
        }
    }

    /// <summary>Raised when the card is clicked or Enter is pressed.</summary>
    public event EventHandler? Activated;

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Activated?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
        {
            Activated?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!_selected || Width <= 2 || Height <= 2) return;
        using var path = Theme.RoundedPath(
            new Rectangle(1, 1, Width - 3, Height - 3), Math.Max(1, Radius - 1));
        using var pen = new Pen(Theme.Navy, LogicalToDeviceUnits(2));
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawPath(pen, path);
    }

    private static Label NewLabel(Font font, Color color) => new()
    {
        AutoSize = true,
        Font = font,
        ForeColor = color,
        Margin = new Padding(0, 0, 0, 4),
        UseMnemonic = false
    };

    private static IEnumerable<Control> FindChildren(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in FindChildren(child))
                yield return nested;
        }
    }
}
