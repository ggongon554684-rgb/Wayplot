using System.Globalization;
using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.Staff.Actions;

/// <summary>
/// The kinds of reminder the Actions module raises. Each one is a fact the records already hold: a
/// viewing date on the lead, silence on a lead, and the next unpaid obligation on a deal.
/// </summary>
public enum ActionKind { ViewingSoon, ViewingOutcomeMissing, LeadWentQuiet, PaymentDueSoon, PaymentOverdue }

/// <summary>
/// The reminder periods a Tenant Admin can change, read from the tenant Setting. Defaults come from
/// the documented flows: a lead that goes quiet after 3 days is flagged, a viewing is flagged inside
/// the week before it, and a payment is flagged in the week before it is due.
/// </summary>
public sealed record ActionRules(int ViewingLeadDays = 7, int QuietDays = 3, int PaymentLeadDays = 7)
{
    public static readonly ActionRules Default = new();
}

/// <summary>The lead facts a reminder needs. Built by the service from rows the pipeline already reads.</summary>
public sealed record ActionLeadRow(
    Guid LeadId,
    string ContactName,
    string ParcelLabel,
    string? AgentName,
    LeadStage Stage,
    DateTime? AppointmentAtUtc,
    DateTime LastActivityAtUtc,
    Guid? ContactId = null,
    Guid? ParcelId = null);

/// <summary>One deal's next unpaid obligation, already worked out from its plan and confirmed payments.</summary>
public sealed record ActionDealRow(
    Guid DealId,
    Guid LeadId,
    string ContactName,
    string ParcelLabel,
    string? AgentName,
    DealStatus Status,
    decimal Balance,
    DateTime? NextDueOn,
    decimal NextDueAmount,
    Guid? ContactId = null,
    Guid? ParcelId = null);

/// <summary>
/// One reminder, in plain English, with the record it points at and how late or how near it is.
/// <paramref name="Signature"/> names the exact fact the reminder was raised for, so a dismissal can
/// clear this reminder without hiding a later one raised for a changed date, amount or activity.
/// </summary>
public sealed record ActionItem(
    ActionKind Kind,
    Guid LeadId,
    Guid? DealId,
    string ContactName,
    string ParcelLabel,
    string? AgentName,
    string Detail,
    DateTime? DueOn,
    decimal? Amount,
    int Days,
    string Signature,
    Guid? ContactId = null,
    Guid? ParcelId = null)
{
    /// <summary>Overdue money and a viewing nobody reported back on come before the softer nudges.</summary>
    public bool IsUrgent => Kind is ActionKind.PaymentOverdue or ActionKind.ViewingOutcomeMissing;
}

/// <summary>
/// One reminder a person has cleared. The signature pins the fact it was raised for, and the staff ID
/// keeps that clearance in one person's inbox: an Agent clearing a reminder must not empty an Admin's.
/// </summary>
public sealed record ActionDismissal(string Signature, DateTime DismissedAtUtc, Guid StaffId);

/// <summary>Everything one load of the Actions screen shows.</summary>
public sealed record ActionInbox(IReadOnlyList<ActionItem> Items, ActionRules Rules, string Caption);

/// <summary>
/// Turns lead and deal rows into reminders. Pure: no clock, database or screen, so every threshold,
/// every dismissal and every ordering can be tested directly. Urgent items first, then the nearest date.
/// </summary>
public static class ActionInboxBuilder
{
    public static ActionInbox Build(
        IReadOnlyList<ActionLeadRow> leads,
        IReadOnlyList<ActionDealRow> deals,
        ActionRules rules,
        DateTime nowLocal,
        IReadOnlyList<ActionDismissal>? dismissals = null)
    {
        ArgumentNullException.ThrowIfNull(leads);
        ArgumentNullException.ThrowIfNull(deals);
        ArgumentNullException.ThrowIfNull(rules);

        var dismissed = DismissedSignatures(dismissals);
        var raised = new List<ActionItem>();
        var today = nowLocal.Date;

        foreach (var deal in deals)
        {
            if (deal.Balance <= 0 || deal.Status is not (DealStatus.Current or DealStatus.Overdue))
                continue;
            if (deal.NextDueOn is not { } dueDate)
                continue;

            var days = (dueDate.Date - today).Days;
            if (days < 0)
                raised.Add(DealItem(deal, ActionKind.PaymentOverdue, -days, dueDate,
                    $"Payment of {Peso(deal.NextDueAmount)} was due on {dueDate:d MMM yyyy}, {Days(-days)} ago."));
            else if (days <= rules.PaymentLeadDays)
                raised.Add(DealItem(deal, ActionKind.PaymentDueSoon, days, dueDate,
                    days == 0
                        ? $"Payment of {Peso(deal.NextDueAmount)} is due today."
                        : $"Payment of {Peso(deal.NextDueAmount)} is due in {Days(days)}."));
        }

        foreach (var lead in leads)
        {
            if (lead.Stage is LeadStage.Closed or LeadStage.Lost)
                continue;

            if (lead.AppointmentAtUtc is { } appointmentUtc)
            {
                var appointment = appointmentUtc.ToLocalTime();
                var days = (appointment.Date - today).Days;
                if (days >= 0 && days <= rules.ViewingLeadDays)
                    raised.Add(LeadItem(lead, ActionKind.ViewingSoon, days, appointment,
                        days == 0
                            ? $"Viewing today at {appointment:h:mm tt}."
                            : $"Viewing in {Days(days)}, on {appointment:d MMM} at {appointment:h:mm tt}."));
                else if (days < 0 && lead.Stage == LeadStage.Viewing)
                    raised.Add(LeadItem(lead, ActionKind.ViewingOutcomeMissing, -days, appointment,
                        $"The viewing on {appointment:d MMM} has passed; log its outcome."));
                // A lead with a viewing date is not also nagged about going quiet.
                continue;
            }

            var quietDays = (today - lead.LastActivityAtUtc.ToLocalTime().Date).Days;
            if (quietDays >= rules.QuietDays)
                raised.Add(LeadItem(lead, ActionKind.LeadWentQuiet, quietDays, null,
                    $"No activity for {Days(quietDays)}. Send a follow-up."));
        }

        var items = dismissed is null
            ? raised
            : raised.Where(item => !dismissed.Contains(item.Signature)).ToList();

        var ordered = items
            .OrderBy(item => Priority(item.Kind))
            .ThenBy(item => item.Kind is ActionKind.PaymentOverdue or ActionKind.LeadWentQuiet
                ? -item.Days
                : item.Days)
            .ThenBy(item => item.ContactName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new ActionInbox(ordered, rules, Caption(ordered, rules));
    }

    /// <summary>
    /// The staff name for a reminder row. A missing or blank match is unknown, never the customer's own
    /// name: the Agent column answers "whose follow-up is this?", and answering it with the contact's
    /// name is worse than answering "Unassigned".
    /// </summary>
    public static string? ResolveAgentName(Guid staffId, IReadOnlyDictionary<Guid, string> names) =>
        names.TryGetValue(staffId, out var name) && !string.IsNullOrWhiteSpace(name) ? name : null;

    private static HashSet<string>? DismissedSignatures(IReadOnlyList<ActionDismissal>? dismissals)
    {
        if (dismissals is not { Count: > 0 })
            return null;

        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dismissal in dismissals)
        {
            if (!string.IsNullOrWhiteSpace(dismissal.Signature))
                set.Add(dismissal.Signature);
        }

        return set.Count == 0 ? null : set;
    }

    private static int Priority(ActionKind kind) => kind switch
    {
        ActionKind.PaymentOverdue => 0,
        ActionKind.ViewingOutcomeMissing => 1,
        ActionKind.ViewingSoon => 2,
        ActionKind.PaymentDueSoon => 3,
        _ => 4
    };

    private static ActionItem LeadItem(
        ActionLeadRow lead, ActionKind kind, int days, DateTime? dueOn, string detail) =>
        new(kind, lead.LeadId, null, lead.ContactName, lead.ParcelLabel, lead.AgentName,
            detail, dueOn, null, days, LeadSignature(kind, lead, dueOn), lead.ContactId, lead.ParcelId);

    private static ActionItem DealItem(
        ActionDealRow deal, ActionKind kind, int days, DateTime dueOn, string detail) =>
        new(kind, deal.LeadId, deal.DealId, deal.ContactName, deal.ParcelLabel, deal.AgentName,
            detail, dueOn, deal.NextDueAmount, days, PaymentSignature(deal, dueOn),
            deal.ContactId, deal.ParcelId);

    /// <summary>
    /// A viewing reminder is tied to the appointment's instant and a quiet reminder to the last logged
    /// activity, so clearing one clears only that cycle: a new date or new activity raises a new reminder.
    /// </summary>
    private static string LeadSignature(ActionKind kind, ActionLeadRow lead, DateTime? dueOn) =>
        kind == ActionKind.LeadWentQuiet
            ? $"quiet|{lead.LeadId:N}|{lead.LastActivityAtUtc.Ticks}"
            : $"viewing|{lead.LeadId:N}|{dueOn?.Ticks ?? 0}";

    /// <summary>
    /// A payment reminder is tied to the obligation it is about. A partial payment changes the remaining
    /// amount, and the next schedule change moves the date, so either raises the reminder again.
    /// </summary>
    private static string PaymentSignature(ActionDealRow deal, DateTime dueOn) =>
        $"payment|{deal.DealId:N}|{dueOn.Ticks}|{deal.NextDueAmount.ToString(CultureInfo.InvariantCulture)}";

    private static string Caption(IReadOnlyList<ActionItem> items, ActionRules rules) =>
        items.Count == 0
            ? $"Nothing needs attention. Quiet leads are flagged after {Days(rules.QuietDays)} without activity."
            : $"{items.Count} reminder(s): " +
              $"{items.Count(item => item.Kind == ActionKind.PaymentOverdue)} overdue payment(s), " +
              $"{items.Count(item => item.Kind == ActionKind.ViewingOutcomeMissing)} viewing(s) without an outcome, " +
              $"{items.Count(item => item.Kind == ActionKind.ViewingSoon)} viewing(s) coming up, " +
              $"{items.Count(item => item.Kind == ActionKind.PaymentDueSoon)} payment(s) due soon, " +
              $"{items.Count(item => item.Kind == ActionKind.LeadWentQuiet)} quiet lead(s).";

    private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", CultureInfo.InvariantCulture);
}

/// <summary>
/// The tenant setting that changes the reminder periods. A missing, unreadable or partial setting
/// falls back per field to <see cref="ActionRules.Default"/>, so a hand-written row can move one period.
/// </summary>
public static class ActionRulesJson
{
    public const string SettingKey = "action-reminder-rules.v1";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static ActionRules Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return ActionRules.Default;

        Payload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<Payload>(json, Options);
        }
        catch (JsonException)
        {
            return ActionRules.Default;
        }
        if (payload is null) return ActionRules.Default;

        var defaults = ActionRules.Default;
        return new ActionRules(
            Period(payload.ViewingLeadDays, defaults.ViewingLeadDays, minimum: 0),
            Period(payload.QuietDays, defaults.QuietDays, minimum: 1),
            Period(payload.PaymentLeadDays, defaults.PaymentLeadDays, minimum: 0));
    }

    /// <summary>
    /// A missing or out-of-range period falls back, so a hand-written row can move one number and leave
    /// the rest alone. A viewing or payment period of 0 is meaningful: flag only on the day itself. A
    /// quiet-lead period of 0 would flag every open lead, so it falls back.
    /// </summary>
    private static int Period(int? value, int fallback, int minimum) =>
        value is { } period && period >= minimum ? period : fallback;

    /// <summary>
    /// The version metadata an edit writes. A row from before the editor, or one typed by hand, has none
    /// and reads as version 0, which is what the editor shows as "defaults, never saved".
    /// </summary>
    public static ActionRulesVersion ReadVersion(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return ActionRulesVersion.None;

        VersionPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<VersionPayload>(json, Options);
        }
        catch (JsonException)
        {
            return ActionRulesVersion.None;
        }
        if (payload?.Version is not > 0) return ActionRulesVersion.None;

        return new ActionRulesVersion(payload.Version.Value, payload.ChangedAtUtc, payload.ChangedBy);
    }

    /// <summary>
    /// Writes the three periods under their documented names plus the version metadata. The reader ignores
    /// unknown fields, so an older build still loads this row and a newer build still loads a hand-typed one.
    /// </summary>
    public static string Write(ActionRules rules, int version, DateTime changedAtUtc, string? changedBy) =>
        JsonSerializer.Serialize(new SavedPayload(
            rules.ViewingLeadDays, rules.QuietDays, rules.PaymentLeadDays,
            version, changedAtUtc, changedBy));

    private sealed record Payload(int? ViewingLeadDays, int? QuietDays, int? PaymentLeadDays);

    private sealed record VersionPayload(int? Version, DateTime? ChangedAtUtc, string? ChangedBy);

    private sealed record SavedPayload(
        int ViewingLeadDays,
        int QuietDays,
        int PaymentLeadDays,
        int Version,
        DateTime ChangedAtUtc,
        string? ChangedBy);
}

/// <summary>The version an edit wrote. <see cref="None"/> means the row has never been saved by the editor.</summary>
public sealed record ActionRulesVersion(int Version, DateTime? ChangedAtUtc, string? ChangedBy)
{
    public static readonly ActionRulesVersion None = new(0, null, null);
}

/// <summary>
/// The tenant setting that records which reminders each staff member has already cleared. Dismissing
/// stores only what the records cannot answer: who cleared it, which fact, and when. The oldest entries
/// fall out past the caps, so one tenant setting cannot grow without bound and a busy staff member
/// cannot push a colleague's entries out.
/// </summary>
public static class ActionDismissalJson
{
    public const string SettingKey = "action-dismissals.v1";
    public const int MaxEntriesPerStaff = 200;
    public const int MaxEntries = 2000;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static IReadOnlyList<ActionDismissal> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];

        Payload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<Payload>(json, Options);
        }
        catch (JsonException)
        {
            return [];
        }
        if (payload?.Dismissals is not { Count: > 0 } entries) return [];

        return entries
            .Where(entry => !string.IsNullOrWhiteSpace(entry?.Signature))
            .Select(entry => new ActionDismissal(entry!.Signature!, entry.DismissedAtUtc, entry.StaffId))
            .ToList();
    }

    /// <summary>
    /// Drops one person's dismissal of one reminder, which is what Undo puts back. Nobody else's
    /// entries move, so an Agent undoing never disturbs an Admin's cleared list.
    /// </summary>
    public static IReadOnlyList<ActionDismissal> Remove(
        IReadOnlyList<ActionDismissal> current, string signature, Guid staffId) =>
        current.Where(item => !(item.StaffId == staffId
            && string.Equals(item.Signature, signature, StringComparison.Ordinal))).ToList();

    /// <summary>Only the dismissals that belong to one staff member's inbox.</summary>
    public static IReadOnlyList<ActionDismissal> ForStaff(
        IReadOnlyList<ActionDismissal> dismissals, Guid staffId) =>
        dismissals.Where(item => item.StaffId == staffId).ToList();

    public static string Write(IEnumerable<ActionDismissal> dismissals) =>
        JsonSerializer.Serialize(
            new Payload(dismissals
                .Where(item => !string.IsNullOrWhiteSpace(item.Signature))
                .Select(item => (Entry?)new Entry(item.Signature, item.DismissedAtUtc, item.StaffId))
                .ToList()),
            Options);

    /// <summary>
    /// Adds one dismissal for one staff member, replacing that staff member's earlier entry for the same
    /// signature. Each staff member keeps their newest entries; the whole setting keeps its newest overall.
    /// </summary>
    public static IReadOnlyList<ActionDismissal> Add(
        IReadOnlyList<ActionDismissal> current, ActionDismissal added)
    {
        var kept = current
            .Where(item => !(item.StaffId == added.StaffId
                && string.Equals(item.Signature, added.Signature, StringComparison.Ordinal)))
            .Append(added)
            .OrderBy(item => item.DismissedAtUtc)
            .ToList();

        var perStaff = kept
            .GroupBy(item => item.StaffId)
            .SelectMany(group => group.Skip(Math.Max(0, group.Count() - MaxEntriesPerStaff)))
            .OrderBy(item => item.DismissedAtUtc)
            .ToList();

        return perStaff.Count <= MaxEntries
            ? perStaff
            : perStaff.Skip(perStaff.Count - MaxEntries).ToList();
    }

    private sealed record Payload(List<Entry?>? Dismissals);

    private sealed record Entry(string? Signature, DateTime DismissedAtUtc, Guid StaffId);
}
