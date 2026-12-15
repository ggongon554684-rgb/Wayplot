using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.Presenters.Admin.Admin;
using WayPlot.Presenters.Shared.DealsPayments;
using WayPlot.Tests.UI;
using WayPlot.UI.Presentation;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// FIX2 L2 proof. The root cause of "0 payouts" in Commissions while Review lists unpaid payouts
/// is the pending definition: Review treats Approved as unpaid, but CommissionPresentation counted
/// only Pending. These tests lock the shared definition, the load parity, the scope and the
/// Pending to Approved to Paid lifecycle. No visual harness is involved (S16).
/// </summary>
public sealed class Fix2L2Tests
{
    [Fact]
    public void Approved_payouts_are_pending_until_paid_so_commissions_matches_review()
    {
        var rows = new[]
        {
            Row("Ana", 10m, CommissionStatus.Pending),
            Row("Ben", 20m, CommissionStatus.Approved),
            Row("Ana", 30m, CommissionStatus.Paid),
            Row("Ben", 99m, CommissionStatus.Cancelled),
            Row("Ana", 7m, CommissionStatus.PaidNeedsReview)
        };

        var figures = CommissionPresentation.Figures(rows);
        var reviewUnpaid = rows
            .Where(item => item.Status is CommissionStatus.Pending or CommissionStatus.Approved)
            .ToList();

        Assert.Equal(reviewUnpaid.Count, figures.PendingCount);
        Assert.Equal(reviewUnpaid.Sum(item => item.Amount), figures.PendingSum);
        Assert.Equal(30m, figures.PaidSum);
        Assert.Equal(1, figures.PaidNeedsReviewCount);
        Assert.Equal(rows.Length, figures.RowCount);
    }

    [Fact]
    public void Figure_tooltips_describe_pending_plus_approved_and_paid_only()
    {
        Assert.Contains("Approved", CommissionFigures.PendingTooltip);
        Assert.Contains("Pending", CommissionFigures.PendingTooltip);
        Assert.DoesNotContain("Approved", CommissionFigures.PaidTooltip);
        Assert.Contains("Paid", CommissionFigures.PaidTooltip);
    }

    [Fact]
    public async Task Tenant_admin_commissions_load_matches_the_review_unpaid_payout_set()
    {
        var harness = BuildHarness(Roles.TenantAdmin, seedDeals: true);
        SeedPayouts(harness.Store, onlyUnpaid: true);
        var view = new RecordingCommissionsView();
        var presenter = new CommissionsPresenter(
            view, harness.Commissions, harness.User, new FakeTenantFeatures(), null!, null!, null!);

        await presenter.LoadAsync();
        var review = await harness.Review.LoadAsync();

        Assert.True(review.Ok, review.Message);
        Assert.NotEmpty(view.Payouts);
        Assert.Equal(
            view.Payouts.Select(item => item.Id).OrderBy(id => id),
            review.Value!.UnpaidPayouts.Select(item => item.Id).OrderBy(id => id));
        Assert.DoesNotContain(view.Payouts, item => item.Status is CommissionStatus.Paid);
    }

    [Fact]
    public async Task Agent_commissions_load_returns_only_the_agents_own_payouts()
    {
        var store = new CommissionStore();
        var agentA = new FakeCurrentUser(Roles.Agent, Tier.A);
        var agentB = new FakeCurrentUser(Roles.Agent, Tier.A);
        var dealA = SeedDeal(store, agentA.UserId!.Value);
        var dealB = SeedDeal(store, agentB.UserId!.Value);
        store.Commissions.Add(CommissionFor(dealA, agentA.UserId.Value, Roles.Agent, 10m, CommissionStatus.Pending));
        store.Commissions.Add(CommissionFor(dealB, agentB.UserId.Value, Roles.Agent, 20m, CommissionStatus.Approved));
        store.Commissions.Add(CommissionFor(dealA, null, "Company", 30m, CommissionStatus.Pending));
        var service = CommissionServiceFor(store, agentA);
        var view = new RecordingCommissionsView();
        var presenter = new CommissionsPresenter(
            view, service, agentA, new FakeTenantFeatures(), null!, null!, null!);

        await presenter.LoadAsync();

        var own = store.Commissions
            .Where(item => item.RecipientStaffId == agentA.UserId.Value)
            .Select(item => item.Id)
            .OrderBy(id => id);
        Assert.Equal(own, view.Payouts.Select(item => item.Id).OrderBy(id => id));
        Assert.DoesNotContain(view.Payouts, item => item.RecipientRole == "Company");
    }

    [Fact]
    public async Task Confirming_closed_creates_pending_commissions_and_referral_bonus()
    {
        var harness = BuildHarness(Roles.TenantAdmin, seedDeals: false);
        var deal = SeedDeal(harness.Store, harness.StaffId, confirmed: false, referrer: "Referrer One");
        harness.Store.Deals.Add(deal);

        var result = await harness.Deals.ConfirmClosedAsync(deal.Id, ParcelStatus.Sold);

        Assert.True(result.Ok, result.Message);
        Assert.NotEmpty(harness.Store.Commissions);
        Assert.All(harness.Store.Commissions,
            item => Assert.Equal(CommissionStatus.Pending, item.Status));
        var bonus = Assert.Single(harness.Store.Bonuses);
        Assert.Equal(CommissionStatus.Pending, bonus.Status);
        Assert.Equal("Referrer One", bonus.ReferrerName);
    }

    [Fact]
    public async Task Approve_keeps_the_payout_pending_and_mark_paid_moves_it_to_paid_and_out_of_review()
    {
        var harness = BuildHarness(Roles.TenantAdmin, seedDeals: true);
        SeedPayouts(harness.Store, onlyUnpaid: false);
        var pending = harness.Store.Commissions.Single(item => item.Status == CommissionStatus.Pending);
        var approved = harness.Store.Commissions.Single(item => item.Status == CommissionStatus.Approved);

        var approveResult = await harness.Commissions.ApproveAsync(PayoutKind.Commission, pending.Id);
        Assert.True(approveResult.Ok, approveResult.Message);
        Assert.Equal(CommissionStatus.Approved, pending.Status);

        var pendingFigures = CommissionPresentation.Figures(
            (await harness.Commissions.ListAsync()).Value!);
        Assert.Equal(2, pendingFigures.PendingCount);
        Assert.Equal(30m, pendingFigures.PendingSum);

        var reviewAfterApprove = await harness.Review.LoadAsync();
        Assert.Contains(pending.Id, reviewAfterApprove.Value!.UnpaidPayouts.Select(item => item.Id));
        Assert.Contains(approved.Id, reviewAfterApprove.Value.UnpaidPayouts.Select(item => item.Id));

        var paidResult = await harness.Commissions.MarkPaidAsync(PayoutKind.Commission, approved.Id);
        Assert.True(paidResult.Ok, paidResult.Message);
        var unpaidFigures = CommissionPresentation.Figures(
            (await harness.Commissions.ListAsync()).Value!);
        Assert.Equal(1, unpaidFigures.PendingCount);
        Assert.Equal(10m, unpaidFigures.PendingSum);
        Assert.Equal(50m, unpaidFigures.PaidSum);

        var reviewAfterPaid = await harness.Review.LoadAsync();
        Assert.Contains(pending.Id, reviewAfterPaid.Value!.UnpaidPayouts.Select(item => item.Id));
        Assert.DoesNotContain(approved.Id, reviewAfterPaid.Value.UnpaidPayouts.Select(item => item.Id));
    }

    private static PayoutListItem Row(string name, decimal amount, CommissionStatus status) =>
        new(Guid.NewGuid(), Guid.NewGuid(), PayoutKind.Commission, "Contact", "Parcel", name,
            "Agent", amount, status, new DateTime(2026, 11, 20, 19, 58, 0, DateTimeKind.Utc),
            null, false, null, false, null, null);

    private sealed record Harness(
        CommissionStore Store,
        FakeCurrentUser User,
        Guid StaffId,
        CommissionService Commissions,
        DealService Deals,
        AdminReviewPresenter Review);

    private static Harness BuildHarness(string role, bool seedDeals)
    {
        var store = new CommissionStore();
        var user = new FakeCurrentUser(role, Tier.A);
        var staffId = user.UserId!.Value;
        store.Staff.Add(new Staff { Id = staffId, UserId = staffId, FullName = "Admin One", Role = role });
        if (seedDeals) SeedDeal(store, staffId);
        var factory = new CommissionUnitOfWorkFactory(store);
        var events = new EventCollector();
        var clock = new FixedClock();
        var stages = new DefaultPipelineStageProvider();
        var access = new TenantAccessPolicy(user);
        var commissions = new CommissionService(factory, user, clock, new TenantFeatures(Tier.A), access, events);
        var deals = new DealService(
            factory, events, user, clock, commissions, access, TimeProvider.System, stages);
        var review = new AdminReviewPresenter(deals, commissions, stages);
        return new Harness(store, user, staffId, commissions, deals, review);
    }

    private static CommissionService CommissionServiceFor(CommissionStore store, FakeCurrentUser user) =>
        new(new CommissionUnitOfWorkFactory(store), user, new FixedClock(), new TenantFeatures(Tier.A),
            new TenantAccessPolicy(user), new EventCollector());

    private static Deal SeedDeal(
        CommissionStore store, Guid staffId, bool confirmed = true, string? referrer = null)
    {
        var leadId = Guid.NewGuid();
        var parcelId = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var contact = new Contact { Id = contactId, FullName = "Contact" };
        if (!string.IsNullOrWhiteSpace(referrer))
        {
            var external = new ExternalReferrer { FullName = referrer, Phone = "09170001111", PhoneNormalized = "09170001111" };
            contact.Referral = new ContactReferral
            {
                ContactId = contactId,
                Kind = ReferrerKind.External,
                ExternalReferrerId = external.Id,
                ExternalReferrer = external
            };
        }
        var parcel = new Parcel
        {
            Id = parcelId, Label = "Parcel A", Status = ParcelStatus.Reserved,
            Price = 1000m, ReservationFee = 100m
        };
        var lead = new Lead
        {
            Id = leadId, ContactId = contactId, ParcelId = parcelId, Contact = contact, Parcel = parcel,
            Stage = LeadStage.Negotiation, CloseRequested = true, AssignedStaffId = staffId
        };
        var deal = new Deal
        {
            Id = Guid.NewGuid(), LeadId = leadId, Lead = lead, ParcelId = parcelId, Parcel = parcel,
            ContactId = contactId, Contact = contact, AgentStaffId = staffId,
            Price = 1000m, Discount = 0m, ReservationFee = 100m, DownPayment = 0m,
            Status = DealStatus.Current, IsActive = true,
            ConfirmedAtUtc = confirmed
                ? new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc)
                : null,
            Payments = []
        };
        store.Deals.Add(deal);
        return deal;
    }

    private static void SeedPayouts(CommissionStore store, bool onlyUnpaid)
    {
        var deal = store.Deals.First();
        store.Staff.Add(new Staff
        {
            Id = Guid.NewGuid(), UserId = Guid.NewGuid(), FullName = "Agent Two", Role = Roles.Agent
        });
        var rows = new[]
        {
            CommissionFor(deal, deal.AgentStaffId, Roles.Agent, 10m, CommissionStatus.Pending),
            CommissionFor(deal, deal.AgentStaffId, Roles.Agent, 20m, CommissionStatus.Approved)
        };
        if (!onlyUnpaid)
        {
            rows =
            [
                .. rows,
                CommissionFor(deal, deal.AgentStaffId, Roles.Agent, 30m, CommissionStatus.Paid),
                CommissionFor(deal, null, "Company", 99m, CommissionStatus.Cancelled),
                CommissionFor(deal, deal.AgentStaffId, Roles.Agent, 7m, CommissionStatus.PaidNeedsReview)
            ];
        }
        store.Commissions.AddRange(rows);
    }

    private static Commission CommissionFor(
        Deal deal, Guid? staffId, string role, decimal amount, CommissionStatus status) =>
        new()
        {
            Id = Guid.NewGuid(), DealId = deal.Id, Deal = deal,
            RecipientKind = role == "Company" ? CommissionRecipientKind.Company : CommissionRecipientKind.Staff,
            RecipientStaffId = staffId,
            RecipientStaff = staffId is { } sid ? new Staff { Id = sid, FullName = "Staff", Role = role } : null,
            Amount = amount, Status = status,
            CreatedAtUtc = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc)
        };

    private sealed class RecordingCommissionsView : ICommissionsView
    {
        public bool IsDisposed => false;
        public IReadOnlyList<PayoutListItem> Payouts { get; private set; } = [];
        public string Status { get; private set; } = string.Empty;
        public bool IsError { get; private set; }

        public void ShowPayouts(IReadOnlyList<PayoutListItem> payouts) => Payouts = payouts;

        public void ShowStatus(string text, bool isError)
        {
            Status = text;
            IsError = isError;
        }
    }

    private sealed class EventCollector : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    }

    private sealed class CommissionStore
    {
        public List<Commission> Commissions { get; } = [];
        public List<CommissionRuleVersionRecord> RuleVersions { get; } = [];
        public List<ReferralBonus> Bonuses { get; } = [];
        public List<Staff> Staff { get; } = [];
        public List<Setting> Settings { get; } = [];
        public List<Deal> Deals { get; } = [];
        public List<StageHistory> Histories { get; } = [];
        public int Saves { get; private set; }
        public void Save() => Saves++;
    }

    private sealed class CommissionUnitOfWorkFactory(CommissionStore store) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => new CommissionUnitOfWork(store);
    }

    private sealed class CommissionUnitOfWork(CommissionStore store) : ITenantUnitOfWork
    {
        public ICommissionRepository Commissions { get; } = new CommissionRepository(store);
        public ICommissionRuleRepository CommissionRules { get; } = new CommissionRuleRepository(store);
        public IReferralBonusRepository ReferralBonuses { get; } = new ReferralBonusRepository(store);
        public ICampaignRepository Campaigns => null!;
        public IMessageLogRepository MessageLogs => null!;
        public IServiceCaseRepository ServiceCases => null!;
        public IStaffRepository Staff { get; } = new StaffRepository(store);
        public ISettingRepository Settings { get; } = new SettingRepository(store);
        public IDealRepository Deals { get; } = new DealRepository(store);
        public IStageHistoryRepository StageHistories { get; } = new StageHistoryRepository(store);

        public IOwnerRepository Owners => null!;
        public IParcelRepository Parcels => null!;
        public IUtilityRepository Utilities => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IContactRepository Contacts => null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IBranchRepository Branches => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public ILeadRepository Leads => null!;
        public IInteractionRepository Interactions => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IPaymentRepository Payments => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;

        public Task<int> SaveAsync()
        {
            store.Save();
            return Task.FromResult(1);
        }

        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class CommissionRepository(CommissionStore store) : ICommissionRepository
    {
        public Task<Commission?> GetAsync(Guid id) =>
            Task.FromResult(store.Commissions.FirstOrDefault(item => item.Id == id));

        public Task<IReadOnlyList<Commission>> ListAsync(
            Guid? recipientStaffId, Guid? branchId, bool includeCompanyShares)
        {
            IEnumerable<Commission> query = store.Commissions;
            if (recipientStaffId is { } staffId)
                query = query.Where(item => item.RecipientStaffId == staffId);
            if (!includeCompanyShares)
                query = query.Where(item => item.RecipientKind != CommissionRecipientKind.Company);
            return Task.FromResult<IReadOnlyList<Commission>>(query.ToList());
        }

        public Task<IReadOnlyList<Commission>> ListByDealAsync(Guid dealId) =>
            Task.FromResult<IReadOnlyList<Commission>>(
                store.Commissions.Where(item => item.DealId == dealId).ToList());
        public Task<bool> ExistsForDealAsync(Guid dealId) =>
            Task.FromResult(store.Commissions.Any(item => item.DealId == dealId));
        public void Add(Commission commission) => store.Commissions.Add(commission);
    }

    private sealed class CommissionRuleRepository(CommissionStore store) : ICommissionRuleRepository
    {
        public Task<IReadOnlyList<CommissionRuleVersionRecord>> ListVersionsAsync() =>
            Task.FromResult<IReadOnlyList<CommissionRuleVersionRecord>>(store.RuleVersions.ToList());
        public void AddVersion(CommissionRuleVersionRecord version) => store.RuleVersions.Add(version);
    }

    private sealed class ReferralBonusRepository(CommissionStore store) : IReferralBonusRepository
    {
        public Task<ReferralBonus?> GetAsync(Guid id) =>
            Task.FromResult(store.Bonuses.FirstOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<ReferralBonus>> ListAsync(Guid? referrerStaffId, Guid? branchId)
        {
            IEnumerable<ReferralBonus> query = store.Bonuses;
            if (referrerStaffId is { } staffId)
                query = query.Where(item => item.ReferrerStaffId == staffId);
            return Task.FromResult<IReadOnlyList<ReferralBonus>>(query.ToList());
        }
        public Task<IReadOnlyList<ReferralBonus>> ListByDealAsync(Guid dealId) =>
            Task.FromResult<IReadOnlyList<ReferralBonus>>(
                store.Bonuses.Where(item => item.DealId == dealId).ToList());
        public Task<bool> ExistsForDealAsync(Guid dealId) =>
            Task.FromResult(store.Bonuses.Any(item => item.DealId == dealId));
        public void Add(ReferralBonus bonus) => store.Bonuses.Add(bonus);
    }

    private sealed class StaffRepository(CommissionStore store) : IStaffRepository
    {
        public Task<Staff?> GetAsync(Guid staffId) =>
            Task.FromResult(store.Staff.FirstOrDefault(item => item.Id == staffId));
        public Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Staff>>(store.Staff);
        public Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() => throw new NotSupportedException();
        public Task<bool> IsActiveAgentAsync(Guid staffId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) =>
            Task.FromResult<IReadOnlyList<Staff>>(Array.Empty<Staff>());
        public Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds) =>
            Task.FromResult<IReadOnlyList<Staff>>(
                store.Staff.Where(item => staffIds.Contains(item.Id)).ToList());
        public Task<bool> IsActiveReferralStaffAsync(Guid staffId) => throw new NotSupportedException();
        public Task<int> CountActiveTenantAdminsAsync() => throw new NotSupportedException();
    }

    private sealed class SettingRepository(CommissionStore store) : ISettingRepository
    {
        public Task<Setting?> GetForDisplayAsync(string key) => Task.FromResult<Setting?>(null);
        public Task<Setting?> GetByKeyAsync(string key) => Task.FromResult<Setting?>(null);
        public void Add(Setting setting) => store.Settings.Add(setting);
    }

    private sealed class DealRepository(CommissionStore store) : IDealRepository
    {
        public Task<Deal?> GetAsync(Guid id) =>
            Task.FromResult(store.Deals.FirstOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<Deal>>(store.Deals);
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) =>
            Task.FromResult<IReadOnlyList<Deal>>(store.Deals);
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() =>
            Task.FromResult<IReadOnlyList<Deal>>(Array.Empty<Deal>());
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Deal deal) => store.Deals.Add(deal);
        public void Touch(Deal deal) { }
    }

    private sealed class StageHistoryRepository(CommissionStore store) : IStageHistoryRepository
    {
        public Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<StageHistory>>(store.Histories);
        public void Add(StageHistory history) => store.Histories.Add(history);
    }
}
