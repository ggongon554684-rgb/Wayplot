using System.ComponentModel;

namespace WayPlot.UI;

/// <summary>
/// A compact card with a caption, a large value, optional secondary text and an optional
/// StatusPill. No charts or dashboards are involved.
/// </summary>
public sealed class SummaryTile : Card
{
    private readonly Label _label = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted
    };
    private readonly Label _value = new()
    {
        AutoSize = true,
        Font = Theme.Title,
        ForeColor = Theme.TextPrimary
    };
    private readonly Label _secondary = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        Visible = false
    };
    private readonly FlowLayoutPanel _pillHost = new()
    {
        AutoSize = true,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        Visible = false
    };
    private readonly StatusPill _pill = new();

    public SummaryTile()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(LogicalToDeviceUnits(180), LogicalToDeviceUnits(96));
        Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceMd));

        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Surface
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var i = 0; i < 4; i++) host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.Controls.Add(_label, 0, 0);
        host.Controls.Add(_value, 0, 1);
        host.Controls.Add(_secondary, 0, 2);
        _pillHost.Controls.Add(_pill);
        host.Controls.Add(_pillHost, 0, 3);
        Content.Controls.Add(host);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Label
    {
        get => _label.Text;
        set => _label.Text = value ?? string.Empty;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Value
    {
        get => _value.Text;
        set => _value.Text = value ?? string.Empty;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Secondary
    {
        get => _secondary.Text;
        set
        {
            _secondary.Text = value ?? string.Empty;
            _secondary.Visible = !string.IsNullOrWhiteSpace(_secondary.Text);
        }
    }

    /// <summary>Adds a pill whose colour comes from StatusStyleRegistry.</summary>
    public void SetStatus(string category, string value)
    {
        _pill.SetStatus(category, value);
        _pillHost.Visible = true;
    }
}
