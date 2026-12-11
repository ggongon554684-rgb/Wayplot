using System.ComponentModel;

namespace WayPlot.UI.Controls;

/// <summary>
/// A card with a heading and a two-column key/value grid. Long values wrap; the key column is
/// sized to its widest key so two-word keys never break mid-word. No domain type is referenced.
/// </summary>
public sealed class DetailSection : Card
{
    private readonly TableLayoutPanel _rows = new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 2,
        RowCount = 0,
        Dock = DockStyle.Top,
        BackColor = Theme.Surface
    };

    private int _keyWidth = -1;

    public DetailSection()
    {
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(96)));
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        // The rows must contribute their height to the card. A Fill-docked content panel does
        // not, which is why the card used to keep a large empty area under its last row.
        Content.Dock = DockStyle.Top;
        Content.AutoSize = true;
        Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Content.Margin = Padding.Empty;
        _rows.Margin = Padding.Empty;
        // A value wraps at the column it actually has, not at a fixed width: in a narrow detail
        // pane a 360 px wrap left the last words clipped instead of on a second line.
        _rows.ClientSizeChanged += (_, _) => FitValueWidths();
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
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
    public void AddRow(string label, Control value) => AddRow(label, value, Theme.Body);

    /// <summary>Adds a value with a custom key font (for example a semibold parcel label).</summary>
    public void AddRow(string label, Control value, Font keyFont)
    {
        ArgumentNullException.ThrowIfNull(value);
        var key = new Label
        {
            AutoSize = true,
            Font = keyFont ?? Theme.Body,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(160), 0),
            Text = label ?? string.Empty
        };

        WidenKeyColumn(key);

        _rows.RowCount++;
        _rows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _rows.Controls.Add(key, 0, _rows.RowCount - 1);
        value.Dock = DockStyle.Fill;
        _rows.Controls.Add(value, 1, _rows.RowCount - 1);
        SizeToRows();
    }

    /// <summary>Lets the AutoSize chain measure the new rows so the card ends at the last row.</summary>
    private void SizeToRows()
    {
        FitValueWidths();
        _rows.PerformLayout();
        Content.PerformLayout();
        PerformLayout();
    }

    /// <summary>Caps every wrapping value label at the width its table column really has.</summary>
    private void FitValueWidths()
    {
        if (_rows.Width <= 0 || _rows.ColumnCount < 2)
            return;
        var widths = _rows.GetColumnWidths();
        if (widths.Length < 2)
            return;
        var available = widths[1];
        if (available <= 0)
            return;

        foreach (Control control in _rows.Controls)
        {
            if (control is not Label { AutoSize: true } label)
                continue;
            if (_rows.GetPositionFromControl(control).Column != 1)
                continue;

            // Never wider than the original 360 px reading measure, and never wider than the column.
            var target = Math.Max(LogicalToDeviceUnits(80), Math.Min(LogicalToDeviceUnits(360),
                available - label.Margin.Horizontal));
            if (label.MaximumSize.Width != target)
                label.MaximumSize = new Size(target, 0);
        }
    }

    /// <summary>
    /// An AutoSize table measures percent columns against its default 180 px width, which broke
    /// two-word keys ("Down / payment"). An absolute key column of the widest measured key keeps
    /// every label on one line at any pane width.
    /// </summary>
    private void WidenKeyColumn(Label key)
    {
        var measured = TextRenderer.MeasureText(
            key.Text,
            key.Font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
        // The label's 3 px margin on each side is not part of the measured text, so leave a
        // full SpaceLg of slack; otherwise the newest key still breaks on its last word.
        var needed = Math.Min(
            measured + LogicalToDeviceUnits(Theme.SpaceLg + 6),
            LogicalToDeviceUnits(160));
        if (needed <= _keyWidth) return;

        _keyWidth = needed;
        _rows.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, _keyWidth);
        _rows.PerformLayout();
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
