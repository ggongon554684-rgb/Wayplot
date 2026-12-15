using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Admin.Admin;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.Tests.MainTransaction;

public sealed class ServiceCaseTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AgentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid OtherAgentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    private static readonly Guid AdminId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    private static readonly Guid OtherAdminId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid ContactId = Guid.Parse("cccccccc-0000-0000-0000-000000000001");
    private static readonly Guid OwnerId = Guid.Parse("dddddddd-0000-0000-0000-000000000001");
    private static readonly Guid LeadId = Guid.Parse("eeeeeeee-0000-0000-0000-000000000001");
    private static readonly Guid ParcelId = Guid.Parse("ffffffff-0000-0000-0000-000000000001");

    [Theory]
    [InlineData(LeadStage.Closed)]
    [InlineData(LeadStage.Lost)]
    public async Task Agent_can_record_an_inquiry_on_a_finished_lead_without_reopening_it(LeadStage stage)
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddContact();
        harness.AddLead(stage);

        var result = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Inquiry, ContactId, leadId: LeadId));

        Assert.True(result.Ok, result.Message);
        Assert.Equal(ServiceCaseStatus.Open, result.Value!.Status);
        Assert.Equal(stage, harness.Leads.Lead!.Stage);
    }

    [Fact]
    public async Task Landowner_complaint_can_be_recorded_without_a_contact()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddOwner();

        var result = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Complaint, ownerId: OwnerId));

        Assert.True(result.Ok, result.Message);
        Assert.Equal(OwnerId, result.Value!.OwnerId);
        Assert.Null(result.Value.ContactId);
    }

    [Fact]
    public async Task Lead_and_owner_parcel_mismatches_are_refused()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddContact();
        harness.AddLead(LeadStage.Closed, contactId: OtherAgentId);

        var leadMismatch = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Inquiry, ContactId, leadId: LeadId));

        Assert.False(leadMismatch.Ok);
        Assert.Contains("does not belong", leadMismatch.Message, StringComparison.Ordinal);
        Assert.Empty(harness.ServiceCases.Cases);

        harness.AddOwner();
        harness.Parcels.Parcel = new Parcel { Id = ParcelId, OwnerId = OtherAgentId };
        var ownerMismatch = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Complaint, ownerId: OwnerId, parcelId: ParcelId));

        Assert.False(ownerMismatch.Ok);
        Assert.Contains("does not belong", ownerMismatch.Message, StringComparison.Ordinal);
        Assert.Empty(harness.ServiceCases.Cases);
    }

    [Fact]
    public async Task Deal_must_belong_to_the_selected_contact()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddContact();
        harness.AddLead(LeadStage.Closed);
        var dealId = Guid.NewGuid();
        harness.Deals.Deal = new Deal
        {
            Id = dealId,
            ContactId = OtherAgentId,
            LeadId = LeadId,
            ParcelId = ParcelId
        };

        var result = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Inquiry, ContactId, leadId: LeadId, dealId: dealId));

        Assert.False(result.Ok);
        Assert.Contains("does not belong", result.Message, StringComparison.Ordinal);
        Assert.Empty(harness.ServiceCases.Cases);
    }

    [Fact]
    public async Task Feedback_requires_a_rating_and_is_created_resolved_without_resolution_fields()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddContact();

        var missingRating = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Feedback, ContactId));
        Assert.False(missingRating.Ok);

        var saved = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Feedback, ContactId, rating: 5));

        Assert.True(saved.Ok, saved.Message);
        Assert.Equal(ServiceCaseStatus.Resolved, saved.Value!.Status);
        Assert.Null(saved.Value.ResolvedAtUtc);
        Assert.Null(saved.Value.ResolvedByStaffId);
        Assert.Null(saved.Value.ResolutionNote);
    }

    [Fact]
    public async Task Tenant_admin_archives_feedback_with_the_reason_kept_on_the_record()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Feedback, ContactId, rating: 4));
        Assert.True(created.Ok, created.Message);
        Assert.True(created.Value!.CanArchive);

        var archived = await harness.Cases.ArchiveCaseAsync(created.Value.Id, "Duplicate entry");

        Assert.True(archived.Ok, archived.Message);
        Assert.Equal("Case archived.", archived.Message);
        var stored = Assert.Single(harness.ServiceCases.Cases);
        Assert.NotNull(stored.ArchivedAtUtc);
        Assert.Equal(AdminId, stored.ArchivedByStaffId);
        Assert.Equal("Duplicate entry", stored.ArchiveReason);
    }

    [Fact]
    public async Task Archiving_needs_a_reason()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Feedback, ContactId, rating: 4));

        var archived = await harness.Cases.ArchiveCaseAsync(created.Value!.Id, "   ");

        Assert.False(archived.Ok);
        Assert.Contains("reason", archived.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(Assert.Single(harness.ServiceCases.Cases).ArchivedAtUtc);
    }

    [Fact]
    public async Task An_agent_cannot_archive_a_case()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddContact();
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Feedback, ContactId, rating: 4));

        var archived = await harness.Cases.ArchiveCaseAsync(created.Value!.Id, "Cleaning up");

        Assert.False(archived.Ok);
        Assert.Null(Assert.Single(harness.ServiceCases.Cases).ArchivedAtUtc);
    }

    [Fact]
    public async Task A_resolved_complaint_can_be_archived_and_an_open_one_cannot()
    {
        var admin = new Harness(Roles.TenantAdmin, AdminId);
        admin.AddContact();
        var created = await admin.Cases.RecordAsync(Request(ServiceCaseKind.Complaint, ContactId));
        Assert.True(created.Ok, created.Message);

        var whileOpen = await admin.Cases.ArchiveCaseAsync(created.Value!.Id, "Noise");
        Assert.False(whileOpen.Ok);
        Assert.Contains("resolved complaint", whileOpen.Message, StringComparison.Ordinal);

        var review = await admin.Cases.StartReviewAsync(created.Value.Id);
        Assert.True(review.Ok, review.Message);
        var resolved = await admin.Cases.ResolveAsync(created.Value.Id, "Handled.");
        Assert.True(resolved.Ok, resolved.Message);

        var archived = await admin.Cases.ArchiveCaseAsync(created.Value.Id, "Settled with the client.");
        Assert.True(archived.Ok, archived.Message);
    }

    [Fact]
    public async Task An_unresolved_complaint_is_archivable_once_its_deal_defaulted()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        var complaint = new ServiceCase
        {
            Id = Guid.NewGuid(),
            Kind = ServiceCaseKind.Complaint,
            Status = ServiceCaseStatus.Open,
            ContactId = ContactId,
            Summary = "Complaint on a deal",
            OccurredAtUtc = Now,
            RecordedByStaffId = AgentId,
            Deal = new Deal { Id = Guid.NewGuid(), Status = DealStatus.Current }
        };
        harness.ServiceCases.Cases.Add(complaint);

        var refused = await harness.Cases.ArchiveCaseAsync(complaint.Id, "Nothing to settle");
        Assert.False(refused.Ok);
        Assert.Null(complaint.ArchivedAtUtc);

        complaint.Deal!.Status = DealStatus.Defaulted;
        var archived = await harness.Cases.ArchiveCaseAsync(complaint.Id, "The deal defaulted; there is no outcome to settle.");

        Assert.True(archived.Ok, archived.Message);
        Assert.NotNull(complaint.ArchivedAtUtc);
    }

    [Fact]
    public async Task A_tenant_admin_reads_archived_cases_with_their_reason()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        harness.AddStaff(new Staff { Id = AdminId, FullName = "Admin B", Role = Roles.TenantAdmin });
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Feedback, ContactId, rating: 4));
        Assert.True((await harness.Cases.ArchiveCaseAsync(created.Value!.Id, "Duplicate entry")).Ok);

        var archived = await harness.Cases.ListArchivedCasesAsync();

        Assert.True(archived.Ok, archived.Message);
        var item = Assert.Single(archived.Value!);
        Assert.Equal("Duplicate entry", item.ArchiveReason);
        Assert.NotNull(item.ArchivedAtUtc);
        Assert.Equal("Admin B", item.ArchivedByStaffName);
    }

    [Fact]
    public async Task An_agent_cannot_read_archived_cases()
    {
        var harness = new Harness(Roles.Agent, AgentId);

        var archived = await harness.Cases.ListArchivedCasesAsync();

        Assert.False(archived.Ok);
    }

    [Fact]
    public async Task An_inquiry_can_never_be_archived()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        var created = await harness.Cases.RecordAsync(Request(ServiceCaseKind.Inquiry, ContactId));

        var archived = await harness.Cases.ArchiveCaseAsync(created.Value!.Id, "Cleanup");

        Assert.False(archived.Ok);
        Assert.Contains("inquiry", archived.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Inquiry_resolution_and_reopen_follow_the_allowed_transitions()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddContact();
        var created = await harness.Cases.RecordAsync(Request(ServiceCaseKind.Inquiry, ContactId));
        Assert.True(created.Ok, created.Message);

        var resolved = await harness.Cases.ResolveAsync(created.Value!.Id, "Customer contacted.");
        Assert.True(resolved.Ok, resolved.Message);
        var invalidResolve = await harness.Cases.ResolveAsync(created.Value.Id, "Again.");
        Assert.False(invalidResolve.Ok);

        var admin = harness.ForUser(Roles.TenantAdmin, AdminId);
        var reopened = await admin.Cases.ReopenAsync(created.Value.Id);
        Assert.True(reopened.Ok, reopened.Message);
        Assert.Equal(ServiceCaseStatus.Open, harness.ServiceCases.Cases.Single().Status);
        Assert.Null(harness.ServiceCases.Cases.Single().ResolvedAtUtc);
        Assert.Null(harness.ServiceCases.Cases.Single().ResolvedByStaffId);
    }

    [Fact]
    public async Task Complaint_must_start_review_before_admin_can_resolve_it()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Complaint, ContactId));
        Assert.True(created.Ok, created.Message);

        var invalid = await harness.Cases.ResolveAsync(created.Value!.Id, "Resolved.");
        Assert.False(invalid.Ok);
        Assert.Contains("Start review", invalid.Message, StringComparison.Ordinal);

        var review = await harness.Cases.StartReviewAsync(created.Value.Id);
        Assert.True(review.Ok, review.Message);
        var resolved = await harness.Cases.ResolveAsync(created.Value.Id, "Reviewed and addressed.");
        Assert.True(resolved.Ok, resolved.Message);
        Assert.Equal(ServiceCaseStatus.Resolved, harness.ServiceCases.Cases.Single().Status);
    }

    [Fact]
    public async Task Agent_cannot_see_a_complaint_about_themselves_but_admin_can()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        harness.AddStaff(new Staff { Id = AgentId, Role = Roles.Agent, IsActive = true });
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Complaint, ContactId, subjectStaffId: AgentId));
        Assert.True(created.Ok, created.Message);

        var agent = harness.ForUser(Roles.Agent, AgentId);
        var hiddenFromDetail = await agent.Cases.ListForPartyAsync(ContactId, null);
        var hiddenFromCount = await agent.Cases.ListOpenComplaintsAsync();
        Assert.Empty(hiddenFromDetail.Value!);
        Assert.Empty(hiddenFromCount.Value!);
        Assert.Equal(AgentId, agent.ServiceCases.LastExcludedSubjectStaffId);

        var visibleToAdmin = await harness.Cases.ListForPartyAsync(ContactId, null);
        Assert.Single(visibleToAdmin.Value!);
    }

    [Fact]
    public async Task Branch_manager_receives_complaint_summary_without_details_or_resolution_note()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Complaint, ContactId));
        Assert.True(created.Ok, created.Message);
        var serviceCase = harness.ServiceCases.Cases.Single();
        serviceCase.Status = ServiceCaseStatus.Resolved;
        serviceCase.Details = "Private details";
        serviceCase.ResolutionNote = "Private resolution";

        var branchManager = harness.ForUser(Roles.BranchManager, OtherAgentId, Guid.NewGuid());
        var listed = await branchManager.Cases.ListForPartyAsync(ContactId, null);

        Assert.True(listed.Ok, listed.Message);
        var item = Assert.Single(listed.Value!);
        Assert.Equal(serviceCase.Summary, item.Summary);
        Assert.Null(item.Details);
        Assert.Null(item.ResolutionNote);
    }

    [Fact]
    public async Task Super_admin_is_refused_service_case_reads_and_mutations()
    {
        var harness = new Harness(Roles.SuperAdmin, Guid.NewGuid());

        var read = await harness.Cases.ListForPartyAsync(ContactId, null);
        var write = await harness.Cases.RecordAsync(Request(ServiceCaseKind.Inquiry, ContactId));

        Assert.False(read.Ok);
        Assert.Contains("Super Admin", read.Message, StringComparison.Ordinal);
        Assert.False(write.Ok);
        Assert.Contains("Super Admin", write.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Complaint_about_admin_requires_a_different_active_admin()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        harness.AddContact();
        harness.AddStaff(new Staff { Id = AdminId, Role = Roles.TenantAdmin, IsActive = true });
        var created = await harness.Cases.RecordAsync(Request(
            ServiceCaseKind.Complaint, ContactId, subjectStaffId: AdminId));
        Assert.True(created.Ok, created.Message);
        Assert.True((await harness.Cases.StartReviewAsync(created.Value!.Id)).Ok);

        var resolve = await harness.Cases.ResolveAsync(created.Value.Id, "Resolved.");

        Assert.False(resolve.Ok);
        Assert.Equal("Needs another Tenant Admin to resolve this complaint.", resolve.Message);
        Assert.Equal(ServiceCaseStatus.InReview, harness.ServiceCases.Cases.Single().Status);

        harness.AddStaff(new Staff { Id = OtherAdminId, Role = Roles.TenantAdmin, IsActive = true });
        var otherAdmin = harness.ForUser(Roles.TenantAdmin, OtherAdminId);
        var resolvedByOtherAdmin = await otherAdmin.Cases.ResolveAsync(created.Value.Id, "Resolved by another admin.");
        Assert.True(resolvedByOtherAdmin.Ok, resolvedByOtherAdmin.Message);
        Assert.Equal(OtherAdminId, harness.ServiceCases.Cases.Single().ResolvedByStaffId);
    }

    [Fact]
    public async Task Converting_an_inquiry_to_a_lead_saves_lead_and_case_in_one_unit_of_work()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddContact();
        harness.Parcels.Parcel = new Parcel
        {
            Id = ParcelId,
            OwnerId = OwnerId,
            Label = "Available lot",
            Status = ParcelStatus.Available
        };
        harness.AddStaff(new Staff { Id = AgentId, Role = Roles.Agent, IsActive = true });
        var created = await harness.Cases.RecordAsync(Request(ServiceCaseKind.Inquiry, ContactId));
        Assert.True(created.Ok, created.Message);
        harness.UnitOfWork.SaveCount = 0;
        harness.UnitOfWork.SaveObserver = () =>
        {
            Assert.Equal(ServiceCaseStatus.Resolved, harness.ServiceCases.Cases.Single().Status);
            Assert.NotNull(harness.ServiceCases.Cases.Single().LeadId);
            Assert.Single(harness.Leads.Leads);
        };

        var converted = await harness.Cases.ConvertInquiryToLeadAsync(
            created.Value!.Id, ParcelId, "Requested a viewing.");

        Assert.True(converted.Ok, converted.Message);
        Assert.Equal(1, harness.UnitOfWork.SaveCount);
        Assert.Equal(converted.Value, harness.ServiceCases.Cases.Single().LeadId);
        Assert.Single(harness.Histories.Histories);
        Assert.Contains(harness.Events.Dispatched, item => item is LeadCaptured);
        Assert.Contains(harness.Events.Dispatched, item => item is ServiceCaseChanged);
    }

    [Theory]
    [InlineData(InteractionLogKinds.Complaint)]
    [InlineData(InteractionLogKinds.Feedback)]
    public async Task Legacy_interaction_logging_refuses_new_complaints_and_feedback(string kind)
    {
        var harness = new Harness(Roles.Agent, AgentId);
        var service = new InteractionService(
            new ThrowingUnitOfWorkFactory(), harness.Events, harness.User, new TestClock(),
            new TenantAccessPolicy(harness.User));

        var result = await service.LogAsync(new LogInteractionRequest(
            LeadId, kind, InteractionChannel.Call, Now, "Legacy", kind == InteractionLogKinds.Feedback ? 5 : null));

        Assert.False(result.Ok);
        Assert.Equal("Use Record case.", result.Message);
    }

    private static RecordServiceCaseRequest Request(
        ServiceCaseKind kind,
        Guid? contactId = null,
        Guid? ownerId = null,
        Guid? leadId = null,
        Guid? parcelId = null,
        Guid? dealId = null,
        int? rating = null,
        Guid? subjectStaffId = null) =>
        new(kind, contactId, ownerId, leadId, parcelId, dealId,
            InteractionChannel.Call, Now, "Case summary", "Case details", rating, subjectStaffId);

    private sealed class Harness
    {
        public Harness(string role, Guid userId, Guid? branchId = null)
        {
            User = new TestUser(role, userId, branchId);
            UnitOfWork = new FakeUnitOfWork();
            Events = new EventCollector();
            Leads = new FakeLeadRepository();
            Contacts = new FakeContactRepository();
            Owners = new FakeOwnerRepository();
            Parcels = new FakeParcelRepository();
            Deals = new FakeDealRepository();
            Staff = new FakeStaffRepository();
            ServiceCases = new FakeServiceCaseRepository();
            Histories = new FakeStageHistoryRepository();
            UnitOfWork.SetRepositories(Owners, Parcels, Contacts, Staff, Leads, Deals, ServiceCases, Histories);
            Factory = new FakeUnitOfWorkFactory(UnitOfWork);
            var access = new TenantAccessPolicy(User);
            LeadService = new LeadService(
                Factory, Events, User, new TestClock(), access,
                new DefaultPipelineStageProvider(), TimeProvider.System, new TenantFeatures(User));
            Cases = new ServiceCaseService(
                Factory, Events, User, new TestClock(), access, LeadService);
        }

        public TestUser User { get; }
        public FakeUnitOfWork UnitOfWork { get; }
        public FakeUnitOfWorkFactory Factory { get; }
        public EventCollector Events { get; }
        public FakeLeadRepository Leads { get; }
        public FakeContactRepository Contacts { get; }
        public FakeOwnerRepository Owners { get; }
        public FakeParcelRepository Parcels { get; }
        public FakeDealRepository Deals { get; }
        public FakeStaffRepository Staff { get; }
        public FakeServiceCaseRepository ServiceCases { get; }
        public FakeStageHistoryRepository Histories { get; }
        public LeadService LeadService { get; }
        public ServiceCaseService Cases { get; }

        public void AddContact() => Contacts.Contact = new Contact
        {
            Id = ContactId,
            FullName = "Customer",
            AssignedStaffId = AgentId
        };

        public void AddOwner()
        {
            Owners.Owner = new Owner { Id = OwnerId, Name = "Landowner" };
            Owners.VisibleOwners = [Owners.Owner];
        }

        public void AddLead(LeadStage stage, Guid? contactId = null)
        {
            AddContact();
            Leads.Lead = new Lead
            {
                Id = LeadId,
                ContactId = contactId ?? ContactId,
                ParcelId = ParcelId,
                Stage = stage,
                AssignedStaffId = AgentId,
                LastActivityAtUtc = Now,
                Contact = Contacts.Contact!,
                Parcel = new Parcel { Id = ParcelId, Label = "Lot 1" }
            };
        }

        public void AddStaff(Staff staff) => Staff.StaffMembers[staff.Id] = staff;

        public Harness ForUser(string role, Guid userId, Guid? branchId = null)
        {
            var next = new Harness(role, userId, branchId);
            next.ServiceCases.Cases.AddRange(ServiceCases.Cases);
            next.Contacts.Contact = Contacts.Contact;
            next.Owners.Owner = Owners.Owner;
            next.Owners.VisibleOwners = Owners.VisibleOwners;
            next.Parcels.Parcel = Parcels.Parcel;
            next.Leads.Lead = Leads.Lead;
            foreach (var staff in Staff.StaffMembers.Values)
                next.AddStaff(staff);
            return next;
        }
    }

    private sealed class FakeUnitOfWorkFactory(FakeUnitOfWork unitOfWork) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => unitOfWork;
    }

    private sealed class FakeUnitOfWork : ITenantUnitOfWork
    {
        public int SaveCount { get; set; }
        public Action? SaveObserver { get; set; }
        public IOwnerRepository Owners { get; private set; } = null!;
        public IParcelRepository Parcels { get; private set; } = null!;
        public IUtilityRepository Utilities => null!;
        public IContactRepository Contacts { get; private set; } = null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IStaffRepository Staff { get; private set; } = null!;
        public IBranchRepository Branches => null!;
        public ILeadRepository Leads { get; private set; } = null!;
        public IDealRepository Deals { get; private set; } = null!;
        public IServiceCaseRepository ServiceCases { get; private set; } = null!;
        public IStageHistoryRepository StageHistories { get; private set; } = null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public ISettingRepository Settings => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public IInteractionRepository Interactions => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IPaymentRepository Payments => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;
        public ICommissionRepository Commissions => null!;
        public ICommissionRuleRepository CommissionRules => null!;
        public IReferralBonusRepository ReferralBonuses => null!;
        public ICampaignRepository Campaigns => null!;
        public IMessageLogRepository MessageLogs => null!;

        public void SetRepositories(
            IOwnerRepository owners,
            IParcelRepository parcels,
            IContactRepository contacts,
            IStaffRepository staff,
            ILeadRepository leads,
            IDealRepository deals,
            IServiceCaseRepository serviceCases,
            IStageHistoryRepository histories)
        {
            Owners = owners;
            Parcels = parcels;
            Contacts = contacts;
            Staff = staff;
            Leads = leads;
            Deals = deals;
            ServiceCases = serviceCases;
            StageHistories = histories;
        }

        public Task<int> SaveAsync()
        {
            SaveCount++;
            SaveObserver?.Invoke();
            return Task.FromResult(1);
        }

        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeContactRepository : IContactRepository
    {
        public Contact? Contact { get; set; }
        public Task<Contact?> GetAsync(Guid id, TenantDataScope? scope = null) =>
            Task.FromResult(Contact?.Id == id ? Contact : null);
        public Task<IReadOnlyList<Contact>> ListReferralContactsAsync(TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<Contact?> FindByPhoneOrEmailAsync(string? phoneNormalized, string? email) => throw new NotSupportedException();
        public Task<IReadOnlyList<Contact>> FindMatchesAsync(IReadOnlyCollection<string> phoneNumbers, IReadOnlyCollection<string> emails, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Contact>> SearchAsync(string? text, TenantDataScope? scope = null) => throw new NotSupportedException();
        public void Add(Contact contact) => throw new NotSupportedException();
    }

    private sealed class FakeOwnerRepository : IOwnerRepository
    {
        public Owner? Owner { get; set; }
        public IReadOnlyList<Owner> VisibleOwners { get; set; } = [];
        public Task<Owner?> GetAsync(Guid id) => Task.FromResult(Owner?.Id == id ? Owner : null);
        public Task<IReadOnlyList<Owner>> ListAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Owner>> ListForVisibleParcelsAsync(TenantDataScope scope) =>
            Task.FromResult(VisibleOwners);
        public void Add(Owner owner) => throw new NotSupportedException();
    }

    private sealed class FakeParcelRepository : IParcelRepository
    {
        public Parcel? Parcel { get; set; }
        public Task<Parcel?> GetAsync(Guid id) => Task.FromResult(Parcel?.Id == id ? Parcel : null);
        public Task<IReadOnlyList<Parcel>> ListAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelFilterOption>> ListFilterOptionsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null) => throw new NotSupportedException();
        public Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId) => throw new NotSupportedException();
        public void Add(Parcel parcel) => throw new NotSupportedException();
        public void Touch(Parcel parcel) => throw new NotSupportedException();
    }

    private sealed class FakeLeadRepository : ILeadRepository
    {
        public Lead? Lead { get; set; }
        public List<Lead> Leads { get; } = [];
        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) =>
            Task.FromResult(Lead?.Id == id ? Lead : Leads.FirstOrDefault(item => item.Id == id));
        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListAsync(LeadStage? stage, string? search, Guid? assignedStaffId = null, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) => Task.FromResult(false);
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) => Task.FromResult(false);
        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>(Leads.Where(item => item.ContactId == contactId).ToArray());
        public void Add(Lead lead) => Leads.Add(lead);
    }

    private sealed class FakeDealRepository : IDealRepository
    {
        public Deal? Deal { get; set; }
        public Task<Deal?> GetAsync(Guid id) => Task.FromResult(Deal?.Id == id ? Deal : null);
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() => throw new NotSupportedException();
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) => throw new NotSupportedException();
        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public void Add(Deal deal) => throw new NotSupportedException();
        public void Touch(Deal deal) => throw new NotSupportedException();
    }

    private sealed class FakeStaffRepository : IStaffRepository
    {
        public Dictionary<Guid, Staff> StaffMembers { get; } = [];
        public Task<Staff?> GetAsync(Guid staffId) => Task.FromResult(StaffMembers.GetValueOrDefault(staffId));
        public Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Staff>>(StaffMembers.Values.ToArray());
        public Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() => throw new NotSupportedException();
        public Task<bool> IsActiveAgentAsync(Guid staffId) =>
            Task.FromResult(StaffMembers.TryGetValue(staffId, out var staff) && staff.IsActive && staff.Role == Roles.Agent);
        public Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds) =>
            Task.FromResult<IReadOnlyList<Staff>>(
                StaffMembers.Values.Where(staff => staffIds.Contains(staff.Id)).ToArray());
        public Task<bool> IsActiveReferralStaffAsync(Guid staffId) => throw new NotSupportedException();
        public Task<int> CountActiveTenantAdminsAsync() =>
            Task.FromResult(StaffMembers.Values.Count(staff => staff.IsActive && staff.Role == Roles.TenantAdmin));
    }

    private sealed class FakeServiceCaseRepository : IServiceCaseRepository
    {
        public List<ServiceCase> Cases { get; } = [];
        public Guid? LastExcludedSubjectStaffId { get; private set; }

        public Task<ServiceCase?> GetAsync(Guid id, TenantDataScope scope, Guid? excludedSubjectStaffId = null)
        {
            LastExcludedSubjectStaffId = excludedSubjectStaffId;
            var item = Cases.FirstOrDefault(serviceCase => serviceCase.Id == id
                && (excludedSubjectStaffId is null || serviceCase.SubjectStaffId != excludedSubjectStaffId));
            return Task.FromResult(item);
        }

        public Task<IReadOnlyList<ServiceCase>> ListByContactAsync(
            Guid contactId, TenantDataScope scope, Guid? excludedSubjectStaffId = null)
        {
            LastExcludedSubjectStaffId = excludedSubjectStaffId;
            return Task.FromResult<IReadOnlyList<ServiceCase>>(Cases.Where(serviceCase =>
                serviceCase.ContactId == contactId
                && (excludedSubjectStaffId is null || serviceCase.SubjectStaffId != excludedSubjectStaffId)).ToArray());
        }

        public Task<IReadOnlyList<ServiceCase>> ListByOwnerAsync(
            Guid ownerId, TenantDataScope scope, Guid? excludedSubjectStaffId = null)
        {
            LastExcludedSubjectStaffId = excludedSubjectStaffId;
            return Task.FromResult<IReadOnlyList<ServiceCase>>(Cases.Where(serviceCase =>
                serviceCase.OwnerId == ownerId
                && (excludedSubjectStaffId is null || serviceCase.SubjectStaffId != excludedSubjectStaffId)).ToArray());
        }

        public Task<IReadOnlyList<ServiceCase>> ListArchivedAsync(
            TenantDataScope scope, Guid? excludedSubjectStaffId = null) =>
            Task.FromResult<IReadOnlyList<ServiceCase>>(Cases
                .Where(serviceCase => serviceCase.ArchivedAtUtc is not null)
                .OrderByDescending(serviceCase => serviceCase.ArchivedAtUtc)
                .ToArray());

        public Task<IReadOnlyList<ServiceCase>> ListOpenComplaintsAsync(
            TenantDataScope scope, Guid? excludedSubjectStaffId = null)
        {
            LastExcludedSubjectStaffId = excludedSubjectStaffId;
            return Task.FromResult<IReadOnlyList<ServiceCase>>(Cases.Where(serviceCase =>
                serviceCase.Kind == ServiceCaseKind.Complaint
                && serviceCase.Status != ServiceCaseStatus.Resolved
                && (excludedSubjectStaffId is null || serviceCase.SubjectStaffId != excludedSubjectStaffId)).ToArray());
        }

        public void Add(ServiceCase serviceCase) => Cases.Add(serviceCase);
    }

    private sealed class FakeStageHistoryRepository : IStageHistoryRepository
    {
        public List<StageHistory> Histories { get; } = [];
        public Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<StageHistory>>(Histories);
        public void Add(StageHistory history) => Histories.Add(history);
    }

    private sealed class TestUser(string role, Guid? userId, Guid? branchId = null) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string UserName => "tester";
        public Guid? TenantId => Guid.NewGuid();
        public Guid? BranchId => branchId;
        public string Role => role;
        public Tier? Tier => WayPlot.domain.Common.Tier.A;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow => Now;
        public DateTime ToLocal(DateTime utc) => utc;
    }

    private sealed class EventCollector : IDomainEventDispatcher
    {
        public List<IDomainEvent> Dispatched { get; } = [];
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            Dispatched.Add(domainEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingUnitOfWorkFactory : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => throw new Xunit.Sdk.XunitException("The refused request must not open a unit of work.");
    }
}
