using System.ComponentModel;

namespace WayPlot.UI.Controls;

/// <summary>
/// A generic content card: optional heading plus a docked content panel. It builds on
/// RoundedPanel so there is still one rounded-surface implementation. Screens place their own
/// controls in Content; this control knows nothing about any domain entity.
/// </summary>
public class Card : RoundedPanel
{
    private readonly Label _titleLabel;
    private readonly Panel _content;

    public Card()
    {
        Radius = Theme.CardRadius;
        Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceLg));

        _titleLabel = new Label
        {
            Dock = DockStyle.Top,
            Font = Theme.Heading,
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.Surface,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false,
            // A long title ellipsizes instead of being cut mid-glyph in a narrow card.
            AutoEllipsis = true,
            Height = LogicalToDeviceUnits(40),
            UseMnemonic = false,
            Visible = false
        };
        _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface };

        // A titled card carries a hairline rule along the bottom of its heading band. It is drawn
        // on the heading label because the content panel's opaque fill would cover a line drawn by
        // the card itself, and it uses no extra control, so no existing layout offset moves.
        _titleLabel.Paint += (_, e) =>
        {
            if (string.IsNullOrWhiteSpace(_titleLabel.Text)) return;
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(
                pen, 0, _titleLabel.Height - 1, _titleLabel.Width, _titleLabel.Height - 1);
        };

        Controls.Add(_content);
        Controls.Add(_titleLabel);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Title
    {
        get => _titleLabel.Text;
        set
        {
            _titleLabel.Text = value ?? string.Empty;
            _titleLabel.Visible = !string.IsNullOrWhiteSpace(_titleLabel.Text);
        }
    }

    /// <summary>The host panel for screen content. Always docked Fill.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Panel Content => _content;

    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            base.BackColor = value;
            _titleLabel.BackColor = value;
            _content.BackColor = value;
        }
    }
}
