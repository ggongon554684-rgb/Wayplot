using System.Text.Json;
using System.Text.Json.Serialization;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Master;

namespace WayPlot.domain.Services.Staff.DealsPayments;

public sealed class CommissionService(
    ITenantUnitOfWorkFactory uowFactory,
    ICurrentUser user,
    IClock clock,
    ITenantFeatures features,
    TenantAccessPolicy access,
    IDomainEventDispatcher events) : ICommissionService
{
    private const string RulesSettingKey = "deals.commission-rules";
    private const string CompanyRecipientRole = "Company";
    private const string DefaultChangedBy = "System default";
    private const decimal MaximumAmount = 9999999999999999.99m;

    // Safe fallback so a missing rules row never blocks a Closed deal or its dependent payouts.
    private const decimal DefaultCommissionPercent = 5m;
    private const decimal DefaultAgentSharePercent = 50m;
    private const decimal DefaultCompanySharePercent = 50m;
    private const decimal DefaultReferralAmount = 100m;
    private static readonly JsonSerializerOptions RuleJsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<ServiceResult<CommissionRulesSnapshot>> GetRulesAsync()
    {
        var scope = access.GetDataReadScope("commission rules");
        if (!scope.Ok)
            return ServiceResult<CommissionRulesSnapshot>.Fail(scope.Message);
        if (user.Role != Roles.TenantAdmin)
            return ServiceResult<CommissionRulesSnapshot>.Fail("Only a Tenant Admin can view commission rules.");

        await using var uow = uowFactory.Create();
        var snapshot = ReadRules(await uow.CommissionRules.ListVersionsAsync());

        // Show the fallback as version 0 so the dialog is populated and the first save writes version 1.
        if (snapshot.Current is null)
            snapshot = snapshot with { Current = DefaultRules(clock.UtcNow) };

        return ServiceResult<CommissionRulesSnapshot>.Success(snapshot);
    }

    public async Task<ServiceResult<CommissionRulesSnapshot>> SaveRulesAsync(CommissionRulesRequest request)
    {
        var permission = access.RequireTenantAdmin("change commission rules");
        if (!permission.Ok)
            return ServiceResult<CommissionRulesSnapshot>.Fail(permission.Message);
        if (user.Role != Roles.TenantAdmin)
            return ServiceResult<CommissionRulesSnapshot>.Fail("Only a Tenant Admin can change commission rules.");

        var validation = ValidateRules(request);
        if (validation is not null)
            return ServiceResult<CommissionRulesSnapshot>.Fail(validation);

        await using var uow = uowFactory.Create();
        var current = ReadRules(await uow.CommissionRules.ListVersionsAsync());
        if (request.ExpectedVersion != (current.Current?.Version ?? 0))
            return ServiceResult<CommissionRulesSnapshot>.Fail("Commission rules changed concurrently. Reload and try again.");
        var overrideValidation = await ValidateOverridesAsync(uow, request.Overrides);
        if (overrideValidation is not null)
            return ServiceResult<CommissionRulesSnapshot>.Fail(overrideValidation);

        var nextVersionNumber = (current.Current?.Version ?? 0) + 1;
        var overrides = request.Overrides?.ToList() ?? [];
        var version = new CommissionRulesVersion(
            nextVersionNumber,
            clock.UtcNow,
            user.UserName,
            request.CommissionType,
            request.CommissionAmount,
            request.AgentSharePercent,
            request.CompanySharePercent,
            request.BranchManagerSharePercent,
            request.ReferralType,
            request.ReferralAmount,
            request.PayableTiming,
            overrides);
        var history = current.History.Append(version).ToList();

        var record = new CommissionRuleVersionRecord
        {
            RuleVersion = nextVersionNumber,
            ChangedAtUtc = version.ChangedAtUtc,
            ChangedBy = version.ChangedBy,
            CommissionType = version.CommissionType,
            CommissionAmount = version.CommissionAmount,
            AgentSharePercent = version.AgentSharePercent,
            CompanySharePercent = version.CompanySharePercent,
            BranchManagerSharePercent = version.BranchManagerSharePercent,
            ReferralType = version.ReferralType,
            ReferralAmount = version.ReferralAmount,
            PayableTiming = version.PayableTiming
        };
        foreach (var item in overrides)
        {
            if (item.Scope == CommissionOverrideScope.Agent)
            {
                record.AgentOverrides.Add(new CommissionRuleAgentOverride
                {
                    RuleVersionId = record.Id,
                    RuleVersion = record,
                    StaffId = item.TargetId,
                    CalculationType = item.Type,
                    Amount = item.Amount
                });
            }
            else if (item.Scope == CommissionOverrideScope.Parcel)
            {
                record.ParcelOverrides.Add(new CommissionRuleParcelOverride
                {
                    RuleVersionId = record.Id,
                    RuleVersion = record,
                    ParcelId = item.TargetId,
                    CalculationType = item.Type,
                    Amount = item.Amount
                });
            }
        }
        uow.CommissionRules.AddVersion(record);

        try
        {
            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
        }
        catch (SettingConcurrencyConflictException)
        {
            return ServiceResult<CommissionRulesSnapshot>.Fail("Commission rules changed concurrently. Reload and try again.");
        }
        await events.DispatchAsync(new TenantSettingChanged(RulesSettingKey, clock.UtcNow));
        return ServiceResult<CommissionRulesSnapshot>.Success(
            new CommissionRulesSnapshot(version, history),
            $"Commission rules saved as version {version.Version}.");
    }

    public async Task<ServiceResult<IReadOnlyList<PayoutListItem>>> ListAsync()
    {
        var scope = access.GetDataReadScope("commissions and referral bonuses");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<PayoutListItem>>.Fail(scope.Message);
        var staffId = scope.Value.Kind == TenantDataScopeKind.Agent
            ? scope.Value.StaffId
            : scope.Value.Kind == TenantDataScopeKind.Branch ? access.CurrentStaffId : null;
        var branchId = scope.Value.Kind == TenantDataScopeKind.Branch ? scope.Value.BranchId : null;
        var includeCompanyShares = scope.Value.Kind == TenantDataScopeKind.Tenant;

        if (user.Role == Roles.TenantAdmin)
        {
            var backfill = await EnsureMissingFullyPaidAsync();
            if (!backfill.Ok)
                return ServiceResult<IReadOnlyList<PayoutListItem>>.Fail(backfill.Message);
        }

        await using var uow = uowFactory.Create();
        var payableTiming = await GetPayableTimingAsync(uow);
        var commissions = await uow.Commissions.ListAsync(staffId, branchId, includeCompanyShares);
        var bonuses = await uow.ReferralBonuses.ListAsync(staffId, branchId);
        var staffIds = commissions
            .Where(item => item.RecipientStaffId is not null)
            .Select(item => item.RecipientStaffId!.Value)
            .Distinct()
            .ToArray();
        var staff = await uow.Staff.ListByIdsAsync(staffIds);
        var staffById = staff.ToDictionary(member => member.Id);

        var items = commissions.Select(item =>
        {
            var isCompany = item.RecipientKind == CommissionRecipientKind.Company;
            var staffMember = item.RecipientStaff
                ?? (item.RecipientStaffId is { } recipientId && staffById.TryGetValue(recipientId, out var loaded)
                    ? loaded
                    : null);
            var recipientName = isCompany
                ? "Company"
                : staffMember?.FullName ?? "Unassigned";
            var recipientRole = isCompany
                ? CompanyRecipientRole
                : staffMember?.Role ?? Roles.Agent;
            return ToPayoutItem(
                item.Id, item.DealId, PayoutKind.Commission,
                item.Deal.Lead.Contact.FullName, item.Deal.Lead.Parcel.Label,
                recipientName, recipientRole, item.Amount, item.Status,
                item.CreatedAtUtc, item.PaidAtUtc, item.Deal.BranchId, item.Deal, payableTiming);
        }).Concat(bonuses.Select(item =>
            ToPayoutItem(
                item.Id, item.DealId, PayoutKind.ReferralBonus,
                item.Deal.Lead.Contact.FullName, item.Deal.Lead.Parcel.Label,
                item.ReferrerName, "Referral", item.Amount, item.Status,
                item.CreatedAtUtc, item.PaidAtUtc, item.Deal.BranchId, item.Deal, payableTiming)))
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .ToList();

        return ServiceResult<IReadOnlyList<PayoutListItem>>.Success(items);
    }

    public Task<ServiceResult<bool>> ApproveAsync(PayoutKind kind, Guid payoutId) =>
        ChangeStatusAsync(kind, payoutId, markPaid: false);

    public Task<ServiceResult<bool>> MarkPaidAsync(PayoutKind kind, Guid payoutId) =>
        ChangeStatusAsync(kind, payoutId, markPaid: true);

    internal async Task<ServiceResult<bool>> AddForConfirmedDealAsync(ITenantUnitOfWork uow, Deal deal)
    {
        var commissionExists = await uow.Commissions.ExistsForDealAsync(deal.Id);
        var hasReferrer = HasReferrer(deal.Lead.Contact);
        var bonusExists = !hasReferrer || await uow.ReferralBonuses.ExistsForDealAsync(deal.Id);
        if (commissionExists && bonusExists)
            return ServiceResult<bool>.Success(true);

        var rules = ReadRules(await uow.CommissionRules.ListVersionsAsync());
        return await AddMissingPayoutsAsync(
            uow, deal, PayoutRules(rules), commissionExists, bonusExists);
    }

    internal async Task<IReadOnlyList<PayoutChanged>> HandleDealEndedAsync(
        ITenantUnitOfWork uow, Guid dealId, DateTime occurredAtUtc)
    {
        var changed = new List<PayoutChanged>();
        foreach (var commission in await uow.Commissions.ListByDealAsync(dealId))
        {
            if (UpdateEndedStatus(commission))
                changed.Add(new PayoutChanged(dealId, commission.Id, PayoutKind.Commission, occurredAtUtc));
        }
        foreach (var bonus in await uow.ReferralBonuses.ListByDealAsync(dealId))
        {
            if (UpdateEndedStatus(bonus))
                changed.Add(new PayoutChanged(dealId, bonus.Id, PayoutKind.ReferralBonus, occurredAtUtc));
        }
        return changed;
    }

    private async Task<ServiceResult<bool>> EnsureMissingFullyPaidAsync()
    {
        await using var uow = uowFactory.Create();
        var deals = await uow.Deals.ListFullyPaidMissingCommissionAsync();
        if (deals.Count == 0)
            return ServiceResult<bool>.Success(true);

        var rules = ReadRules(await uow.CommissionRules.ListVersionsAsync());
        var current = PayoutRules(rules);

        foreach (var deal in deals)
        {
            var result = await AddMissingPayoutsAsync(uow, deal, current,
                commissionExists: false,
                bonusExists: await uow.ReferralBonuses.ExistsForDealAsync(deal.Id));
            if (!result.Ok)
                return result;
        }

        try
        {
            await uow.SaveAsync();
        }
        catch (DealLifecycleConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("Payout generation was interrupted by a concurrent change. Reload and try again.");
        }
        return ServiceResult<bool>.Success(true);
    }

    private async Task<ServiceResult<bool>> AddMissingPayoutsAsync(
        ITenantUnitOfWork uow,
        Deal deal,
        CommissionRulesVersion rules,
        bool commissionExists,
        bool bonusExists)
    {
        var agentSharePercent = rules.AgentSharePercent;
        var branchManagerSharePercent = rules.BranchManagerSharePercent;
        if (!commissionExists && features.Branching && deal.BranchId is { } splitBranchId && uow.Branches is not null)
        {
            var branchSplit = await uow.Branches.GetSplitAsync(splitBranchId);
            if (branchSplit is not null)
            {
                agentSharePercent = branchSplit.AgentPercent;
                branchManagerSharePercent = branchSplit.BranchPercent;
            }
        }

        global::WayPlot.domain.Entities.Staff? branchManager = null;
        if (!commissionExists && branchManagerSharePercent > 0)
        {
            if (!features.Branching)
                return ServiceResult<bool>.Fail("Branch Manager commission shares are available only in Tier C.");
            if (deal.BranchId is not { } branchId)
                return ServiceResult<bool>.Fail("This deal has no branch for its configured Branch Manager share.");

            var managers = await uow.Staff.ListActiveBranchManagersAsync(branchId);
            if (managers.Count != 1)
                return ServiceResult<bool>.Fail(
                    managers.Count == 0
                        ? "Assign an active Branch Manager to this deal's branch before confirming Closed."
                        : "More than one active Branch Manager is assigned to this branch; ask your Tenant Admin to resolve it.");
            branchManager = managers[0];
        }

        if (!commissionExists)
        {
            var netPrice = deal.Price - deal.Discount;
            var commissionRule = ResolveCommissionOverride(rules, deal.AgentStaffId, deal.ParcelId);
            var commissionType = commissionRule?.Type ?? rules.CommissionType;
            var commissionAmount = commissionRule?.Amount ?? rules.CommissionAmount;
            var total = commissionRule is null
                ? CalculateAmount(netPrice, rules.CommissionType, rules.CommissionAmount)
                : CalculateAmount(netPrice, commissionType, commissionAmount);
            var agentAmount = decimal.Round(total * agentSharePercent / 100m, 2, MidpointRounding.AwayFromZero);
            var managerAmount = decimal.Round(total * branchManagerSharePercent / 100m, 2, MidpointRounding.AwayFromZero);
            if (agentAmount + managerAmount > total)
                managerAmount = total - agentAmount;
            var companyAmount = total - agentAmount - managerAmount;

            if (agentAmount > 0)
                uow.Commissions.Add(NewCommission(deal, CommissionRecipientKind.Staff, deal.AgentStaffId, agentAmount,
                    commissionType, commissionAmount));
            if (managerAmount > 0 && branchManager is not null)
                uow.Commissions.Add(NewCommission(deal, CommissionRecipientKind.Staff, branchManager.Id, managerAmount,
                    commissionType, commissionAmount));
            if (companyAmount > 0)
                uow.Commissions.Add(NewCommission(deal, CommissionRecipientKind.Company, null, companyAmount,
                    commissionType, commissionAmount));
        }

        var contact = deal.Lead.Contact;
        if (!bonusExists && HasReferrer(contact))
        {
            var referrer = await ResolveReferrerAsync(uow, contact);
            if (referrer.Error is not null)
                return ServiceResult<bool>.Fail(referrer.Error);
            var amount = CalculateAmount(deal.Price - deal.Discount, rules.ReferralType, rules.ReferralAmount);
            if (amount <= 0)
                return ServiceResult<bool>.Fail("The referral rule produces no payable amount for this deal.");

            uow.ReferralBonuses.Add(new ReferralBonus
            {
                DealId = deal.Id,
                ReferrerKind = referrer.Kind,
                ReferrerContactId = referrer.ContactId,
                ReferrerStaffId = referrer.StaffId,
                ExternalReferrerId = referrer.ExternalReferrerId,
                ReferrerName = referrer.Name!,
                Amount = amount,
                Status = CommissionStatus.Pending
            });
        }

        return ServiceResult<bool>.Success(true);
    }

    private sealed record ResolvedReferrer(
        ReferrerKind Kind,
        Guid? ContactId,
        Guid? StaffId,
        Guid? ExternalReferrerId,
        string? Name,
        string? Error);

    private async Task<ResolvedReferrer> ResolveReferrerAsync(
        ITenantUnitOfWork uow, Contact contact)
    {
        var referral = contact.Referral;
        if (referral is null || referral.IsDeleted)
            return new(ReferrerKind.External, null, null, null, null,
                "The lead's referrer has no name; correct the contact before confirming Closed.");

        if (referral.Kind == ReferrerKind.Contact && referral.ReferrerContactId is { } contactId)
        {
            var referrer = await uow.Contacts.GetAsync(contactId);
            return referrer is null
                ? new(ReferrerKind.Contact, null, null, null, null,
                    "The lead's referrer contact is no longer available; correct the contact before confirming Closed.")
                : new(ReferrerKind.Contact, contactId, null, null, referrer.FullName, null);
        }

        if (referral.Kind == ReferrerKind.Staff && referral.ReferrerStaffId is { } staffId)
        {
            var staff = await uow.Staff.ListByIdsAsync([staffId]);
            var referrer = staff.SingleOrDefault(member => member.Id == staffId && member.IsActive);
            return referrer is null
                ? new(ReferrerKind.Staff, null, null, null, null,
                    "The lead's referrer staff member is inactive or unavailable; correct the contact before confirming Closed.")
                : new(ReferrerKind.Staff, null, staffId, null, referrer.FullName, null);
        }

        var external = referral.ExternalReferrer
            ?? (referral.ExternalReferrerId is { } extId ? await uow.ExternalReferrers.GetAsync(extId) : null);
        return external is null || string.IsNullOrWhiteSpace(external.FullName)
            ? new(ReferrerKind.External, null, null, null, null,
                "The lead's referrer has no name; correct the contact before confirming Closed.")
            : new(ReferrerKind.External, null, null, external.Id, external.FullName.Trim(), null);
    }

    private async Task<ServiceResult<bool>> ChangeStatusAsync(PayoutKind kind, Guid payoutId, bool markPaid)
    {
        var permission = access.RequireTenantAdmin(markPaid ? "pay a commission or referral bonus" : "approve a commission or referral bonus");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        if (user.Role != Roles.TenantAdmin)
            return ServiceResult<bool>.Fail("Only a Tenant Admin can approve or pay commissions and referral bonuses.");
        if (kind is not (PayoutKind.Commission or PayoutKind.ReferralBonus))
            return ServiceResult<bool>.Fail("Select a commission or referral bonus payout type.");

        await using var uow = uowFactory.Create();
        var payableTiming = markPaid
            ? await GetPayableTimingAsync(uow)
            : CommissionPayableTiming.AfterDownPayment;
        Guid dealId;
        var now = clock.UtcNow;

        if (kind == PayoutKind.Commission)
        {
            var commission = await uow.Commissions.GetAsync(payoutId);
            if (commission is null)
                return ServiceResult<bool>.Fail("That commission was not found.");
            dealId = commission.DealId;
            var expected = markPaid ? CommissionStatus.Approved : CommissionStatus.Pending;
            if (commission.Status != expected)
                return ServiceResult<bool>.Fail(markPaid
                    ? "Only an approved commission can be marked Paid."
                    : "Only a pending commission can be approved.");
            if (markPaid && PaidBlockedReason(commission.Deal, payableTiming) is { } reason)
                return ServiceResult<bool>.Fail(reason);

            commission.Status = markPaid ? CommissionStatus.Paid : CommissionStatus.Approved;
            if (markPaid) commission.PaidAtUtc = now;
        }
        else
        {
            var bonus = await uow.ReferralBonuses.GetAsync(payoutId);
            if (bonus is null)
                return ServiceResult<bool>.Fail("That referral bonus was not found.");
            dealId = bonus.DealId;
            var expected = markPaid ? CommissionStatus.Approved : CommissionStatus.Pending;
            if (bonus.Status != expected)
                return ServiceResult<bool>.Fail(markPaid
                    ? "Only an approved referral bonus can be marked Paid."
                    : "Only a pending referral bonus can be approved.");
            if (markPaid && PaidBlockedReason(bonus.Deal, payableTiming) is { } reason)
                return ServiceResult<bool>.Fail(reason);

            bonus.Status = markPaid ? CommissionStatus.Paid : CommissionStatus.Approved;
            if (markPaid) bonus.PaidAtUtc = now;
        }

        try
        {
            await uow.SaveAsync();
        }
        catch (DealLifecycleConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("The payout was not changed because it changed concurrently. Reload and try again.");
        }
        catch (ParcelConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("The payout was not changed because the parcel changed concurrently. Reload and try again.");
        }
        await events.DispatchAsync(new PayoutChanged(dealId, payoutId, kind, now));
        return ServiceResult<bool>.Success(true, markPaid ? "Payout marked Paid." : "Payout approved.");
    }

    private static PayoutListItem ToPayoutItem(
        Guid id,
        Guid dealId,
        PayoutKind kind,
        string contactName,
        string parcelLabel,
        string recipientName,
        string recipientRole,
        decimal amount,
        CommissionStatus status,
        DateTime createdAtUtc,
        DateTime? paidAtUtc,
        Guid? branchId,
        Deal deal,
        CommissionPayableTiming payableTiming)
    {
        var paidBlockedReason = PaidBlockedReason(deal, payableTiming);
        return new PayoutListItem(
            id, dealId, kind, contactName, parcelLabel, recipientName, recipientRole,
            amount, status, createdAtUtc, paidAtUtc,
            status == CommissionStatus.Pending,
            null,
            status == CommissionStatus.Approved && paidBlockedReason is null,
            paidBlockedReason,
            branchId);
    }

    private static string? PaidBlockedReason(Deal deal, CommissionPayableTiming payableTiming)
    {
        if (deal.Status is DealStatus.Cancelled or DealStatus.Defaulted)
            return "This deal is cancelled or defaulted.";
        if (deal.ConfirmedAtUtc is null)
            return "The deal must be confirmed before its payout can be Paid.";
        if (payableTiming == CommissionPayableTiming.AfterDownPayment && deal.DownPayment > 0)
        {
            var confirmed = deal.Payments
                .Where(payment => payment.Status == PaymentStatus.Confirmed)
                .Sum(payment => payment.Amount);
            var confirmedTowardDownPayment = Math.Max(0m, confirmed - deal.ReservationFee);
            if (confirmedTowardDownPayment < deal.DownPayment)
                return "Wait until confirmed payments reach the deal's down payment.";
        }

        return null;
    }

    private CommissionRulesVersion PayoutRules(CommissionRulesSnapshot rules) =>
        rules.Current ?? DefaultRules(clock.UtcNow);

    private static CommissionRulesVersion DefaultRules(DateTime changedAtUtc) => new(
        0,
        changedAtUtc,
        DefaultChangedBy,
        CommissionCalculationType.Percent,
        DefaultCommissionPercent,
        DefaultAgentSharePercent,
        DefaultCompanySharePercent,
        0m,
        CommissionCalculationType.Fixed,
        DefaultReferralAmount,
        CommissionPayableTiming.AfterDownPayment);

    private async Task<CommissionPayableTiming> GetPayableTimingAsync(ITenantUnitOfWork uow)
    {
        var versions = await uow.CommissionRules.ListVersionsAsync();
        return versions.Count == 0
            ? CommissionPayableTiming.AfterDownPayment
            : versions.OrderBy(v => v.RuleVersion).Last().PayableTiming;
    }

    private static CommissionPayableTiming ReadPayableTiming(Setting? setting)
    {
        const CommissionPayableTiming defaultTiming = CommissionPayableTiming.AfterDownPayment;
        if (setting is null || string.IsNullOrWhiteSpace(setting.Value))
            return defaultTiming;

        try
        {
            using var document = JsonDocument.Parse(setting.Value);
            if (!document.RootElement.TryGetProperty("History", out var history)
                || history.ValueKind != JsonValueKind.Array
                || history.GetArrayLength() == 0)
                return defaultTiming;

            var latest = history.EnumerateArray().Last();
            if (!latest.TryGetProperty(nameof(CommissionRulesVersion.PayableTiming), out var value))
                return defaultTiming;
            if (value.ValueKind == JsonValueKind.Number
                && value.TryGetInt32(out var numeric)
                && Enum.IsDefined(typeof(CommissionPayableTiming), numeric))
                return (CommissionPayableTiming)numeric;
            if (value.ValueKind == JsonValueKind.String
                && Enum.TryParse<CommissionPayableTiming>(value.GetString(), out var parsed)
                && Enum.IsDefined(parsed))
                return parsed;
        }
        catch (JsonException)
        {
            return defaultTiming;
        }

        return defaultTiming;
    }

    private static Commission NewCommission(
        Deal deal, CommissionRecipientKind recipientKind, Guid? recipientStaffId,
        decimal amount,
        CommissionCalculationType commissionType, decimal commissionAmount) =>
        new()
        {
            DealId = deal.Id,
            RecipientKind = recipientKind,
            RecipientStaffId = recipientStaffId,
            Rate = commissionType == CommissionCalculationType.Percent ? commissionAmount : null,
            Amount = amount,
            Status = CommissionStatus.Pending
        };

    private static decimal CalculateAmount(
        decimal dealPrice, CommissionCalculationType type, decimal amount) =>
        type == CommissionCalculationType.Percent
            ? decimal.Round(dealPrice * amount / 100m, 2, MidpointRounding.AwayFromZero)
            : amount;

    private static bool HasReferrer(Contact contact) =>
        contact.Referral is { IsDeleted: false };

    private static bool UpdateEndedStatus(Commission commission)
    {
        if (commission.Status is CommissionStatus.Pending or CommissionStatus.Approved)
        {
            commission.Status = CommissionStatus.Cancelled;
            return true;
        }
        else if (commission.Status == CommissionStatus.Paid)
        {
            commission.Status = CommissionStatus.PaidNeedsReview;
            return true;
        }
        return false;
    }

    private static bool UpdateEndedStatus(ReferralBonus bonus)
    {
        if (bonus.Status is CommissionStatus.Pending or CommissionStatus.Approved)
        {
            bonus.Status = CommissionStatus.Cancelled;
            return true;
        }
        else if (bonus.Status == CommissionStatus.Paid)
        {
            bonus.Status = CommissionStatus.PaidNeedsReview;
            return true;
        }
        return false;
    }

    private string? ValidateRules(CommissionRulesRequest request)
    {
        if (!Enum.IsDefined(request.CommissionType) || !Enum.IsDefined(request.ReferralType))
            return "Choose a valid commission and referral calculation type.";
        if (!Enum.IsDefined(request.PayableTiming))
            return "Choose a valid payout timing.";
        if (!ValidRuleAmount(request.CommissionType, request.CommissionAmount))
            return "The commission amount must be greater than zero and within the supported range.";
        if (!ValidRuleAmount(request.ReferralType, request.ReferralAmount))
            return "The referral bonus amount must be greater than zero and within the supported range.";
        if (!ValidShare(request.AgentSharePercent) || !ValidShare(request.CompanySharePercent)
            || !ValidShare(request.BranchManagerSharePercent))
            return "Each recipient share must be between 0 and 100 with at most two decimal places.";
        if (!features.Branching && request.BranchManagerSharePercent != 0)
            return "Branch Manager shares can be configured only for Tier C.";
        if (request.AgentSharePercent + request.CompanySharePercent + request.BranchManagerSharePercent != 100m)
            return "Agent, company, and Branch Manager shares must total exactly 100%.";

        return null;
    }

    private static async Task<string?> ValidateOverridesAsync(
        ITenantUnitOfWork uow, IReadOnlyList<CommissionRuleOverride>? overrides)
    {
        if (overrides is null)
            return null;
        if (overrides.Count > 500)
            return "Commission rules can contain no more than 500 overrides.";
        if (overrides.GroupBy(item => (item.Scope, item.TargetId)).Any(group => group.Count() > 1))
            return "Each Agent or parcel can have only one commission override.";

        var agents = (await uow.Staff.ListActiveAgentsAsync()).Select(item => item.Id).ToHashSet();
        var parcels = (await uow.Parcels.ListAsync()).Select(item => item.Id).ToHashSet();
        foreach (var item in overrides)
        {
            if (!Enum.IsDefined(item.Scope) || !Enum.IsDefined(item.Type)
                || !ValidRuleAmount(item.Type, item.Amount))
                return "Each override needs a valid Agent or parcel, calculation type, and amount.";
            if (item.Scope == CommissionOverrideScope.Agent && !agents.Contains(item.TargetId))
                return "Overrides can be set only for active Agents.";
            if (item.Scope == CommissionOverrideScope.Parcel && !parcels.Contains(item.TargetId))
                return "Overrides can be set only for existing parcels.";
        }
        return null;
    }

    private static bool ValidRuleAmount(CommissionCalculationType type, decimal amount) =>
        amount > 0
        && (type == CommissionCalculationType.Percent ? amount <= 100m : amount <= MaximumAmount)
        && decimal.Round(amount, 2) == amount;

    private static bool ValidShare(decimal value) =>
        value >= 0 && value <= 100m && decimal.Round(value, 2) == value;

    private static CommissionRuleOverride? ResolveCommissionOverride(
        CommissionRulesVersion rules, Guid agentStaffId, Guid parcelId) =>
        rules.Overrides?.FirstOrDefault(rule =>
            rule.Scope == CommissionOverrideScope.Agent && rule.TargetId == agentStaffId)
        ?? rules.Overrides?.FirstOrDefault(rule =>
            rule.Scope == CommissionOverrideScope.Parcel && rule.TargetId == parcelId);

    private static CommissionRulesSnapshot ReadRules(IReadOnlyList<CommissionRuleVersionRecord> versions)
    {
        if (versions.Count == 0)
            return new CommissionRulesSnapshot(null, Array.Empty<CommissionRulesVersion>());

        var history = versions
            .OrderBy(record => record.RuleVersion)
            .Select(record =>
            {
                var overrides = record.AgentOverrides
                    .Where(o => !o.IsDeleted)
                    .Select(o => new CommissionRuleOverride(CommissionOverrideScope.Agent, o.StaffId, o.CalculationType, o.Amount))
                    .Concat(record.ParcelOverrides
                        .Where(o => !o.IsDeleted)
                        .Select(o => new CommissionRuleOverride(CommissionOverrideScope.Parcel, o.ParcelId, o.CalculationType, o.Amount)))
                    .ToList();
                return new CommissionRulesVersion(
                    record.RuleVersion,
                    record.ChangedAtUtc,
                    record.ChangedBy,
                    record.CommissionType,
                    record.CommissionAmount,
                    record.AgentSharePercent,
                    record.CompanySharePercent,
                    record.BranchManagerSharePercent,
                    record.ReferralType,
                    record.ReferralAmount,
                    record.PayableTiming,
                    overrides);
            })
            .ToList();

        return new CommissionRulesSnapshot(history.LastOrDefault(), history);
    }

    private static bool TryReadRules(Setting? setting, out CommissionRulesSnapshot snapshot)
    {
        if (setting is null || string.IsNullOrWhiteSpace(setting.Value))
        {
            snapshot = new CommissionRulesSnapshot(null, Array.Empty<CommissionRulesVersion>());
            return true;
        }

        try
        {
            var data = JsonSerializer.Deserialize<RulesHistoryData>(setting.Value, RuleJsonOptions);
            if (data?.History is null)
            {
                snapshot = new CommissionRulesSnapshot(null, Array.Empty<CommissionRulesVersion>());
                return false;
            }

            var history = data.History.OrderBy(version => version.Version).ToList();
            snapshot = new CommissionRulesSnapshot(history.LastOrDefault(), history);
            return true;
        }
        catch (JsonException)
        {
            snapshot = new CommissionRulesSnapshot(null, Array.Empty<CommissionRulesVersion>());
            return false;
        }
    }

    private sealed record RulesHistoryData(List<CommissionRulesVersion> History);
}
