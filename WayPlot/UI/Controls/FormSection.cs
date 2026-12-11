using System.ComponentModel;
using WayPlot.UI.Forms;

namespace WayPlot.UI.Controls;

/// <summary>
/// A dialog section: a semibold header followed by a vertical stack of FieldRows. Only layout
/// panels are used, and no domain type is referenced.
/// </summary>
public sealed class FormSection : TableLayoutPanel
{
    private readonly Label _header = new()
    {
        AutoSize = true,
        Font = Theme.Nav,
        ForeColor = Theme.TextPrimary,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public FormSection(string title = "")
    {
        Dock = DockStyle.Fill;
        AutoSize = true;
        ColumnCount = 1;
        RowCount = 1;
        BackColor = Theme.Surface;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _header.Text = title ?? string.Empty;
        Controls.Add(_header, 0, 0);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Title
    {
        get => _header.Text;
        set => _header.Text = value ?? string.Empty;
    }

    /// <summary>Appends one field row below the header and existing rows.</summary>
    public void AddRow(FieldRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        RowCount++;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(row, 0, RowCount - 1);
    }

    public void AddRows(IEnumerable<FieldRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        foreach (var row in rows) AddRow(row);
    }

    /// <summary>Removes all field rows. Removed rows are disposed.</summary>
    public void Clear()
    {
        for (var index = RowCount - 1; index >= 1; index--)
        {
            var control = GetControlFromPosition(0, index);
            if (control is not null)
            {
                Controls.Remove(control);
                control.Dispose();
            }
            RowStyles.RemoveAt(index);
        }
        RowCount = 1;
    }
}
