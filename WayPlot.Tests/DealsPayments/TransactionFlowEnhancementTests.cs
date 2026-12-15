using System.Data;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.AspNetCore.Authorization;
using WayPlot.api.Controllers.Public.Auth;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Tests.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;
using WayPlot.Views.Admin.DealsPayments;
using WayPlot.Views.Shared.Common;
using Xunit;

namespace WayPlot.Tests.DealsPayments;

public sealed class TransactionFlowEnhancementTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ReturnRequestAsync_succeeds_for_tenant_admin_records_reason_and_refuses_non_admins()
    {
        var store = new FakeStore();
        var adminId = Guid.NewGuid();
        var agentId = Guid.NewGuid();
        var managerId = Guid.NewGuid();

        var contact = new Contact { Id = Guid.NewGuid(), FullName = "Carlos Buyer" };
        var parcel = new Parcel
        {
            Id = Guid.NewGuid(),
            Label = "Blk 2 Lot 5",
            Status = ParcelStatus.Reserved,
            Price = 1_500_000m,
            ReservationFee = 25_000m
        };
        var lead = new Lead
        {
            Id = Guid.NewGuid(),
            ContactId = contact.Id,
            Contact = contact,
            ParcelId = parcel.Id,
            Parcel = parcel,
            Stage = LeadStage.Negotiation,
            CloseRequested = true,
            AssignedStaffId = agentId
        };
        var deal = new Deal
        {
            Id = Guid.NewGuid(),
            LeadId = lead.Id,
            Lead = lead,
            ParcelId = parcel.Id,
            Parcel = parcel,
            ContactId = contact.Id,
            Contact = contact,
            AgentStaffId = agentId,
            Price = 1_500_000m,
            Discount = 0m,
            ReservationFee = 25_000m,
            DownPayment = 100_000m,
            Status = DealStatus.Current,
            IsActive = true,
            ConfirmedAtUtc = null
        };
        store.Deals.Add(deal);

        var agentService = BuildDealService(store, Roles.Agent, agentId);
        var agentResult = await agentService.ReturnRequestAsync(deal.Id, "Agent try");
        Assert.False(agentResult.Ok);

        var managerService = BuildDealService(store, Roles.BranchManager, managerId, Guid.NewGuid());
        var managerResult = await managerService.ReturnRequestAsync(deal.Id, "Manager try");
        Assert.False(managerResult.Ok);

        var adminService = BuildDealService(store, Roles.TenantAdmin, adminId);
        var adminResult = await adminService.ReturnRequestAsync(deal.Id, "Upload Buyer Valid ID first");

        Assert.True(adminResult.Ok, adminResult.Message);
        Assert.Equal(DealStatus.Cancelled, deal.Status);
        Assert.False(deal.IsActive);
        Assert.False(lead.CloseRequested);
        Assert.Equal(ParcelStatus.Available, parcel.Status);
        var history = Assert.Single(store.StageHistories);
        Assert.Equal("Closed request returned: Upload Buyer Valid ID first", history.Note);
    }

    [Fact]
    public void StatementOfAccountBuilder_renders_encoded_html_aging_buckets_and_payments()
    {
        Assert.Equal("Current", StatementOfAccountBuilder.OverdueAgingLabel(0));
        Assert.Equal("1–30 days overdue", StatementOfAccountBuilder.OverdueAgingLabel(15));
        Assert.Equal("31–60 days overdue", StatementOfAccountBuilder.OverdueAgingLabel(45));
        Assert.Equal("60+ days overdue (RA 6552 notice window)", StatementOfAccountBuilder.OverdueAgingLabel(75));

        var dealId = Guid.NewGuid();
        var deal = new DealListItem(
            dealId, Guid.NewGuid(), "Ana <script>alert(1)</script> Buyer", "Blk 1 Lot 2",
            LeadStage.Closed, false, 1_200_000m, 50_000m, 200_000m, 20_000m, 0m, 950_000m,
            DealStatus.Overdue, true, true, Now.AddMonths(-3), ParcelStatus.Sold, true, false);
        var summary = new DealSummaryDto(
            dealId, Guid.NewGuid(), Guid.NewGuid(), "Blk 1 Lot 2", DealType.Sale,
            DealStatus.Overdue, 1_150_000m, 200_000m, 15_000m, 950_000m, 17.39m,
            Now.AddDays(-70), 25_000m, 50_000m, 70, 2, 12, 2m, false, "Ben Agent",
            null, null, null, null);
        var payments = new[]
        {
            new DealPaymentDto(Guid.NewGuid(), dealId, Now.AddDays(-60), 200_000m, PaymentMethod.BankTransfer,
                "OR-1001", PaymentStatus.Confirmed, "Ben Agent", null),
            new DealPaymentDto(Guid.NewGuid(), dealId, Now.AddDays(-2), 15_000m, PaymentMethod.GCash,
                "GC-2002", PaymentStatus.AwaitingAdmin, "Ben Agent", null)
        };

        var html = StatementOfAccountBuilder.BuildHtml(
            deal, summary, payments, "Santos Land & Realty", Now);

        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
        Assert.Contains("Santos Land &amp; Realty", html, StringComparison.Ordinal);
        Assert.Contains("60+ days overdue (RA 6552 notice window)", html, StringComparison.Ordinal);
        Assert.Contains("OR-1001", html, StringComparison.Ordinal);
        Assert.Contains("GC-2002", html, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfirmClosedDialog_SetClosingDocuments_marks_attached_and_missing_types()
    {
        using var dialog = new ConfirmClosedDialog();
        dialog.CreateControl();

        dialog.SetClosingDocuments(
            [new DocumentListItem(Guid.NewGuid(), DocumentType.BuyerId, "id.jpg", 1024, "Ana", Now)],
            []);

        var section = Field<FormSection>(dialog, "_checklistSection");
        var label = Field<Label>(dialog, "_checklistLabel");
        dialog.Show();
        try
        {
            Assert.True(section.Visible);
        }
        finally
        {
            dialog.Hide();
        }
        Assert.Contains("[Attached] Buyer ID", label.Text, StringComparison.Ordinal);
        Assert.Contains("[Missing] Contract or Deed of Sale", label.Text, StringComparison.Ordinal);
        Assert.Contains("[Missing] Title or Tax Declaration", label.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuthController_ChangePassword_requires_authorize_and_rejects_bad_inputs()
    {
        var method = typeof(AuthController).GetMethod(nameof(AuthController.ChangePassword));
        Assert.NotNull(method);
        Assert.NotNull(method!.GetCustomAttribute<AuthorizeAttribute>());

        var controller = new AuthController(null!, null!, null!, new FixedClock());

        var emptyCurrent = await controller.ChangePassword(new ChangePasswordRequest("", "NewPass#123"), CancellationToken.None);
        Assert.False(emptyCurrent.Ok);

        var emptyNew = await controller.ChangePassword(new ChangePasswordRequest("Demo#2026", ""), CancellationToken.None);
        Assert.False(emptyNew.Ok);

        var same = await controller.ChangePassword(new ChangePasswordRequest("Demo#2026", "Demo#2026"), CancellationToken.None);
        Assert.False(same.Ok);
        Assert.Contains("differs", same.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ChangePasswordDialog_validates_short_identical_and_mismatched_passwords()
    {
        using var dialog = new ChangePasswordDialog();
        dialog.CreateControl();

        var current = Field<TextBox>(dialog, "_currentPassword");
        var next = Field<TextBox>(dialog, "_newPassword");
        var confirm = Field<TextBox>(dialog, "_confirmPassword");
        var errorRow = Field<FieldRow>(dialog, "_errorRow");
        var save = Field<Button>(dialog, "_save");

        dialog.Show();
        try
        {
            current.Text = "OldPass#1";
            next.Text = "short";
            confirm.Text = "short";
            save.PerformClick();
            Assert.False(string.IsNullOrWhiteSpace(errorRow.ErrorText));

            next.Text = "OldPass#1";
            confirm.Text = "OldPass#1";
            save.PerformClick();
            Assert.Contains("differs", errorRow.ErrorText, StringComparison.OrdinalIgnoreCase);

            next.Text = "NewPass#2026";
            confirm.Text = "Different#2026";
            save.PerformClick();
            Assert.Contains("match", errorRow.ErrorText, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            dialog.Hide();
        }
    }

    private static T Field<T>(object target, string name) =>
        (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;

    private static DealService BuildDealService(
        FakeStore store, string role, Guid userId, Guid? branchId = null)
    {
        var user = new FakeCurrentUser(role, Tier.B, userId: userId, branchId: branchId);
        var factory = new FakeUowFactory(store);
        var events = new RecordingEvents();
        var clock = new FixedClock();
        var access = new TenantAccessPolicy(user);
        var features = new TenantFeatures(user);
        var commissions = new CommissionService(factory, user, clock, features, access, events);
        return new DealService(
            factory, events, user, clock, commissions, access,
            TimeProvider.System, new DefaultPipelineStageProvider());
    }

    private sealed class FakeStore
    {
        public List<Deal> Deals { get; } = [];
        public List<StageHistory> StageHistories { get; } = [];
        public List<Commission> Commissions { get; } = [];
        public List<ReferralBonus> Bonuses { get; } = [];
        public List<CommissionRuleVersionRecord> Rules { get; } = [];
    }

    private sealed class FakeUowFactory(FakeStore store) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => new FakeUow(store);
    }

    private sealed class FakeUow(FakeStore store) : ITenantUnitOfWork
    {
        public IDealRepository Deals { get; } = new FakeDealRepo(store);
        public IStageHistoryRepository StageHistories { get; } = new FakeStageHistoryRepo(store);
        public ICommissionRepository Commissions { get; } = new FakeCommissionRepo(store);
        public ICommissionRuleRepository CommissionRules { get; } = new FakeRuleRepo(store);
        public IReferralBonusRepository ReferralBonuses { get; } = new FakeBonusRepo(store);
        public IOwnerRepository Owners => null!;
        public IParcelRepository Parcels => null!;
        public IUtilityRepository Utilities => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IContactRepository Contacts => null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IStaffRepository Staff => null!;
        public IBranchRepository Branches => null!;
        public ISettingRepository Settings => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public ILeadRepository Leads => null!;
        public IInteractionRepository Interactions => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IPaymentRepository Payments => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;
        public ICampaignRepository Campaigns => null!;
        public IMessageLogRepository MessageLogs => null!;
        public IServiceCaseRepository ServiceCases => null!;

        public Task<int> SaveAsync() => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeDealRepo(FakeStore store) : IDealRepository
    {
        public Task<Deal?> GetAsync(Guid id) => Task.FromResult(store.Deals.FirstOrDefault(d => d.Id == id));
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<Deal>>(store.Deals.ToList());
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() => throw new NotSupportedException();
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) => throw new NotSupportedException();
        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public void Add(Deal deal) => store.Deals.Add(deal);
        public void Touch(Deal deal) { }
    }

    private sealed class FakeStageHistoryRepo(FakeStore store) : IStageHistoryRepository
    {
        public Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<StageHistory>>(store.StageHistories.Where(h => h.LeadId == leadId).ToList());
        public void Add(StageHistory history) => store.StageHistories.Add(history);
    }

    private sealed class FakeCommissionRepo(FakeStore store) : ICommissionRepository
    {
        public Task<Commission?> GetAsync(Guid id) => Task.FromResult(store.Commissions.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Commission>> ListAsync(Guid? recipientStaffId, Guid? branchId, bool includeCompanyShares) =>
            Task.FromResult<IReadOnlyList<Commission>>(store.Commissions.ToList());
        public Task<IReadOnlyList<Commission>> ListByDealAsync(Guid dealId) =>
            Task.FromResult<IReadOnlyList<Commission>>(store.Commissions.Where(c => c.DealId == dealId).ToList());
        public Task<bool> ExistsForDealAsync(Guid dealId) =>
            Task.FromResult(store.Commissions.Any(c => c.DealId == dealId));
        public void Add(Commission commission) => store.Commissions.Add(commission);
    }

    private sealed class FakeRuleRepo(FakeStore store) : ICommissionRuleRepository
    {
        public Task<IReadOnlyList<CommissionRuleVersionRecord>> ListVersionsAsync() =>
            Task.FromResult<IReadOnlyList<CommissionRuleVersionRecord>>(store.Rules.ToList());
        public void AddVersion(CommissionRuleVersionRecord version) => store.Rules.Add(version);
    }

    private sealed class FakeBonusRepo(FakeStore store) : IReferralBonusRepository
    {
        public Task<ReferralBonus?> GetAsync(Guid id) => Task.FromResult(store.Bonuses.FirstOrDefault(b => b.Id == id));
        public Task<IReadOnlyList<ReferralBonus>> ListAsync(Guid? referrerStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<ReferralBonus>>(store.Bonuses.ToList());
        public Task<IReadOnlyList<ReferralBonus>> ListByDealAsync(Guid dealId) =>
            Task.FromResult<IReadOnlyList<ReferralBonus>>(store.Bonuses.Where(b => b.DealId == dealId).ToList());
        public Task<bool> ExistsForDealAsync(Guid dealId) =>
            Task.FromResult(store.Bonuses.Any(b => b.DealId == dealId));
        public void Add(ReferralBonus bonus) => store.Bonuses.Add(bonus);
    }

    private sealed class RecordingEvents : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => Now;
    }
}
