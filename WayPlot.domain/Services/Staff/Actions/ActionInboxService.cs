using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.domain.Services.Staff.Actions;

/// <summary>
/// The Tier B reminder inbox. The scope comes from the same TenantAccessPolicy every other service uses,
/// so an Agent sees reminders for their own leads and deals, a Branch Manager for their branch, and a
/// Tenant Admin for the workspace. Reminders are computed from the records, so loading writes nothing;
/// the only row this service writes is the tenant Setting that records a dismissal.
/// </summary>
public sealed class ActionInboxService(
    ITenantUnitOfWorkFactory uowFactory,
    TenantAccessPolicy access,
    TimeProvider timeProvider) : IActionInboxService
{
    private const string LoadFailed =
        "The reminders could not be loaded. Check the database connection and try again.";

    /// <summary>
    /// The rule for dismissing, so the screen can mute the control with the same reason the service
    /// refuses with. Read-only workspaces and read-only roles get the same message in both places.
    /// </summary>
    public RuleResult DismissPermission() => access.RequireDataMutation("dismiss a reminder");

    public async Task<ServiceResult<ActionInbox>> LoadAsync()
    {
        var scope = access.GetDataReadScope("reminders");
        if (!scope.Ok)
            return ServiceResult<ActionInbox>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var inbox = await BuildAsync(uow, scope.Value);
            return ServiceResult<ActionInbox>.Success(inbox, inbox.Caption);
        }
        catch (Exception)
        {
            return ServiceResult<ActionInbox>.Fail(LoadFailed);
        }
    }

    /// <summary>
    /// Clears one reminder. The signature must match a reminder the caller can currently see, so an Agent
    /// cannot dismiss somebody else's work, and a reminder that has already changed cannot be cleared blind.
    /// </summary>
    public async Task<ServiceResult<bool>> DismissAsync(string? signature)
    {
        var permission = DismissPermission();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        if (string.IsNullOrWhiteSpace(signature))
            return ServiceResult<bool>.Fail("Select a reminder to dismiss.");

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<bool>.Fail(
                "Cannot dismiss a reminder: your staff account could not be identified. Sign in again.");

        var scope = access.GetDataReadScope("reminders");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        await using var uow = uowFactory.Create();

        ActionInbox inbox;
        try
        {
            inbox = await BuildAsync(uow, scope.Value);
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(LoadFailed);
        }

        var item = inbox.Items.FirstOrDefault(candidate => candidate.Signature == signature);
        if (item is null)
            return ServiceResult<bool>.Fail("That reminder is no longer in your list. Refresh and try again.");

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        try
        {
            await uow.ExecuteInTransactionAsync(async () =>
            {
                var existing = await uow.ActionDismissals.GetAsync(staffId, item.Signature);
                if (existing is not null)
                {
                    existing.DismissedAtUtc = nowUtc;
                }
                else
                {
                    var current = await uow.ActionDismissals.ListForStaffAsync(staffId);
                    var overflow = current.Count + 1 - ActionDismissalJson.MaxEntriesPerStaff;
                    if (overflow > 0)
                    {
                        foreach (var oldest in current
                            .OrderBy(entry => entry.DismissedAtUtc)
                            .ThenBy(entry => entry.Id)
                            .Take(overflow))
                        {
                            uow.ActionDismissals.Remove(oldest);
                        }
                    }

                    uow.ActionDismissals.Add(new ActionDismissalRecord
                    {
                        StaffId = staffId,
                        Signature = item.Signature,
                        DismissedAtUtc = nowUtc
                    });
                }

                await uow.SaveAsync();
            });
        }
        catch (SettingConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail(
                "The reminders were changed at the same time. Refresh and try again.");
        }

        return ServiceResult<bool>.Success(true, $"Reminder for {item.ContactName} dismissed.");
    }

    /// <summary>
    /// Puts a dismissed reminder back for the person who dismissed it. Only that person's own entry can
    /// be removed, so Undo can never reopen a reminder somebody else has cleared.
    /// </summary>
    public async Task<ServiceResult<bool>> RestoreAsync(string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
            return ServiceResult<bool>.Fail("Select a reminder to restore.");

        var permission = DismissPermission();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<bool>.Fail(
                "Cannot restore a reminder: your staff account could not be identified. Sign in again.");

        await using var uow = uowFactory.Create();

        try
        {
            var removed = false;
            await uow.ExecuteInTransactionAsync(async () =>
            {
                var existing = await uow.ActionDismissals.GetAsync(staffId, signature);
                if (existing is null)
                    return;

                uow.ActionDismissals.Remove(existing);
                await uow.SaveAsync();
                removed = true;
            });

            return removed
                ? ServiceResult<bool>.Success(true, "Reminder restored.")
                : ServiceResult<bool>.Fail("That reminder is already back in your list.");
        }
        catch (SettingConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail(
                "The reminders were changed at the same time. Refresh and try again.");
        }
    }

    /// <summary>One scoped load, shared by the screen and by the dismissal check.</summary>
    private async Task<ActionInbox> BuildAsync(ITenantUnitOfWork uow, TenantDataScope scope)
    {
        var nowLocal = timeProvider.GetLocalNow().DateTime;
        var rules = ActionRulesJson.Read(
            (await uow.Settings.GetForDisplayAsync(ActionRulesJson.SettingKey))?.Value);
        // Dismissals are per staff member in the normalized ActionDismissals table.
        IReadOnlyList<ActionDismissal> dismissals = access.CurrentStaffId is { } currentStaffId
            ? (await uow.ActionDismissals.ListForStaffAsync(currentStaffId))
                .Select(entry => new ActionDismissal(entry.Signature, entry.DismissedAtUtc, entry.StaffId))
                .ToList()
            : [];

        // Reminder-shaped queries, not the paged browse lists: the browse order puts the quietest leads
        // and the oldest unpaid deals last, which are exactly the ones a cap would drop first.
        var leads = await uow.Leads.ListForRemindersAsync(scope);
        var deals = await uow.Deals.ListForRemindersAsync(scope);
        var names = await StaffNamesAsync(uow, leads, deals);

        var leadRows = leads
            .Select(lead => new ActionLeadRow(
                lead.Id,
                lead.Contact.FullName,
                lead.Parcel.Label,
                lead.AssignedStaffId is { } id ? ActionInboxBuilder.ResolveAgentName(id, names) : null,
                lead.Stage,
                lead.AppointmentAtUtc,
                lead.LastActivityAtUtc,
                lead.ContactId,
                lead.ParcelId))
            .ToList();

        var dealRows = deals
            .Select(deal => ByteForDeal(deal, names))
            .Where(row => row is not null)
            .Select(row => row!)
            .ToList();

        return ActionInboxBuilder.Build(leadRows, dealRows, rules, nowLocal, dismissals);
    }

    /// <summary>
    /// One deal's next unpaid obligation: the plan is rebuilt from the confirmed date, confirmed
    /// payments are applied oldest obligation first, and the first obligation still short is the one
    /// a reminder should be about.
    /// </summary>
    private static ActionDealRow? ByteForDeal(Deal deal, IReadOnlyDictionary<Guid, string> names)
    {
        if (!deal.IsActive || deal.ConfirmedAtUtc is null)
            return null;
        if (deal.Status is not (DealStatus.Current or DealStatus.Overdue))
            return null;

        var confirmedPaid = deal.Payments
            .Where(payment => payment.Status == PaymentStatus.Confirmed)
            .Sum(payment => payment.Amount);
        var balance = Math.Max(0, deal.Price - deal.Discount - confirmedPaid);
        if (balance <= 0)
            return null;

        var (dueOn, amount) = NextUnpaid(deal, confirmedPaid);
        return new ActionDealRow(
            deal.Id,
            deal.LeadId,
            deal.Lead.Contact.FullName,
            deal.Lead.Parcel.Label,
            ActionInboxBuilder.ResolveAgentName(deal.AgentStaffId, names),
            deal.Status,
            balance,
            dueOn,
            amount,
            deal.Lead.ContactId,
            deal.Lead.ParcelId);
    }

    private static (DateTime? DueOn, decimal Amount) NextUnpaid(Deal deal, decimal confirmedPaid)
    {
        if (deal.ConfirmedAtUtc is not { } confirmedAtUtc)
            return (null, 0);

        var remaining = confirmedPaid;
        foreach (var obligation in DealScheduleBuilder
                     .Build(deal, confirmedAtUtc.ToLocalTime().Date)
                     .OrderBy(item => item.DueDate)
                     .ThenBy(item => item.Sequence))
        {
            var applied = Math.Min(remaining, obligation.Amount);
            remaining -= applied;
            var unpaid = obligation.Amount - applied;
            if (unpaid > 0)
                return (obligation.DueDate, unpaid);
        }

        return (null, 0);
    }

    private static async Task<IReadOnlyDictionary<Guid, string>> StaffNamesAsync(
        ITenantUnitOfWork uow, IReadOnlyList<Lead> leads, IReadOnlyList<Deal> deals)
    {
        var ids = leads.Where(lead => lead.AssignedStaffId is not null)
            .Select(lead => lead.AssignedStaffId!.Value)
            .Concat(deals.Select(deal => deal.AgentStaffId))
            .Distinct()
            .ToArray();
        if (ids.Length == 0)
            return new Dictionary<Guid, string>();

        var staff = await uow.Staff.ListByIdsAsync(ids);
        return staff.ToDictionary(item => item.Id, item => item.FullName);
    }
}
