using System.ComponentModel;

namespace WayPlot.UI;

/// <summary>
/// A bento card grid: N equal columns chosen from the available width (1 below 900 logical px,
/// 2 below 1400, otherwise 3), cards keeping a minimum width, AutoSize rows, and no scrolling of
/// its own — the page it is placed on scrolls. Cards are laid out left-to-right, top-to-bottom.
/// </summary>
public sealed class BentoGrid : TableLayoutPanel
{
    private readonly List<Control> _cards = [];
    private int _columns = 3;
    private int? _minimumCardWidth;
    private int? _maximumColumns;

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

    /// <summary>
    /// Optional width-first rule. When set, columns are chosen from the available width and card
    /// count instead of the default fixed breakpoints. Used by slim tile rows.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MinimumCardWidth
    {
        get => _minimumCardWidth;
        set
        {
            if (_minimumCardWidth == value) return;
            _minimumCardWidth = value;
            Rebuild();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MaximumColumns
    {
        get => _maximumColumns;
        set
        {
            if (_maximumColumns == value) return;
            _maximumColumns = value;
            Rebuild();
        }
    }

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

    private int ColumnsFor(int width)
    {
        var max = Math.Max(1, _maximumColumns ?? int.MaxValue);
        var count = Math.Max(1, _cards.Count);
        if (_minimumCardWidth is { } minimum && minimum > 0)
        {
            var byWidth = Math.Max(1, width / Math.Max(1, LogicalToDeviceUnits(minimum)));
            return Math.Clamp(Math.Min(byWidth, count), 1, max);
        }
        var preferred = width < LogicalToDeviceUnits(900)
            ? 1
            : width < LogicalToDeviceUnits(1400) ? 2 : 3;
        return Math.Clamp(Math.Min(preferred, count), 1, max);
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
