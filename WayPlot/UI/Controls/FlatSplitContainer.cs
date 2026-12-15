namespace WayPlot.UI.Controls;

/// <summary>
/// A SplitContainer whose 6 px handle is a flat Canvas strip. The stock control paints a dotted
/// gripper and a focus rectangle; this subclass paints the splitter rectangle itself instead.
/// Clamps, collapse behaviour and width persistence stay with the hosting view.
/// </summary>
public sealed class FlatSplitContainer : SplitContainer
{
    public FlatSplitContainer()
    {
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Deliberately do not call base.OnPaint: that is where the dotted grip and focus cue
        // are drawn. The background is painted by OnPaintBackground before this method runs.
        var splitter = SplitterRectangle;
        if (Panel1Collapsed || Panel2Collapsed || splitter.Width <= 0 || splitter.Height <= 0)
            return;

        using var brush = new SolidBrush(Theme.Canvas);
        e.Graphics.FillRectangle(brush, splitter);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        InvalidateSplitter();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        InvalidateSplitter();
    }

    private void InvalidateSplitter()
    {
        var splitter = SplitterRectangle;
        if (splitter.Width > 0 && splitter.Height > 0)
            Invalidate(splitter);
    }
}
