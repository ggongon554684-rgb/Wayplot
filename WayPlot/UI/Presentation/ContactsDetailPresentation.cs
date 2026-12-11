namespace WayPlot.UI.Presentation;

/// <summary>Headless layout rules for the Contacts detail pane width.</summary>
public static class ContactsDetailPresentation
{
    /// <summary>The original Contacts default, in device pixels. It is not shared with Parcel map.</summary>
    public const int DefaultWidth = 380;
    public const int MinimumDetailLogicalWidth = 330;
    public const int MinimumListLogicalWidth = 420;
    public const string SettingsFileName = "contacts-detail.settings";

    /// <summary>
    /// Preserves the Contacts-only clamp: the detail pane needs its minimum, the list keeps its
    /// minimum, and the stored value stays an invariant integer in device pixels.
    /// </summary>
    public static int ClampWidth(int containerWidth, int minimumDetail, int minimumList, int preferredWidth)
    {
        var available = containerWidth - minimumList;
        if (available < minimumDetail) return 0;
        return Math.Clamp(preferredWidth, minimumDetail, available);
    }
}
