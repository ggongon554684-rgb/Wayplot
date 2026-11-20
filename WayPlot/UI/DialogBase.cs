using System.ComponentModel;

namespace WayPlot.UI;

/// <summary>
/// Shared chrome for modal dialogs: a heading, a content host and a right-aligned footer.
/// Concrete dialogs decide their own fields and actions; no domain type is referenced here.
/// </summary>
public abstract class DialogBase : Form
{
    private readonly Label _heading = new()
    {
        Dock = DockStyle.Fill,
        Font = Theme.Heading,
        ForeColor = Theme.TextPrimary,
        TextAlign = ContentAlignment.MiddleLeft
    };

    protected DialogBase()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = Theme.Body;
        MinimumSize = new Size(LogicalToDeviceUnits(520), LogicalToDeviceUnits(320));

        var padding = LogicalToDeviceUnits(Theme.SpaceLg);
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Padding = new Padding(padding),
            Margin = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.TopBarHeight - Theme.SpaceMd)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(48)));

        ContentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            Padding = new Padding(padding),
            Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0)
        };
        FooterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Theme.Background,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0)
        };

        root.Controls.Add(_heading, 0, 0);
        root.Controls.Add(ContentPanel, 0, 1);
        root.Controls.Add(FooterPanel, 0, 2);
        Controls.Add(root);
    }

    /// <summary>The title shown in the dialog chrome.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Heading
    {
        get => _heading.Text;
        set => _heading.Text = value ?? string.Empty;
    }

    /// <summary>Host for dialog fields. Docked Fill.</summary>
    protected Panel ContentPanel { get; }

    /// <summary>Right-aligned footer host. Buttons are added through AddFooterButton.</summary>
    protected FlowLayoutPanel FooterPanel { get; }

    /// <summary>Adds a themed footer button. The caller still owns its click handler.</summary>
    protected StyledButton AddFooterButton(string text, bool primary, DialogResult result)
    {
        var button = new StyledButton { Text = text, Primary = primary, DialogResult = result };
        FooterPanel.Controls.Add(button);
        return button;
    }
}
