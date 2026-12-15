namespace WayPlot.UI.Layout;

/// <summary>
/// Sizing arithmetic for the sign-in card. The card docks Fill beside the brand panel, so the content
/// host reports no preferred height and <c>FitToContent</c> sizes the dialog from the host alone. The
/// register link then lands under the footer. These functions are pure, so the shortfall can be tested
/// without rendering a dialog.
/// </summary>
public static class LoginCardLayout
{
    /// <summary>The height the card body needs, with the padding above and below it.</summary>
    public static int RequiredHeight(int topOffset, int bodyHeight, int bottomPadding) =>
        topOffset + bodyHeight + bottomPadding;

    /// <summary>How much taller the dialog must be. Zero when the content already fits.</summary>
    public static int Shortfall(int requiredHeight, int availableHeight) =>
        Math.Max(0, requiredHeight - availableHeight);

    public static int GrownHeight(int clientHeight, int shortfall) =>
        clientHeight + Math.Max(0, shortfall);
}
