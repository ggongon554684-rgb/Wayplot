using System.Data;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using Xunit;
using WayPlot.Api.Auth;
using WayPlot.Api.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;

namespace WayPlot.Tests.DataCollection;

/// <summary>
/// Pass B contracts: the contact messages survive the HTTP envelope (a duplicate capture stays a
/// success), PeopleFilter round-trips with its enum names, and the Agent/Branch row scope the desktop
/// applied is the scope the API's request identity still produces.
/// </summary>
public class ContactApiContractTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    private const string ConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantA;Trusted_Connection=True";

    [Fact]
    public async Task A_duplicate_capture_stays_a_success_through_the_client()
    {
        const string message = "Matched an existing contact. Inquiry added to history.";
        var contactId = Guid.NewGuid();
        var sent = new CapturedRequest();

        var client = ClientReturning(
            ServiceResult<CaptureContactResult>.Success(
                new CaptureContactResult(contactId, "Ana Cruz", MatchedExisting: true, InquiryRecorded: true),
                message),
            sent);

        var result = await client.CaptureAsync(new CaptureContactRequest(
            "Ana Cruz", "0917 123 4567", null, LeadSource.WalkIn, ContactType.Customer, true, false));

        Assert.True(result.Ok);
        Assert.Equal(message, result.Message);
        Assert.NotNull(result.Value);
        Assert.Equal(contactId, result.Value!.ContactId);
        Assert.Equal("Ana Cruz", result.Value.FullName);
        Assert.True(result.Value.MatchedExisting);
        Assert.True(result.Value.InquiryRecorded);

        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/v1/contacts", sent.Path);
        Assert.Contains("\"WalkIn\"", sent.Body);
    }

    [Fact]
    public void PeopleFilter_round_trips_through_the_shared_json_options()
    {
        var staffId = Guid.NewGuid();
        var filter = new PeopleFilter(
            new HashSet<PersonKind> { PersonKind.Customer, PersonKind.Landowner, PersonKind.Client },
            "ana",
            staffId,
            200);

        var json = JsonSerializer.Serialize(filter, ApiJson.Options);

        Assert.Contains("\"Customer\"", json);
        Assert.Contains("\"Landowner\"", json);
        Assert.DoesNotContain("\"kinds\":[0", json);

        var back = JsonSerializer.Deserialize<PeopleFilter>(json, ApiJson.Options)!;
        Assert.Equal(3, back.Kinds.Count);
        Assert.Contains(PersonKind.Customer, back.Kinds);
        Assert.Contains(PersonKind.Landowner, back.Kinds);
        Assert.Contains(PersonKind.Client, back.Kinds);
        Assert.Equal("ana", back.SearchText);
        Assert.Equal(staffId, back.AssignedStaffId);
        Assert.Equal(200, back.Limit);
    }

    [Fact]
    public async Task The_request_identity_keeps_the_agent_branch_and_admin_row_scope()
    {
        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        var tenantId = Guid.NewGuid();
        var agentId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var otherBranchId = Guid.NewGuid();

        // ---- The scoped API graph resolves one IContactService per request and the right scope.
        TenantDataScope ScopeFor(ClaimsPrincipal principal, Guid? branch)
        {
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<ApiCurrentUser>()
                .Apply(TenantRequestIdentity.FromClaims(principal, branch, readOnly: false));
            scope.ServiceProvider.GetRequiredService<TenantRequestState>().Start(ConnectionString);

            var resolved = scope.ServiceProvider.GetRequiredService<IContactService>();
            Assert.IsType<ContactService>(resolved);
            Assert.Same(resolved, scope.ServiceProvider.GetRequiredService<IContactService>());

            var scopeResult = scope.ServiceProvider.GetRequiredService<TenantAccessPolicy>()
                .GetDataReadScope("contacts");
            Assert.True(scopeResult.Ok);
            return scopeResult.Value;
        }

        var agentScope = ScopeFor(Principal(agentId, tenantId, Tier.A, Roles.Agent, "ana.a"), branchId);
        Assert.Equal(TenantDataScopeKind.Agent, agentScope.Kind);
        Assert.Equal(agentId, agentScope.StaffId);

        var adminScope = ScopeFor(Principal(adminId, tenantId, Tier.A, Roles.TenantAdmin, "admin.a"), null);
        Assert.Equal(TenantDataScopeKind.Tenant, adminScope.Kind);

        var managerScope = ScopeFor(
            Principal(managerId, tenantId, Tier.C, Roles.BranchManager, "mgr.c"), branchId);
        Assert.Equal(TenantDataScopeKind.Branch, managerScope.Kind);
        Assert.Equal(branchId, managerScope.BranchId);

        // ---- The same identities, driving ContactService over the same rows.
        var agentRows = new[]
        {
            new Contact
            {
                FullName = "Ana Cruz", AssignedStaffId = agentId, BranchId = branchId,
                Type = ContactType.Customer
            },
            new Contact
            {
                FullName = "Cara Cruz", AssignedStaffId = agentId, BranchId = branchId,
                Type = ContactType.Customer
            },
            new Contact
            {
                FullName = "Ben Cruz", AssignedStaffId = adminId, BranchId = otherBranchId,
                Type = ContactType.Customer
            }
        };

        var filter = new PeopleFilter(new HashSet<PersonKind>(), "Cruz");

        var agentStore = new FakeContacts(agentRows);
        var agentService = ServiceFor(
            Principal(agentId, tenantId, Tier.A, Roles.Agent, "ana.a"), branchId, agentStore);
        var agentResult = await agentService.ListPeopleAsync(filter);

        Assert.True(agentResult.Ok);
        Assert.NotNull(agentResult.Value);
        Assert.Equal(2, agentResult.Value!.Count);
        Assert.All(agentResult.Value, person => Assert.NotEqual("Ben Cruz", person.Name));
        Assert.Equal(TenantDataScopeKind.Agent, agentStore.LastScope!.Value.Kind);
        Assert.Equal(agentId, agentStore.LastScope.Value.StaffId);

        var adminStore = new FakeContacts(agentRows);
        var adminService = ServiceFor(
            Principal(adminId, tenantId, Tier.A, Roles.TenantAdmin, "admin.a"), null, adminStore);
        var adminResult = await adminService.ListPeopleAsync(filter);

        Assert.True(adminResult.Ok);
        Assert.NotNull(adminResult.Value);
        Assert.Equal(3, adminResult.Value!.Count);
        Assert.Equal(TenantDataScopeKind.Tenant, adminStore.LastScope!.Value.Kind);

        var managerStore = new FakeContacts(agentRows);
        var managerService = ServiceFor(
            Principal(managerId, tenantId, Tier.C, Roles.BranchManager, "mgr.c"), branchId, managerStore);
        var managerResult = await managerService.ListPeopleAsync(filter);

        Assert.True(managerResult.Ok);
        Assert.Equal(2, managerResult.Value!.Count);
        Assert.Equal(TenantDataScopeKind.Branch, managerStore.LastScope!.Value.Kind);
        Assert.Equal(branchId, managerStore.LastScope.Value.BranchId);

        // ---- A contact outside the Agent's scope is not found, with the service's own message.
        var outside = agentRows[2];
        var outsideResult = await agentService.GetAsync(outside.Id);
        Assert.False(outsideResult.Ok);
        Assert.Equal("That contact was not found or is outside your access scope.", outsideResult.Message);

        var visibleResult = await agentService.GetAsync(agentRows[0].Id);
        Assert.True(visibleResult.Ok);
        Assert.Equal("Ana Cruz", visibleResult.Value!.FullName);
    }

    [Fact]
    public async Task AFailingUpdateKeepsTheServiceMessage()
    {
        const string message = "A contact already exists.";

        var client = ClientReturning(ServiceResult<ContactListItem>.Fail(message), new CapturedRequest());

        var result = await client.UpdateAsync(new UpdateContactRequest(
            Guid.NewGuid(), "Ana Cruz", "0917 123 4567", null, false, false));

        Assert.False(result.Ok);
        Assert.Equal(message, result.Message);
        Assert.Null(result.Value);
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private static ApiContactService ClientReturning<T>(ServiceResult<T> result, CapturedRequest sent)
    {
        var json = JsonSerializer.Serialize(ServiceResultEnvelope<T>.From(result), ApiJson.Options);
        var http = new HttpClient(new StubHandler(async request =>
        {
            // The request is disposed by the client, so its parts are recorded while it is alive.
            sent.Method = request.Method;
            sent.Path = request.RequestUri?.AbsolutePath;
            sent.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }))
        {
            BaseAddress = new Uri("http://127.0.0.1:5039/")
        };
        return new ApiContactService(http, new AuthClient(new HttpClient(new StubHandler(
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))))));
    }

    private sealed class CapturedRequest
    {
        public HttpMethod? Method { get; set; }
        public string? Path { get; set; }
        public string? Body { get; set; }
    }

    private static ContactService ServiceFor(
        ClaimsPrincipal principal, Guid? branchId, FakeContacts contacts)
    {
        var user = new ApiCurrentUser();
        user.Apply(TenantRequestIdentity.FromClaims(principal, branchId, readOnly: false));
        return new ContactService(
            new FakeUnitOfWorkFactory(new FakeUnitOfWork(contacts)),
            new NullEvents(),
            user,
            new FixedClock(),
            new TenantAccessPolicy(user));
    }

    private static ClaimsPrincipal Principal(Guid userId, Guid tenantId, Tier tier, string role, string name) =>
        new(new ClaimsIdentity(
        [
            new Claim(TenantRequestIdentity.SubjectClaim, userId.ToString()),
            new Claim(TenantRequestIdentity.NameClaim, name),
            new Claim(TenantRequestIdentity.TenantIdClaim, tenantId.ToString()),
            new Claim(TenantRequestIdentity.TierClaim, tier.ToString()),
            new Claim(TenantRequestIdentity.RoleClaim, role)
        ], "Bearer"));

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request);
    }

    private sealed class NullEvents : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 8, 9, 0, 0, DateTimeKind.Utc);
    }

    /// <summary>Applies the row scope the way ContactRepository does, so the test measures the scope
    /// the service hands the repository rather than a re-implementation of the rule.</summary>
    private sealed class FakeContacts(IReadOnlyList<Contact> rows) : IContactRepository
    {
        public TenantDataScope? LastScope { get; private set; }

        public Task<Contact?> GetAsync(Guid id, TenantDataScope? scope = null)
        {
            LastScope = scope;
            return Task.FromResult(Visible(scope).FirstOrDefault(contact => contact.Id == id));
        }

        public Task<IReadOnlyList<Contact>> SearchAsync(string? text, TenantDataScope? scope = null)
        {
            LastScope = scope;
            IEnumerable<Contact> found = Visible(scope);
            var term = text?.Trim();
            if (!string.IsNullOrEmpty(term))
                found = found.Where(contact =>
                    contact.FullName.Contains(term, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult<IReadOnlyList<Contact>>(found.ToList());
        }

        public Task<IReadOnlyList<Contact>> ListReferralContactsAsync(TenantDataScope? scope = null) =>
            throw new NotSupportedException();

        public Task<Contact?> FindByPhoneOrEmailAsync(string? phoneNormalized, string? email) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Contact>> FindMatchesAsync(
            IReadOnlyCollection<string> phoneNumbers,
            IReadOnlyCollection<string> emails,
            TenantDataScope? scope = null) =>
            throw new NotSupportedException();

        public void Add(Contact contact) => throw new NotSupportedException();

        private IEnumerable<Contact> Visible(TenantDataScope? scope) => scope?.Kind switch
        {
            TenantDataScopeKind.Agent when scope.Value.StaffId is { } staffId =>
                rows.Where(contact => contact.AssignedStaffId == staffId),
            TenantDataScopeKind.Branch when scope.Value.BranchId is { } branchId =>
                rows.Where(contact => contact.BranchId == branchId),
            _ => rows
        };
    }

    private sealed class FakeUnitOfWorkFactory(ITenantUnitOfWork unitOfWork) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => unitOfWork;
    }

    /// <summary>Only Contacts is real; the People list's other reads answer empty.</summary>
    private sealed class FakeUnitOfWork(FakeContacts contacts) : ITenantUnitOfWork
    {
        private static readonly FakeLeads EmptyLeads = new();
        private static readonly FakeDeals EmptyDeals = new();
        private static readonly FakeParcels EmptyParcels = new();
        private static readonly FakeStaff EmptyStaff = new();
        private static readonly FakeOwners EmptyOwners = new();

        public IOwnerRepository Owners => EmptyOwners;
        public IParcelRepository Parcels => EmptyParcels;
        public IUtilityRepository Utilities => throw new NotSupportedException();
        public IParcelPhotoRepository ParcelPhotos => throw new NotSupportedException();
        public IDocumentRepository Documents => throw new NotSupportedException();
        public IContactRepository Contacts => contacts;
        public IExternalReferrerRepository ExternalReferrers => throw new NotSupportedException();
        public IStaffRepository Staff => EmptyStaff;
        public IBranchRepository Branches => throw new NotSupportedException();
        public ISettingRepository Settings => throw new NotSupportedException();
        public IActionDismissalRepository ActionDismissals => throw new NotSupportedException();
        public ILeadRepository Leads => EmptyLeads;
        public IInteractionRepository Interactions => throw new NotSupportedException();
        public IStageHistoryRepository StageHistories => throw new NotSupportedException();
        public IDuplicateInquiryRepository DuplicateInquiries => throw new NotSupportedException();
        public IDealRepository Deals => EmptyDeals;
        public IPaymentRepository Payments => throw new NotSupportedException();
        public ILandownerPayoutRepository LandownerPayouts => throw new NotSupportedException();
        public ICommissionRepository Commissions => throw new NotSupportedException();
        public ICommissionRuleRepository CommissionRules => throw new NotSupportedException();
        public IReferralBonusRepository ReferralBonuses => throw new NotSupportedException();
        public ICampaignRepository Campaigns => throw new NotSupportedException();
        public IMessageLogRepository MessageLogs => throw new NotSupportedException();
        public IServiceCaseRepository ServiceCases => throw new NotSupportedException();

        public Task<int> SaveAsync() => Task.FromResult(0);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeLeads : ILeadRepository
    {
        public Task<IReadOnlyList<Lead>> ListAsync(
            LeadStage? stage, string? search, Guid? assignedStaffId = null, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>([]);

        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) =>
            throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) =>
            throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) => throw new NotSupportedException();
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Lead lead) => throw new NotSupportedException();
    }

    private sealed class FakeDeals : IDealRepository
    {
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<Deal>>([]);

        public Task<Deal?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() =>
            throw new NotSupportedException();
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Deal deal) => throw new NotSupportedException();
        public void Touch(Deal deal) => throw new NotSupportedException();
    }

    private sealed class FakeParcels : IParcelRepository
    {
        public Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<Parcel?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Parcel>> ListAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelFilterOption>> ListFilterOptionsAsync() =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope) =>
            throw new NotSupportedException();
        public Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null) =>
            throw new NotSupportedException();
        public Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId) => throw new NotSupportedException();
        public void Add(Parcel parcel) => throw new NotSupportedException();
        public void Touch(Parcel parcel) => throw new NotSupportedException();
    }

    private sealed class FakeStaff : IStaffRepository
    {
        public Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds) =>
            Task.FromResult<IReadOnlyList<Staff>>([]);

        public Task<Staff?> GetAsync(Guid staffId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() => throw new NotSupportedException();
        public Task<bool> IsActiveAgentAsync(Guid staffId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) =>
            throw new NotSupportedException();
        public Task<bool> IsActiveReferralStaffAsync(Guid staffId) => throw new NotSupportedException();
        public Task<int> CountActiveTenantAdminsAsync() => throw new NotSupportedException();
    }

    private sealed class FakeOwners : IOwnerRepository
    {
        public Task<IReadOnlyList<Owner>> ListForVisibleParcelsAsync(TenantDataScope scope) =>
            Task.FromResult<IReadOnlyList<Owner>>([]);

        public Task<Owner?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Owner>> ListAsync() => throw new NotSupportedException();
        public void Add(Owner owner) => throw new NotSupportedException();
    }
}
