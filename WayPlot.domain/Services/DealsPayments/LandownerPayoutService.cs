using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.DealsPayments;

namespace WayPlot.domain.Services.DealsPayments;

public sealed class LandownerPayoutService(
    ITenantUnitOfWorkFactory uowFactory,
    TenantAccessPolicy access,
    IClock clock,
    IDomainEventDispatcher events) : ILandownerPayoutService
{
    public async Task<ServiceResult<LandownerPayoutsSummary>> ListPayoutsForDealAsync(Guid dealId)
    {
        var permission = access.RequireLandownerPayoutAccess("view");
        if (!permission.Ok)
            return ServiceResult<LandownerPayoutsSummary>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var deal = await uow.Deals.GetAsync(dealId);
        if (deal is null)
            return ServiceResult<LandownerPayoutsSummary>.Fail("That deal was not found.");
        if (deal.Parcel?.Owner is not { } owner)
            return ServiceResult<LandownerPayoutsSummary>.Fail("The deal's parcel owner could not be loaded.");

        var payouts = await uow.LandownerPayouts.ListByDealAsync(dealId);
        var recordedByIds = payouts
            .Where(payout => payout.RecordedByStaffId is not null)
            .Select(payout => payout.RecordedByStaffId!.Value)
            .Distinct()
            .ToArray();
        var recordedBy = recordedByIds.Length == 0
            ? []
            : await uow.Staff.ListByIdsAsync(recordedByIds);
        var names = recordedBy.ToDictionary(staff => staff.Id, staff => staff.FullName);
        var items = payouts.Select(payout => new LandownerPayoutListItem(
            payout.Id,
            owner.Name,
            payout.Amount,
            LandownerPayoutRules.ToLocalTime(payout.PaidAtUtc),
            payout.Reference,
            payout.RecordedByStaffId is { } staffId && names.TryGetValue(staffId, out var name) ? name : null))
            .ToList();

        var received = LandownerPayoutRules.ConfirmedPaymentsReceived(deal.Payments);
        var paidOut = LandownerPayoutRules.TotalPaidOut(payouts);
        var remaining = LandownerPayoutRules.RemainingPayable(received, paidOut);
        var disabledReason = LandownerPayoutRules.EligibilityFailure(deal.Status, deal.ConfirmedAtUtc)
            ?? (remaining <= 0 ? "There is no remaining amount payable from confirmed payments." : null);

        return ServiceResult<LandownerPayoutsSummary>.Success(new LandownerPayoutsSummary(
            deal.Id,
            owner.Name,
            items,
            received,
            paidOut,
            remaining,
            disabledReason is null,
            disabledReason));
    }

    public async Task<ServiceResult<LandownerPayoutListItem>> RecordPayoutAsync(RecordLandownerPayoutRequest request)
    {
        var permission = access.RequireLandownerPayoutAccess("record");
        if (!permission.Ok)
            return ServiceResult<LandownerPayoutListItem>.Fail(permission.Message);
        if (access.CurrentStaffId is not { } recordedByStaffId)
            return ServiceResult<LandownerPayoutListItem>.Fail(
                "Cannot record a landowner payout: your staff account could not be identified. Sign in again.");

        var amountError = LandownerPayoutRules.ValidateAmount(request.Amount);
        if (amountError is not null)
            return ServiceResult<LandownerPayoutListItem>.Fail(amountError);

        var reference = LandownerPayoutRules.NormalizeReference(request.Reference);
        var referenceError = LandownerPayoutRules.ValidateReference(reference);
        if (referenceError is not null)
            return ServiceResult<LandownerPayoutListItem>.Fail(referenceError);

        var paidAtUtc = LandownerPayoutRules.ToUtc(request.PaidDate);
        var dateError = LandownerPayoutRules.ValidateDate(paidAtUtc, clock.UtcNow);
        if (dateError is not null)
            return ServiceResult<LandownerPayoutListItem>.Fail(dateError);

        await using var uow = uowFactory.Create();
        var result = ServiceResult<LandownerPayoutListItem>.Fail("The payout was not recorded.");
        PayoutChanged? payoutChanged = null;

        try
        {
            await uow.ExecuteInTransactionAsync(async () =>
            {
                var deal = await uow.Deals.GetAsync(request.DealId);
                if (deal is null)
                {
                    result = ServiceResult<LandownerPayoutListItem>.Fail("That deal was not found.");
                    return;
                }
                if (deal.Parcel?.Owner is not { } owner)
                {
                    result = ServiceResult<LandownerPayoutListItem>.Fail("The deal's parcel owner could not be loaded.");
                    return;
                }

                var eligibilityError = LandownerPayoutRules.EligibilityFailure(deal.Status, deal.ConfirmedAtUtc);
                if (eligibilityError is not null)
                {
                    result = ServiceResult<LandownerPayoutListItem>.Fail(eligibilityError);
                    return;
                }

                var payouts = await uow.LandownerPayouts.ListByDealAsync(deal.Id);
                var received = LandownerPayoutRules.ConfirmedPaymentsReceived(deal.Payments);
                var paidOut = LandownerPayoutRules.TotalPaidOut(payouts);
                var remaining = LandownerPayoutRules.RemainingPayable(received, paidOut);
                if (remaining <= 0)
                {
                    result = ServiceResult<LandownerPayoutListItem>.Fail(
                        "There is no remaining amount payable from confirmed payments.");
                    return;
                }
                var capError = LandownerPayoutRules.ValidateAgainstRemaining(request.Amount, remaining);
                if (capError is not null)
                {
                    result = ServiceResult<LandownerPayoutListItem>.Fail(capError);
                    return;
                }
                if (LandownerPayoutRules.IsDuplicate(payouts, reference, request.Amount))
                {
                    result = ServiceResult<LandownerPayoutListItem>.Fail(
                        "A payout with this reference and amount is already recorded for the deal.");
                    return;
                }

                var payout = new LandownerPayout
                {
                    DealId = deal.Id,
                    Deal = deal,
                    OwnerId = owner.Id,
                    Amount = request.Amount,
                    PaidAtUtc = paidAtUtc,
                    Reference = reference,
                    RecordedByStaffId = recordedByStaffId
                };
                uow.LandownerPayouts.Add(payout);
                uow.Deals.Touch(deal);
                await uow.SaveAsync();

                payoutChanged = new PayoutChanged(deal.Id, payout.Id, PayoutKind.LandownerPayout, clock.UtcNow);
                result = ServiceResult<LandownerPayoutListItem>.Success(
                    new LandownerPayoutListItem(
                        payout.Id,
                        owner.Name,
                        payout.Amount,
                        LandownerPayoutRules.ToLocalTime(payout.PaidAtUtc),
                        payout.Reference,
                        null),
                    "Landowner payout recorded.");
            });
        }
        catch (DealLifecycleConcurrencyConflictException)
        {
            return ServiceResult<LandownerPayoutListItem>.Fail(
                "The payout was not recorded because the deal changed concurrently. Reload and try again.");
        }

        if (!result.Ok)
            return result;
        if (payoutChanged is null)
            return ServiceResult<LandownerPayoutListItem>.Fail("The payout was not recorded. Reload and try again.");

        await events.DispatchAsync(payoutChanged);
        return result;
    }
}
