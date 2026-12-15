namespace WayPlot.UI.Infrastructure;

/// <summary>
/// One context menu reused for the whole life of a screen.
///
/// WinForms keeps the strip a screen shows with <see cref="ContextMenuStrip.Show(Point)"/> as its
/// active drop-down even after the menu closes. Disposing that strip — inside Closed, on the next
/// message-loop turn, or when the screen goes away — makes the next click or screen switch touch a
/// disposed handle, which terminates the process with an <see cref="ObjectDisposedException"/> that
/// cannot be caught. One strip per screen, refilled before each show and released with the process,
/// avoids that failure.
/// </summary>
internal sealed class MenuHost
{
    private readonly ContextMenuStrip _menu = new();

    /// <summary>Clears the previous items and returns the strip, ready to be filled and shown.</summary>
    public ContextMenuStrip Reset()
    {
        _menu.Items.Clear();
        return _menu;
    }
}
