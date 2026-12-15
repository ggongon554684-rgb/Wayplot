using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;

namespace WayPlot.UI.Presentation;

/// <summary>The S6 presentation of one deal action. No domain type is carried.</summary>
public sealed record DealActionView(bool Visible, bool Enabled, string? Reason, ButtonKind Kind);

/// <summary>
/// One source of truth for how a deal action is shown. Visibility comes from an existing
/// presenter permission decision; this class only applies the S6 presentation rule:
/// role denial hides the control, read-only muting keeps it visible with the shared reason.
/// </summary>
public static class DealActionPresentation
{
    public const string RecordPaymentBlockedReason =
        "Only a confirmed deal that is not cancelled, defaulted or fully paid can receive payments.";

    /// <summary>
    /// FIX2 L1: the single status rule for Record payment on both the Deals screen and the Contacts
    /// detail pane. Only confirmed Current and Overdue deals can receive a payment. Role denial is
    /// hidden and a read-only workspace is muted by the shared S6 gate.
    /// </summary>
    public static DealActionView RecordPaymentForDeal(
        bool roleAllowed,
        bool workspaceReadOnly,
        DealStatus? status,
        bool pendingConfirmation)
    {
        if (status is null)
            return Apply(roleAllowed, false, "Select a deal first.", workspaceReadOnly, true,
                KindFor("record-payment"));

        var allowed = !pendingConfirmation && status is DealStatus.Current or DealStatus.Overdue;
        return Apply(roleAllowed, allowed, allowed ? null : RecordPaymentBlockedReason,
            workspaceReadOnly, true, KindFor("record-payment"));
    }

    /// <summary>Applies S6 to one permission decision. A role-denied action has no control at all.</summary>
    public static DealActionView Apply(
        bool roleAllowed,
        bool allowed,
        string? reason,
        bool workspaceReadOnly,
        bool mutation,
        ButtonKind kind)
    {
        if (!roleAllowed) return new DealActionView(false, false, null, kind);
        if (workspaceReadOnly && mutation)
            return new DealActionView(true, false, TenantAccessPolicy.ReadOnlyWorkspaceMessage, kind);
        // A denial reason is tooltip text: it belongs only on a disabled control.
        return new DealActionView(true, allowed, allowed ? null : reason, kind);
    }

    /// <summary>
    /// Applies S6 to the ten actions already decided by <c>DealsPresenter.GetActionStates</c>.
    /// The bool marks the actions that change tenant data in a read-only workspace.
    /// </summary>
    public static DealActionView RequestClosed(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("request-closed"));

    public static DealActionView RecordPayment(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("record-payment"));

    public static DealActionView ConfirmClosed(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("confirm-request"));

    public static DealActionView ReturnRequest(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("return-request"));

    public static DealActionView CancelRequest(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("cancel-request"));

    public static DealActionView CancelDeal(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("cancel-deal"));

    public static DealActionView DefaultDeal(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("default-deal"));

    public static DealActionView ConfirmPayment(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("confirm-payment"));

    public static DealActionView ReturnPayment(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("return-payment"));

    public static DealActionView LandownerPayouts(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, true, KindFor("landowner-payouts"));

    public static DealActionView Documents(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, false, KindFor("deal-documents"));

    public static DealActionView ShowMap(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, false, KindFor("deal-map"));

    public static DealActionView Payments(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, false, KindFor("payments"));

    /// <summary>Danger is reserved for the two destructive deal actions that already existed.</summary>
    public static ButtonKind KindFor(string actionKey) => actionKey switch
    {
        "archive" or "cancel-deal" or "default-deal" => ButtonKind.Danger,
        "request-closed" or "record-payment" or "confirm-request" or "return-request" or "cancel-request" or
        "deal-map" or "deal-documents" or "payments" or "confirm-payment" or
        "return-payment" or "landowner-payouts" => ButtonKind.Secondary,
        _ => ButtonKind.Secondary
    };
}
