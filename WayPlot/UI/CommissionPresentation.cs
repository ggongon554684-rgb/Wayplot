using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot.UI;

/// <summary>Headless figures shown in the M7 commission summary cards.</summary>
public sealed record CommissionFigures(
    int PendingCount,
    decimal PendingSum,
    decimal CurrentSum,
    decimal PaidSum,
    int PaidNeedsReviewCount,
    int RowCount)
{
    public const string PendingTooltip = "Pending = payouts with status Pending (sum and count).";
    public const string CurrentTooltip = "Current = payouts with status Approved plus Paid. Cancelled and PaidNeedsReview are excluded.";
    public const string PaidTooltip = "Paid = payouts with status Paid. Cancelled is excluded.";
}

/// <summary>One commission summary card: a recipient group and its computed figures.</summary>
public sealed record CommissionRecipient(
    string Name,
    string Caption,
    IReadOnlyList<PayoutListItem> Rows,
    CommissionFigures Figures);

/// <summary>
/// One source of truth for the M7 commission card figures and captions. No WinForms type is
/// carried, so the rules can be exercised headlessly.
/// </summary>
public static class CommissionPresentation
{
    public const string AllRecipientsName = "(All recipients)";

    /// <summary>
    /// Sums the statuses used by the commission cards. Cancelled rows are excluded from every
    /// figure except the total row count; PaidNeedsReview rows are counted separately and are
    /// excluded from Current.
    /// </summary>
    public static CommissionFigures Figures(IReadOnlyList<PayoutListItem> rows)
    {
        var pendingCount = 0;
        decimal pendingSum = 0m;
        decimal currentSum = 0m;
        decimal paidSum = 0m;
        var paidNeedsReviewCount = 0;

        foreach (var row in rows)
        {
            switch (row.Status)
            {
                case CommissionStatus.Pending:
                    pendingCount++;
                    pendingSum += row.Amount;
                    break;
                case CommissionStatus.Approved:
                    currentSum += row.Amount;
                    break;
                case CommissionStatus.Paid:
                    currentSum += row.Amount;
                    paidSum += row.Amount;
                    break;
                case CommissionStatus.PaidNeedsReview:
                    paidNeedsReviewCount++;
                    break;
                case CommissionStatus.Cancelled:
                    break;
            }
        }

        return new CommissionFigures(
            pendingCount, pendingSum, currentSum, paidSum, paidNeedsReviewCount, rows.Count);
    }

    /// <summary>
    /// Returns the tenant-wide All recipients card first, then one card per recipient name in
    /// first-seen order. Caption comes from the most common role in the group, with the first
    /// row's role used on ties.
    /// </summary>
    /// <remarks>
    /// Grouping is by display name only because PayoutListItem has no recipient id. Two different
    /// people with the same display name (or a referrer with the same name as an agent) are merged
    /// into one card. This is a known collision risk.
    /// </remarks>
    public static IReadOnlyList<CommissionRecipient> Cards(IReadOnlyList<PayoutListItem> rows)
    {
        var cards = new List<CommissionRecipient>
        {
            new(AllRecipientsName, "All recipients", rows, Figures(rows))
        };

        var groups = new Dictionary<string, List<PayoutListItem>>(StringComparer.Ordinal);
        var names = new List<string>();

        foreach (var row in rows)
        {
            var name = row.RecipientName ?? string.Empty;
            if (!groups.TryGetValue(name, out var group))
            {
                group = new List<PayoutListItem>();
                groups.Add(name, group);
                names.Add(name);
            }

            group.Add(row);
        }

        foreach (var name in names)
        {
            var group = groups[name];
            cards.Add(new CommissionRecipient(
                name,
                CaptionFor(MostCommonRole(group)),
                group,
                Figures(group)));
        }

        return cards;
    }

    /// <summary>Maps a recipient role to its card caption; unknown and null roles are Agents.</summary>
    public static string CaptionFor(string recipientRole) => recipientRole switch
    {
        "Company" => "Company",
        "Referral" => "Referral",
        _ => "Agent"
    };

    private static string MostCommonRole(IReadOnlyList<PayoutListItem> rows)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var bestRole = string.Empty;
        var bestCount = 0;

        foreach (var row in rows)
        {
            var role = row.RecipientRole ?? string.Empty;
            counts.TryGetValue(role, out var count);
            count++;
            counts[role] = count;

            // Strictly greater keeps the first-seen role when counts tie.
            if (count > bestCount)
            {
                bestRole = role;
                bestCount = count;
            }
        }

        return bestRole;
    }
}

/// <summary>The M7 visibility, enabled state and muted reason for one commission action.</summary>
public sealed record CommissionActionView(bool Visible, bool Enabled, string? Reason);

/// <summary>
/// Applies the shared M7 action rule: role denial hides the control, a read-only workspace mutes
/// mutations with the shared reason, and any other denial stays visible with its own reason.
/// </summary>
public static class CommissionActionPresentation
{
    public static CommissionActionView Apply(
        bool roleAllowed,
        bool allowed,
        string? reason,
        bool workspaceReadOnly,
        bool mutation)
    {
        if (!roleAllowed) return new CommissionActionView(false, false, null);
        if (workspaceReadOnly && mutation)
            return new CommissionActionView(true, false, TenantAccessPolicy.ReadOnlyWorkspaceMessage);
        // A reason is tooltip text: it belongs only on a disabled control.
        return new CommissionActionView(true, allowed, allowed ? null : reason);
    }

    public static CommissionActionView ManageRules(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, mutation: false);

    public static CommissionActionView CompanyProfile(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, mutation: false);

    public static CommissionActionView Approve(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, mutation: true);

    public static CommissionActionView MarkPaid(bool visible, bool enabled, string? reason, bool readOnly) =>
        Apply(visible, enabled, reason, readOnly, mutation: true);
}
