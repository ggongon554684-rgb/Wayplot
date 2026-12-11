namespace WayPlot.UI.Layout;

/// <summary>The height inputs and device-pixel results for one filter card layout pass.</summary>
public readonly record struct FilterCardMeasurements(
    int ContentLogicalHeight,
    int TopPadding,
    int BottomPadding,
    int ContentHeight,
    int CardHeight);

/// <summary>
/// Shared, timing-independent measurement for filter cards. Every conversion from logical pixels
/// is a pure function of an explicit DPI, so the same rules can be proved at 96, 120 and 144 DPI
/// without a display. Heights come from the visible controls and their padding; there is no fixed
/// cap and no height copied from an earlier layout pass.
/// </summary>
public static class FilterCardLayout
{
    private const int BaselineDpi = 96;

    /// <summary>Converts one logical pixel value to device pixels at the supplied DPI.</summary>
    public static int Scale(int logical, int dpi)
    {
        var effective = dpi > 0 ? dpi : BaselineDpi;
        return (int)Math.Round(logical * (double)effective / BaselineDpi, MidpointRounding.AwayFromZero);
    }

    /// <summary>Converts a device-pixel measurement back to logical pixels at the supplied DPI.</summary>
    public static int ToLogical(int device, int dpi)
    {
        var effective = dpi > 0 ? dpi : BaselineDpi;
        return (int)Math.Round(device * (double)BaselineDpi / effective, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Content-driven card height: the tallest visible child (or the sum of wrapped rows) plus
    /// equal top and bottom padding of at least 12 logical px. No maximum is applied.
    /// </summary>
    /// <param name="verticalMargin">
    /// The card's own top and bottom margin in device pixels. A docked card is laid out inside its
    /// row minus its margin, so a row that ignores it clips the content by exactly that amount.
    /// </param>
    public static FilterCardMeasurements Measure(
        int contentLogicalHeight, int paddingLogical, int dpi, int verticalMargin = 0)
    {
        var effective = dpi > 0 ? dpi : BaselineDpi;
        var padding = Math.Max(Theme.SpaceMd, paddingLogical);
        var top = Scale(padding, effective);
        var bottom = top;
        var content = Scale(Math.Max(0, contentLogicalHeight), effective);
        return new FilterCardMeasurements(
            Math.Max(0, contentLogicalHeight), top, bottom, content,
            content + top + bottom + Math.Max(0, verticalMargin));
    }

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

    /// <summary>Gives a filter input, label or button its DPI-scaled logical height.</summary>
    public static void ApplyLogicalHeight(Control control, int dpi, int logicalHeight = Theme.ControlHeight)
    {
        if (!control.Visible) return;
        var height = Scale(logicalHeight, dpi);
        if (Math.Abs(control.Height - height) > 0.5f)
            control.Height = height;
    }

    /// <summary>
    /// Measures a wrapping flow panel from the positions its own children occupy after layout,
    /// rather than from a cached height or GetPreferredSize. This is what lets an action row wrap
    /// without being clipped.
    /// </summary>
    public static int FlowHeight(FlowLayoutPanel flow)
    {
        if (!flow.Visible) return 0;
        flow.PerformLayout();
        var contentBottom = flow.Padding.Top;
        foreach (Control child in flow.Controls)
        {
            if (!child.Visible) continue;
            contentBottom = Math.Max(contentBottom, child.Bottom + child.Margin.Bottom);
        }
        return contentBottom + flow.Padding.Bottom;
    }

    /// <summary>Applies the measured wrapped height to a flow panel.</summary>
    public static void ApplyFlowHeight(FlowLayoutPanel flow)
    {
        if (!flow.Visible) return;
        var height = FlowHeight(flow);
        if (Math.Abs(flow.Height - height) > 0.5f)
            flow.Height = height;
    }

    /// <summary>
    /// Recomputes the card whenever the visible set changes: role gating, extension slots and
    /// controls added or removed by a host screen all raise a refresh.
    /// </summary>
    public static void WatchVisibleChanges(Control container, Action refresh)
    {
        container.ControlAdded += (_, e) =>
        {
            if (e.Control is { } added)
                added.VisibleChanged += (_, _) => refresh();
            refresh();
        };
        container.ControlRemoved += (_, _) => refresh();
        foreach (Control child in container.Controls)
            child.VisibleChanged += (_, _) => refresh();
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
