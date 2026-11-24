namespace WayPlot.UI;

/// <summary>
/// Shared, timing-independent measurement for filter cards. The actions stay on the first row
/// while their natural width fits beside the other controls; otherwise they move to a second
/// AutoSize row. Heights come from the controls' preferred sizes, never from a height copied
/// during an earlier layout pass.
/// </summary>
internal static class FilterCardLayout
{
    /// <summary>The natural width of a visible control, including its margin.</summary>
    public static int Width(Control control)
    {
        if (!control.Visible) return 0;
        // A docked flow panel's Width is the cell it was last given, and its preferred width can
        // report only the widest child; sum the visible children to reserve room for all of them.
        if (control is FlowLayoutPanel flow)
        {
            var content = flow.Controls.Cast<Control>().Where(child => child.Visible).Sum(Width)
                + flow.Padding.Horizontal;
            return Math.Max(content, flow.GetPreferredSize(Size.Empty).Width) + flow.Margin.Horizontal;
        }

        var natural = Math.Max(control.Width, control.GetPreferredSize(Size.Empty).Width);
        return natural + control.Margin.Horizontal;
    }

    /// <summary>The height a visible control needs at a given width, including its margin.</summary>
    public static int Height(Control control, int width) =>
        control.Visible ? control.GetPreferredSize(new Size(width, 0)).Height + control.Margin.Vertical : 0;

    /// <summary>
    /// Applies the measured height to the control itself. AutoSize TableLayoutPanel rows measure
    /// their children's Height, so leaving a flow panel at its default 100 px pushes a wrapped
    /// action row below the filter card.
    /// </summary>
    public static void ApplyHeight(Control control, int width)
    {
        if (!control.Visible) return;
        var height = control.GetPreferredSize(new Size(width, 0)).Height;
        if (Math.Abs(control.Height - height) > 0.5f)
            control.Height = height;
    }

    /// <summary>Places the action slot on row one or on its own full-width second row.</summary>
    public static void PlaceActions(TableLayoutPanel row, Control actions, bool wrapped, int columnCount)
    {
        row.RowCount = wrapped ? 2 : 1;
        row.SetColumnSpan(actions, wrapped ? columnCount : 1);
        row.SetColumn(actions, wrapped ? 0 : columnCount - 1);
        row.SetRow(actions, wrapped ? 1 : 0);
    }
}
