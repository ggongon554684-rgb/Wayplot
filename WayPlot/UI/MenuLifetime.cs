namespace WayPlot.UI;

/// <summary>
/// Shows and disposes the context menus screens open for a click.
/// A menu shown with <see cref="ContextMenuStrip.Show(System.Drawing.Point)"/> becomes the active
/// drop-down that Windows tracks until its menu filter finishes. Disposing it inside its own
/// <c>Closed</c> handler leaves that filter holding a disposed handle, and the next click on the
/// screen then terminates the process with an <see cref="ObjectDisposedException"/>. Disposing on
/// the next message-loop turn lets the filter let go first.
/// </summary>
internal static class MenuLifetime
{
    /// <summary>Disposes the menu one message-loop turn after it closes, never inside Closed.</summary>
    public static void DisposeAfterClose(this ContextMenuStrip menu, Control owner)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(owner);

        menu.Closed += (_, _) =>
        {
            if (owner.IsDisposed || !owner.IsHandleCreated)
            {
                menu.Dispose();
                return;
            }

            try
            {
                owner.BeginInvoke(new Action(menu.Dispose));
            }
            catch (ObjectDisposedException)
            {
                // The screen closed in the same turn; the menu goes with it.
            }
        };
    }
}
