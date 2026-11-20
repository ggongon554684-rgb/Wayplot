using System.ComponentModel;

namespace WayPlot.UI;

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
            Height = LogicalToDeviceUnits(40),
            Visible = false
        };
        _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface };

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
