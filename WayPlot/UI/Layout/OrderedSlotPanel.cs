namespace WayPlot.UI.Layout;

/// <summary>Which end of the status strip a slot belongs to.</summary>
public enum ShellStatusSide
{
    Left,
    Right
}

/// <summary>A flow slot that keeps its children ordered by an explicit integer.</summary>
public sealed class OrderedSlotPanel : FlowLayoutPanel
{
    private readonly List<Item> _items = [];
    private int _sequence;

    public OrderedSlotPanel(FlowDirection direction = FlowDirection.LeftToRight)
    {
        FlowDirection = direction;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = Padding.Empty;
        Padding = Padding.Empty;
    }

    /// <summary>Inserts or replaces a control at the requested order. Lower numbers come first.</summary>
    public void AddItem(Control item, int order = 0)
    {
        ArgumentNullException.ThrowIfNull(item);
        var existing = _items.FirstOrDefault(entry => ReferenceEquals(entry.Control, item));
        if (existing is not null) _items.Remove(existing);
        _items.Add(new Item(order, _sequence++, item));
        Reorder();
    }

    /// <summary>Removes all slot children without disposing them.</summary>
    public void ClearItems()
    {
        Controls.Clear();
        _items.Clear();
    }

    private void Reorder()
    {
        Controls.Clear();
        foreach (var entry in _items.OrderBy(entry => entry.Order).ThenBy(entry => entry.Sequence))
            Controls.Add(entry.Control);
    }

    private sealed record Item(int Order, int Sequence, Control Control);
}
