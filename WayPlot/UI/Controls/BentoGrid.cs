namespace WayPlot.UI.Controls;

/// <summary>
/// A bento card grid: equal columns chosen from the available width
/// (max(1, min(4, floor((width + gap) / (320 + gap))))), 320 logical px minimum card width,
/// AutoSize rows, and no scrolling of its own — the page it is placed on scrolls. Cards are laid
/// out left-to-right, top-to-bottom.
/// </summary>
public sealed class BentoGrid : TableLayoutPanel
{
    private readonly List<Control> _cards = [];
    private int _columns = 3;

    public BentoGrid()
    {
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.Background;
        Margin = Padding.Empty;
        ColumnCount = 3;
        RowCount = 0;
        Rebuild();
    }

    /// <summary>Adds one card and relayouts. The card is owned by the grid.</summary>
    public void AddCard(Control card)
    {
        ArgumentNullException.ThrowIfNull(card);
        _cards.Add(card);
        Rebuild();
    }

    /// <summary>Removes and disposes all cards.</summary>
    public void Clear()
    {
        foreach (var card in _cards)
        {
            card.Parent?.Controls.Remove(card);
            card.Dispose();
        }
        _cards.Clear();
        Rebuild();
    }

    public IReadOnlyList<Control> Cards => _cards;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        var columns = ColumnsFor(Width);
        if (columns != _columns)
        {
            _columns = columns;
            Rebuild();
        }
    }

    /// <summary>
    /// Width is in device pixels; 320 and the gap stay logical so the 125% case still yields
    /// three columns at about 1246 logical px of content width.
    /// </summary>
    private int ColumnsFor(int width)
    {
        var gap = LogicalToDeviceUnits(Theme.SpaceSm);
        var minimum = LogicalToDeviceUnits(320);
        var byWidth = (width + gap) / (minimum + gap);
        return Math.Clamp(byWidth, 1, 4);
    }

    private void Rebuild()
    {
        var gap = LogicalToDeviceUnits(Theme.SpaceSm);
        SuspendLayout();
        Controls.Clear();
        ColumnStyles.Clear();
        RowStyles.Clear();

        ColumnCount = _columns;
        for (var i = 0; i < _columns; i++)
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _columns));

        var rows = _cards.Count == 0 ? 0 : (int)Math.Ceiling(_cards.Count / (double)_columns);
        RowCount = rows;
        for (var r = 0; r < rows; r++)
            RowStyles.Add(new RowStyle(SizeType.AutoSize));

        for (var i = 0; i < _cards.Count; i++)
        {
            var card = _cards[i];
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(gap, gap, gap, gap);
            Controls.Add(card, i % _columns, i / _columns);
        }

        ResumeLayout(true);
    }
}
