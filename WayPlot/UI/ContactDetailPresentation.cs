using System.Globalization;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot.UI;

/// <summary>Plain display text for one money block. No DTO or domain type is carried.</summary>
public sealed record MoneyBlockView(
    string Parcel,
    string Balance,
    string NextDue,
    string Status);

/// <summary>The enabled state of one detail action, decided without a form.</summary>
public sealed record DetailActionState(bool Enabled, string? Reason);

/// <summary>The S6 presentation of one detail action: hidden by role, or visible and muted by state.</summary>
public sealed record DetailActionVisibility(bool Visible, bool Enabled, string? Reason);

/// <summary>Small headless rules used by the Contacts detail pane.</summary>
public static class ContactDetailPresentation
{
    /// <summary>
    /// Only a Client gets money blocks. A client with no deals gets no section at all, so there is
    /// no empty gap.
    /// </summary>
    public static IReadOnlyList<MoneyBlockView> MoneyBlocks(
        bool isClient,
        IReadOnlyList<(string Parcel, decimal Balance, DateTime? NextDue, string Status)> deals)
    {
        if (!isClient || deals.Count == 0)
            return Array.Empty<MoneyBlockView>();

        return deals.Select(deal => new MoneyBlockView(
            deal.Parcel,
            Peso(deal.Balance),
            deal.NextDue is { } due
                ? "Next due " + due.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                : "No next payment",
            deal.Status)).ToList();
    }

    /// <summary>
    /// A read-only workspace overrides the role reason for mutations and uses the existing
    /// TenantAccessPolicy reason. Non-mutating actions pass <see langword="true"/> for allowed.
    /// </summary>
    public static DetailActionState ActionState(
        bool workspaceReadOnly,
        bool allowed,
        string? deniedReason) =>
        workspaceReadOnly
            ? new DetailActionState(false, TenantAccessPolicy.ReadOnlyWorkspaceMessage)
            : allowed
                ? new DetailActionState(true, null)
                : new DetailActionState(false, deniedReason);

    /// <summary>
    /// Role denial has no control at all (S6). A role-allowed action that is unavailable because
    /// of workspace state or workflow status stays on screen, muted with its reason.
    /// </summary>
    public static DetailActionVisibility ActionVisibility(
        bool roleAllowed,
        bool allowed,
        string? deniedReason,
        bool workspaceReadOnly,
        bool mutation)
    {
        if (!roleAllowed) return new DetailActionVisibility(false, false, null);
        var state = ActionState(workspaceReadOnly, allowed, deniedReason);
        return new DetailActionVisibility(true, state.Enabled, state.Reason);
    }

    /// <summary>Only destructive actions that already exist use Danger.</summary>
    public static ButtonKind KindFor(string actionKey, bool isMain = false) => actionKey switch
    {
        "archive" or "cancel-deal" or "default-deal" => ButtonKind.Danger,
        _ when isMain => ButtonKind.Primary,
        _ => ButtonKind.Secondary
    };

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", CultureInfo.GetCultureInfo("en-PH"));
}
