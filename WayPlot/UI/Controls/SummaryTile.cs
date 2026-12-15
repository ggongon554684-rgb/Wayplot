using System.ComponentModel;

namespace WayPlot.UI.Controls;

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
        ForeColor = Theme.TextMuted,
        Margin = Padding.Empty
    };
    private readonly Label _value = new()
    {
        AutoSize = true,
        Font = Theme.Stat,
        ForeColor = Theme.TextPrimary
    };
    private readonly Label _secondary = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        Anchor = AnchorStyles.Right,
        Margin = Padding.Empty,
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
        Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceLg));

        // Caption left and secondary note right on the same line, then the value, then the pill.
        // Three rows keep the tile inside its fixed 96 px height; a stacked note would push the
        // 24 pt value past the bottom padding.
        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Theme.Surface
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        host.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (var i = 0; i < 3; i++) host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.Controls.Add(_label, 0, 0);
        host.Controls.Add(_secondary, 1, 0);
        host.Controls.Add(_value, 0, 1);
        host.SetColumnSpan(_value, 2);
        _pillHost.Controls.Add(_pill);
        host.Controls.Add(_pillHost, 0, 2);
        host.SetColumnSpan(_pillHost, 2);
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

    /// <summary>
    /// Font of the large value. Defaults to Theme.Stat; narrow tiles pass a smaller token so a
    /// long amount ("₱2,500,000.00") cannot wrap past the tile's bottom padding.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Font ValueFont
    {
        get => _value.Font;
        set => _value.Font = value ?? Theme.Stat;
    }

    /// <summary>Adds a pill whose colour comes from StatusStyleRegistry.</summary>
    public void SetStatus(string category, string value)
    {
        _pill.SetStatus(category, value);
        _pillHost.Visible = true;
    }
}
