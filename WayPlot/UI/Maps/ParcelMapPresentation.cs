using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.UI.Maps;

/// <summary>The pure state of one parcel-map action. The view only turns this into a button.</summary>
public sealed record ParcelActionState(bool Visible, bool Enabled, string? Reason, ButtonKind Kind)
{
    public bool Muted => Visible && !Enabled;
}

/// <summary>DPI-aware splitter bounds, kept separate from the form so they can be tested headlessly.</summary>
public readonly record struct ParcelSplitMetrics(
    int ContainerWidth,
    int SplitterWidth,
    int DeviceDpi,
    int MinMapWidth,
    int MinPanelWidth,
    int EffectiveMinPanelWidth,
    int MaxPanelWidth,
    int PreferredPanelWidth,
    int PanelWidth,
    int SplitterDistance);

/// <summary>Which map-toolbar button is being measured.</summary>
public enum ParcelToolbarAction
{
    NewParcel,
    Undo,
    Finish,
    Cancel
}

/// <summary>
/// Headless layout and availability rules for the Parcel map. No form, WebView2, service or
/// role literal is used here; callers pass the booleans and reasons supplied by the presenter.
/// </summary>
public static class ParcelMapPresentation
{
    public const string SelectParcelReason = "Select a parcel first.";
    public const int MinMapLogicalWidth = 420;
    public const int MinPanelLogicalWidth = 280;
    public const double MaxPanelFraction = 0.60;

    // M5 compact inspector metrics. All are logical pixels at 96 DPI; the view scales them.
    public const int ThumbnailLogicalSize = 78;
    public const int PhotoStripGapLogical = 8;
    public const int MaxVisibleLeadRows = 6;
    public const int LeadRowLogicalHeight = 26;
    public const int LeadHeaderLogicalHeight = 26;

    /// <summary>Only a selected parcel shows the inspector; this is layout state, not permission.</summary>
    public static bool InspectorVisible(Guid? selectedParcelId) => selectedParcelId is not null;

    /// <summary>Converts a logical width at 96 DPI into the device pixels stored by the splitter.</summary>
    public static int ScaleLogical(int logical, int deviceDpi)
    {
        var dpi = deviceDpi > 0 ? deviceDpi : 96;
        return (int)Math.Round(logical * dpi / 96.0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Clamps the stored inspector width, which remains an invariant integer in DEVICE pixels.
    /// The map keeps its usable minimum; the inspector may take at most 60% of the window.
    /// </summary>
    public static ParcelSplitMetrics ClampSplit(
        int containerWidth,
        int splitterWidth,
        int deviceDpi,
        int preferredDeviceWidth)
    {
        var dpi = deviceDpi > 0 ? deviceDpi : 96;
        var total = Math.Max(0, containerWidth);
        var divider = Math.Max(0, splitterWidth);
        var available = Math.Max(0, total - divider);
        var minMap = ScaleLogical(MinMapLogicalWidth, dpi);
        var minPanel = ScaleLogical(MinPanelLogicalWidth, dpi);

        var byFraction = (int)Math.Floor(total * MaxPanelFraction);
        var byMap = available - minMap;
        var maxPanel = Math.Min(Math.Max(minPanel, Math.Min(byFraction, byMap)), available);
        var effectiveMin = Math.Min(minPanel, maxPanel);
        var panel = maxPanel <= 0 ? 0 : Math.Clamp(preferredDeviceWidth, effectiveMin, maxPanel);

        return new ParcelSplitMetrics(
            total, divider, dpi, minMap, minPanel, effectiveMin, maxPanel, preferredDeviceWidth,
            panel, available - panel);
    }

    /// <summary>Only the existing destructive parcel actions are styled Danger; New parcel is the one Primary.</summary>
    public static ButtonKind KindFor(string actionKey) => actionKey switch
    {
        "new-parcel" => ButtonKind.Primary,
        "archive" or "archive-owner" or "remove-photo" => ButtonKind.Danger,
        _ => ButtonKind.Secondary
    };

    /// <summary>Parcel status display text is switched explicitly, never produced with enum ToString().</summary>
    public static string StatusText(ParcelStatus status) => status switch
    {
        ParcelStatus.Available => "Available",
        ParcelStatus.Reserved => "Reserved",
        ParcelStatus.Sold => "Sold",
        ParcelStatus.Leased => "Leased",
        _ => string.Empty
    };

    public static System.Drawing.Color StatusColor(ParcelStatus status) =>
        StatusStyleRegistry.ResolveTextColor("ParcelStatus", StatusText(status));

    public static ParcelActionState AttachLead(bool canMutate, bool selected, string? reason) =>
        new(true, canMutate && selected, selected ? reason : SelectParcelReason, ButtonKind.Secondary);

    public static ParcelActionState EditParcel(bool selected, RuleResult permission) =>
        ForPermission(selected, permission, ButtonKind.Secondary);

    public static ParcelActionState EditShape(bool selected, RuleResult permission) =>
        ForPermission(selected, permission, ButtonKind.Secondary);

    public static ParcelActionState ChangePrice(bool selected, RuleResult permission) =>
        ForPermission(selected, permission, ButtonKind.Secondary);

    public static ParcelActionState Reassign(bool selected, RuleResult permission) =>
        ForPermission(selected, permission, ButtonKind.Secondary);

    public static ParcelActionState ArchiveParcel(bool selected, RuleResult permission) =>
        ForPermission(selected, permission, ButtonKind.Danger);

    public static ParcelActionState EditOwner(bool selected, RuleResult permission) =>
        ForPermission(selected, permission, ButtonKind.Secondary);

    public static ParcelActionState ArchiveOwner(bool selected, RuleResult permission) =>
        ForPermission(selected, permission, ButtonKind.Danger);

    public static ParcelActionState Documents(bool selected, RuleResult readPermission) =>
        ForPermission(selected, readPermission, ButtonKind.Secondary);

    public static ParcelActionState AddPhoto(bool selected, RuleResult permission, bool busy) =>
        new(true, selected && permission.Ok && !busy,
            !selected ? SelectParcelReason
            : !permission.Ok ? permission.Message
            : busy ? "Wait for the current photo operation to finish."
            : null,
            ButtonKind.Secondary);

    public static ParcelActionState RemovePhoto(
        bool selected,
        RuleResult permission,
        bool busy,
        bool photoSelected) =>
        new(true, selected && permission.Ok && !busy && photoSelected,
            !selected ? SelectParcelReason
            : !permission.Ok ? permission.Message
            : busy ? "Wait for the current photo operation to finish."
            : photoSelected ? null
            : "Select a photo first.",
            ButtonKind.Danger);

    /// <summary>
    /// Map buttons stay visible. A role/read-only refusal keeps its reason; mode-only unavailability
    /// uses an empty reason so no tooltip is shown for those muted buttons.
    /// </summary>
    public static ParcelActionState Toolbar(
        ParcelToolbarAction action,
        bool canPlot,
        string? plotReason,
        bool active,
        bool saving,
        bool polygon,
        int vertexCount)
    {
        var kind = action == ParcelToolbarAction.NewParcel ? ButtonKind.Primary : ButtonKind.Secondary;
        if (!canPlot)
            return new(true, false, plotReason, kind);
        if (saving)
            return new(true, false, string.Empty, kind);

        return action switch
        {
            ParcelToolbarAction.NewParcel => new(true, !active, string.Empty, kind),
            ParcelToolbarAction.Undo => new(
                true, active && polygon && vertexCount > 0, string.Empty, kind),
            ParcelToolbarAction.Finish => new(
                true, active && (!polygon || vertexCount >= 3), string.Empty, kind),
            ParcelToolbarAction.Cancel => new(true, active, string.Empty, kind),
            _ => new(true, false, string.Empty, kind)
        };
    }

    /// <summary>Applies S6: a role-denied action leaves the layout entirely; a state-unavailable
    /// action keeps its reason. The caller supplies an EXISTING presenter permission member.</summary>
    public static ParcelActionState Gate(bool allowedByRole, ParcelActionState state) =>
        allowedByRole ? state : new ParcelActionState(false, false, null, state.Kind);

    /// <summary>A caption is rendered only when at least one button in its group is visible.</summary>
    public static bool ActionGroupVisible(params ParcelActionState[] states) =>
        states is not null && states.Any(state => state.Visible);

    /// <summary>One thumbnail row is the image plus the gap beneath it; the wrapping strip grows
    /// only by whole rows, so there is no fixed empty area under a single photo.</summary>
    public static int PhotoStripLogicalHeight(
        int thumbnailLogicalSize = ThumbnailLogicalSize,
        int gapLogical = PhotoStripGapLogical) =>
        Math.Max(0, thumbnailLogicalSize) + Math.Max(0, gapLogical);

    /// <summary>The leads viewport shows at most six rows, then owns the only permitted inner
    /// scrollbar. The header is kept visible while measuring the viewport.</summary>
    public static int LeadsViewportHeight(
        int leadCount,
        int rowHeightDevice,
        int headerHeightDevice,
        int maxVisibleRows = MaxVisibleLeadRows)
    {
        if (leadCount <= 0) return 0;
        var rows = Math.Min(leadCount, Math.Max(1, maxVisibleRows));
        return Math.Max(0, headerHeightDevice) + rows * Math.Max(0, rowHeightDevice);
    }

    public static bool LeadsNeedScroll(int leadCount, int maxVisibleRows = MaxVisibleLeadRows) =>
        leadCount > Math.Max(0, maxVisibleRows);

    private static ParcelActionState ForPermission(bool selected, RuleResult permission, ButtonKind kind) =>
        new(true, selected && permission.Ok,
            !selected ? SelectParcelReason : permission.Ok ? null : permission.Message,
            kind);
}
