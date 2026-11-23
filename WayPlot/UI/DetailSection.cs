using System.ComponentModel;

namespace WayPlot.UI;

/// <summary>
/// A card with a heading and a two-column key/value grid. Long values wrap; the key column
/// keeps about 35% of the width. No domain type is referenced.
/// </summary>
public sealed class DetailSection : Card
{
    private readonly TableLayoutPanel _rows = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        ColumnCount = 2,
        RowCount = 0,
        BackColor = Theme.Surface
    };

    public DetailSection()
    {
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
        Content.Controls.Add(_rows);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Heading
    {
        get => Title;
        set => Title = value;
    }

    /// <summary>Adds a wrapping text value.</summary>
    public void AddRow(string label, string value)
    {
        var valueLabel = new Label
        {
            AutoSize = true,
            Font = Theme.Body,
            ForeColor = Theme.TextPrimary,
            MaximumSize = new Size(LogicalToDeviceUnits(360), 0)
        };
        valueLabel.Text = value ?? string.Empty;
        AddRow(label, valueLabel);
    }

    /// <summary>Adds any control as the value; it is docked Fill in the value column.</summary>
    public void AddRow(string label, Control value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var key = new Label
        {
            AutoSize = true,
            Font = Theme.Body,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(160), 0),
            Text = label ?? string.Empty
        };

        _rows.RowCount++;
        _rows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _rows.Controls.Add(key, 0, _rows.RowCount - 1);
        value.Dock = DockStyle.Fill;
        _rows.Controls.Add(value, 1, _rows.RowCount - 1);
        SizeToRows();
    }

    /// <summary>Keeps the docked rows inside their preferred height as values wrap.</summary>
    private void SizeToRows()
    {
        _rows.PerformLayout();
        var preferred = _rows.GetPreferredSize(new Size(Math.Max(0, Content.ClientSize.Width), 0));
        Content.MinimumSize = new Size(0, preferred.Height);
    }

    /// <summary>Removes all rows. Removed value controls are disposed.</summary>
    public void Clear()
    {
        for (var index = _rows.RowCount - 1; index >= 0; index--)
        {
            for (var column = 1; column >= 0; column--)
            {
                var control = _rows.GetControlFromPosition(column, index);
                if (control is null) continue;
                _rows.Controls.Remove(control);
                control.Dispose();
            }
            _rows.RowStyles.RemoveAt(index);
        }
        _rows.RowCount = 0;
    }
}
