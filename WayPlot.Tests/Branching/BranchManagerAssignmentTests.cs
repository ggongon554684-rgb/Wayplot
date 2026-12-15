using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using Xunit;

namespace WayPlot.Tests.Branching;

/// <summary>
/// Service-level checks for the one Branch Manager write: assigning leads, contacts and parcels
/// to Agents of its own branch. Each rule is tested on the service that enforces it, with a fake
/// unit of work, so no screen and no database are involved.
/// </summary>
public sealed class BranchManagerAssignmentTests
{
    private static readonly Guid OwnBranch = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherBranch = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ManagerId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OwnAgentId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid OtherAgentId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    // ---------------------------------------------------------------- leads

    [Fact]
    public async Task Branch_manager_reassigns_an_own_branch_lead_to_an_own_branch_agent()
    {
        var store = new FakeStore();
        var lead = Lead(OwnBranch, OwnAgentId);
        store.Leads.Add(lead);
        var service = LeadService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignLeadAsync(lead.Id, OwnAgentId, "Branch desk");

        Assert.True(result.Ok, result.Message);
        Assert.Equal(OwnAgentId, lead.AssignedStaffId);
        Assert.Single(store.Histories);
    }

    [Fact]
    public async Task Branch_manager_cannot_reassign_a_lead_from_another_branch()
    {
        var store = new FakeStore();
        var lead = Lead(OtherBranch, OtherAgentId);
        store.Leads.Add(lead);
        var service = LeadService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignLeadAsync(lead.Id, OwnAgentId);

        Assert.False(result.Ok);
        Assert.Equal("This lead is outside your branch.", result.Message);
        Assert.Equal(OtherAgentId, lead.AssignedStaffId);
    }

    [Fact]
    public async Task Branch_manager_cannot_assign_a_lead_to_an_agent_of_another_branch()
    {
        var store = new FakeStore();
        var lead = Lead(OwnBranch, OwnAgentId);
        store.Leads.Add(lead);
        var service = LeadService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignLeadAsync(lead.Id, OtherAgentId);

        Assert.False(result.Ok);
        Assert.Equal("The destination Agent is not in your branch.", result.Message);
        Assert.Equal(OwnAgentId, lead.AssignedStaffId);
    }

    // ---------------------------------------------------------------- contacts

    [Fact]
    public async Task Branch_manager_reassigns_an_own_branch_contact()
    {
        var store = new FakeStore();
        var contact = Contact(OwnBranch, OwnAgentId);
        store.Contacts.Add(contact);
        var service = LeadService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignContactAsync(contact.Id, OwnAgentId, includeOpenLeads: false);

        Assert.True(result.Ok, result.Message);
        Assert.Equal(OwnAgentId, contact.AssignedStaffId);
    }

    [Fact]
    public async Task Branch_manager_cannot_reassign_a_contact_from_another_branch()
    {
        var store = new FakeStore();
        var contact = Contact(OtherBranch, OtherAgentId);
        store.Contacts.Add(contact);
        var service = LeadService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignContactAsync(contact.Id, OwnAgentId, includeOpenLeads: false);

        Assert.False(result.Ok);
        Assert.Equal("This contact is outside your branch.", result.Message);
        Assert.Equal(OtherAgentId, contact.AssignedStaffId);
    }

    [Fact]
    public async Task Branch_manager_cannot_assign_a_contact_to_an_agent_of_another_branch()
    {
        var store = new FakeStore();
        var contact = Contact(OwnBranch, OwnAgentId);
        store.Contacts.Add(contact);
        var service = LeadService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignContactAsync(contact.Id, OtherAgentId, includeOpenLeads: false);

        Assert.False(result.Ok);
        Assert.Equal("The destination Agent is not in your branch.", result.Message);
        Assert.Equal(OwnAgentId, contact.AssignedStaffId);
    }

    // ---------------------------------------------------------------- parcels

    [Fact]
    public async Task Branch_manager_reassigns_an_own_branch_parcel()
    {
        var store = new FakeStore();
        var parcel = Parcel(OwnBranch, OwnAgentId);
        store.Parcels.Add(parcel);
        var service = ParcelService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignAsync(new ReassignParcelRequest(parcel.Id, OwnAgentId));

        Assert.True(result.Ok, result.Message);
        Assert.Equal(OwnAgentId, parcel.AssignedStaffId);
    }

    [Fact]
    public async Task Branch_manager_cannot_reassign_a_parcel_from_another_branch()
    {
        var store = new FakeStore();
        var parcel = Parcel(OtherBranch, OtherAgentId);
        store.Parcels.Add(parcel);
        var service = ParcelService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignAsync(new ReassignParcelRequest(parcel.Id, OwnAgentId));

        Assert.False(result.Ok);
        Assert.Equal("This parcel is outside your branch.", result.Message);
        Assert.Equal(OtherAgentId, parcel.AssignedStaffId);
    }

    [Fact]
    public async Task Branch_manager_cannot_assign_a_parcel_to_an_agent_of_another_branch()
    {
        var store = new FakeStore();
        var parcel = Parcel(OwnBranch, OwnAgentId);
        store.Parcels.Add(parcel);
        var service = ParcelService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ReassignAsync(new ReassignParcelRequest(parcel.Id, OtherAgentId));

        Assert.False(result.Ok);
        Assert.Equal("The destination Agent is not in your branch.", result.Message);
        Assert.Equal(OwnAgentId, parcel.AssignedStaffId);
    }

    // ---------------------------------------------------------------- other writes stay shut

    [Fact]
    public async Task Branch_manager_cannot_change_a_parcel_price()
    {
        var store = new FakeStore();
        var parcel = Parcel(OwnBranch, OwnAgentId);
        store.Parcels.Add(parcel);
        var service = ParcelAdminService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ChangePriceAsync(
            new ChangeParcelPriceRequest(parcel.Id, 9_000_000m, 300_000m));

        Assert.False(result.Ok);
        Assert.Contains("can only assign parcels", result.Message, StringComparison.Ordinal);
        Assert.NotEqual(9_000_000m, parcel.Price);
    }

    [Fact]
    public async Task Branch_manager_cannot_archive_a_parcel()
    {
        var store = new FakeStore();
        var parcel = Parcel(OwnBranch, OwnAgentId);
        store.Parcels.Add(parcel);
        var service = ParcelAdminService(store, Roles.BranchManager, OwnBranch);

        var result = await service.ArchiveAsync(parcel.Id);

        Assert.False(result.Ok);
        Assert.Contains("can only assign parcels", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_tenant_admin_still_assigns_a_lead_across_branches()
    {
        // The rule change must not narrow the Tenant Admin's existing oversight.
        var store = new FakeStore();
        var lead = Lead(OtherBranch, OtherAgentId);
        store.Leads.Add(lead);
        var service = LeadService(store, Roles.TenantAdmin, branchId: null);

        var result = await service.ReassignLeadAsync(lead.Id, OtherAgentId);

        Assert.True(result.Ok, result.Message);
        Assert.Equal(OtherAgentId, lead.AssignedStaffId);
    }

    // ---------------------------------------------------------------- fixtures

    private static LeadService LeadService(FakeStore store, string role, Guid? branchId)
    {
        var user = new TestUser(role, branchId);
        var access = new TenantAccessPolicy(user);
        return new LeadService(
            new FakeUnitOfWorkFactory(store),
            new RecordingEvents(),
            user,
            new FixedClock(),
            access,
            new DefaultPipelineStageProvider(),
            TimeProvider.System,
            new TenantFeatures(user));
    }

    private static ParcelService ParcelService(FakeStore store, string role, Guid? branchId)
    {
        var user = new TestUser(role, branchId);
        var access = new TenantAccessPolicy(user);
        return new ParcelService(
            new FakeUnitOfWorkFactory(store),
            access,
            new TenantFeatures(user),
            new RecordingEvents(),
            new FixedClock());
    }

    private static ParcelAdminService ParcelAdminService(FakeStore store, string role, Guid? branchId)
    {
        var user = new TestUser(role, branchId);
        var access = new TenantAccessPolicy(user);
        return new ParcelAdminService(
            new FakeUnitOfWorkFactory(store),
            access,
            new DefaultPipelineStageProvider());
    }

    private static Lead Lead(Guid branchId, Guid assignedStaffId) => new()
    {
        Id = Guid.NewGuid(),
        BranchId = branchId,
        AssignedStaffId = assignedStaffId,
        Stage = LeadStage.Contacted,
        Contact = new Contact { FullName = "Buyer" },
        Parcel = new Parcel { Label = "Matina Blk 1 Lot 1" }
    };

    private static Contact Contact(Guid branchId, Guid assignedStaffId) => new()
    {
        Id = Guid.NewGuid(),
        FullName = "Buyer",
        BranchId = branchId,
        AssignedStaffId = assignedStaffId
    };

    private static Parcel Parcel(Guid branchId, Guid assignedStaffId) => new()
    {
        Id = Guid.NewGuid(),
        Label = "Matina Blk 1 Lot 1",
        BranchId = branchId,
        AssignedStaffId = assignedStaffId,
        Price = 1_000_000m,
        ReservationFee = 50_000m,
        Owner = new Owner { Name = "Owner", Phone = "0917 000 0000" }
    };

    private sealed class FakeStore
    {
        public List<Lead> Leads { get; } = [];
        public List<Contact> Contacts { get; } = [];
        public List<Parcel> Parcels { get; } = [];
        public List<StageHistory> Histories { get; } = [];

        public List<Staff> Staff { get; } =
        [
            new() { Id = OwnAgentId, FullName = "Ana", Role = Roles.Agent, IsActive = true, BranchId = OwnBranch },
            new() { Id = OtherAgentId, FullName = "Ben", Role = Roles.Agent, IsActive = true, BranchId = OtherBranch }
        ];
    }

    private sealed class FakeUnitOfWorkFactory(FakeStore store) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => new FakeUnitOfWork(store);
    }

    private sealed class FakeUnitOfWork(FakeStore store) : ITenantUnitOfWork
    {
        public IOwnerRepository Owners => throw new NotSupportedException();
        public IParcelRepository Parcels { get; } = new ParcelRepository(store);
        public IUtilityRepository Utilities => throw new NotSupportedException();
        public IParcelPhotoRepository ParcelPhotos => throw new NotSupportedException();
        public IDocumentRepository Documents => throw new NotSupportedException();
        public IContactRepository Contacts { get; } = new ContactRepository(store);
        public IExternalReferrerRepository ExternalReferrers => throw new NotSupportedException();
        public IStaffRepository Staff { get; } = new StaffRepository(store);
        public IBranchRepository Branches => throw new NotSupportedException();
        public ISettingRepository Settings => throw new NotSupportedException();
        public IActionDismissalRepository ActionDismissals => throw new NotSupportedException();
        public ILeadRepository Leads { get; } = new LeadRepository(store);
        public IInteractionRepository Interactions => throw new NotSupportedException();
        public IStageHistoryRepository StageHistories { get; } = new StageHistoryRepository(store);
        public IDuplicateInquiryRepository DuplicateInquiries => throw new NotSupportedException();
        public IDealRepository Deals => throw new NotSupportedException();
        public IPaymentRepository Payments => throw new NotSupportedException();
        public ILandownerPayoutRepository LandownerPayouts => throw new NotSupportedException();
        public ICommissionRepository Commissions => throw new NotSupportedException();
        public ICommissionRuleRepository CommissionRules => throw new NotSupportedException();
        public IReferralBonusRepository ReferralBonuses => throw new NotSupportedException();
        public ICampaignRepository Campaigns => throw new NotSupportedException();
        public IMessageLogRepository MessageLogs => throw new NotSupportedException();
        public IServiceCaseRepository ServiceCases => throw new NotSupportedException();

        public Task<int> SaveAsync() => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class ParcelRepository(FakeStore store) : IParcelRepository
    {
        public Task<Parcel?> GetAsync(Guid id) =>
            Task.FromResult(store.Parcels.FirstOrDefault(parcel => parcel.Id == id));
        public Task<IReadOnlyList<Parcel>> ListAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelFilterOption>> ListFilterOptionsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null) => throw new NotSupportedException();
        public Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId) => throw new NotSupportedException();
        public void Add(Parcel parcel) => store.Parcels.Add(parcel);
        public void Touch(Parcel parcel) { }
    }

    private sealed class LeadRepository(FakeStore store) : ILeadRepository
    {
        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) =>
            Task.FromResult(store.Leads.FirstOrDefault(lead => lead.Id == id));
        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListAsync(LeadStage? stage, string? search, Guid? assignedStaffId = null,
            TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) => throw new NotSupportedException();
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Lead lead) => store.Leads.Add(lead);
    }

    private sealed class ContactRepository(FakeStore store) : IContactRepository
    {
        public Task<Contact?> GetAsync(Guid id, TenantDataScope? scope = null) =>
            Task.FromResult(store.Contacts.FirstOrDefault(contact => contact.Id == id));
        public Task<IReadOnlyList<Contact>> ListReferralContactsAsync(TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<Contact?> FindByPhoneOrEmailAsync(string? phoneNormalized, string? email) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Contact>> FindMatchesAsync(IReadOnlyCollection<string> phoneNumbers,
            IReadOnlyCollection<string> emails, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Contact>> SearchAsync(string? text, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Contact contact) => store.Contacts.Add(contact);
    }

    private sealed class StaffRepository(FakeStore store) : IStaffRepository
    {
        public Task<Staff?> GetAsync(Guid staffId) =>
            Task.FromResult(store.Staff.FirstOrDefault(staff => staff.Id == staffId));
        public Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() =>
            Task.FromResult<IReadOnlyList<Staff>>(
                store.Staff.Where(staff => staff.IsActive && staff.Role == Roles.Agent).ToList());
        public Task<bool> IsActiveAgentAsync(Guid staffId) => Task.FromResult(
            store.Staff.Any(staff => staff.Id == staffId && staff.IsActive && staff.Role == Roles.Agent));
        public Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds) =>
            Task.FromResult<IReadOnlyList<Staff>>(
                store.Staff.Where(staff => staffIds.Contains(staff.Id)).ToList());
        public Task<bool> IsActiveReferralStaffAsync(Guid staffId) => throw new NotSupportedException();
        public Task<int> CountActiveTenantAdminsAsync() => throw new NotSupportedException();
    }

    private sealed class StageHistoryRepository(FakeStore store) : IStageHistoryRepository
    {
        public Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<StageHistory>>(
                store.Histories.Where(history => history.LeadId == leadId).ToList());
        public void Add(StageHistory history) => store.Histories.Add(history);
    }

    private sealed class RecordingEvents : IDomainEventDispatcher
    {
        public List<IDomainEvent> Events { get; } = [];
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default)
        {
            Events.Add(domainEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
    }

    private sealed class TestUser(string role, Guid? branchId) : ICurrentUser
    {
        public Guid? UserId => role == Roles.TenantAdmin ? ManagerId : ManagerId;
        public string UserName => "tester";
        public Guid? TenantId => Guid.Parse("99999999-9999-9999-9999-999999999999");
        public Guid? BranchId => branchId;
        public string Role => role;
        public Tier? Tier => WayPlot.domain.Common.Tier.C;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }
}
