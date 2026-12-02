using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Campaigns;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Services.Intelligence;
using Xunit;

namespace WayPlot.Tests;

/// <summary>
/// Promo campaigns: consent at every step, the approval flow, the export file, the send log, and the
/// promise that a message never counts as customer activity.
/// </summary>
public sealed class CampaignTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AdminId = Guid.Parse("bbbbbbbb-0000-0000-0000-0000000000a1");
    private static readonly Guid AgentId = Guid.Parse("bbbbbbbb-0000-0000-0000-0000000000a2");
    private static readonly Guid OtherAgentId = Guid.Parse("bbbbbbbb-0000-0000-0000-0000000000a3");
    private static readonly Guid ParcelId = Guid.Parse("bbbbbbbb-0000-0000-0000-0000000000b1");

    // ---- audience ------------------------------------------------------------------------------

    [Fact]
    public async Task The_audience_count_excludes_people_without_consent_without_naming_them()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        harness.AddLead("Jose Cruz", consentSms: false);

        var preview = await harness.Service.PreviewAudienceAsync(Draft());

        Assert.True(preview.Ok, preview.Message);
        Assert.Equal(1, preview.Value!.Eligible);
        Assert.Equal(1, preview.Value.RemovedForNoConsent);
        // The preview has counts only: there is no name or address anywhere in it.
        Assert.DoesNotContain("Maria", preview.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Jose", preview.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_email_campaign_counts_only_email_consent()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true, consentEmail: false);

        var preview = await harness.Service.PreviewAudienceAsync(
            Draft() with { Channel = CampaignChannel.Email });

        Assert.Equal(0, preview.Value!.Eligible);
        Assert.Equal(1, preview.Value.RemovedForNoConsent);
    }

    [Fact]
    public async Task Contacts_who_are_not_customers_are_never_in_the_audience()
    {
        var harness = new Harness();
        harness.AddLead("Land Owner", consentSms: true, type: ContactType.Landowner);

        var preview = await harness.Service.PreviewAudienceAsync(Draft());

        Assert.Equal(0, preview.Value!.Eligible);
        Assert.Equal(0, preview.Value.Matched);
    }

    [Fact]
    public async Task Temperature_and_source_filters_narrow_the_audience()
    {
        var harness = new Harness();
        harness.AddLead("Hot One", consentSms: true, activity: Now.AddHours(-1));
        harness.AddLead("Cold One", consentSms: true, activity: Now.AddDays(-60));

        var preview = await harness.Service.PreviewAudienceAsync(
            Draft() with { Filter = new CampaignAudienceFilter([LeadTemperature.Hot]) });

        Assert.Equal(0, preview.Value!.Eligible);
        Assert.Equal(0, preview.Value.Matched);
    }

    // ---- submit and approval ---------------------------------------------------------------------

    [Fact]
    public async Task Submitting_an_empty_audience_is_refused()
    {
        var harness = new Harness();
        var campaign = await harness.DraftCampaignAsync();

        var submitted = await harness.Service.SubmitAsync(campaign.Id, campaign.Version);

        Assert.False(submitted.Ok);
        Assert.Contains("empty", submitted.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Submitting_counts_the_recipients_and_waits_for_approval()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.DraftCampaignAsync();

        var submitted = await harness.Service.SubmitAsync(campaign.Id, campaign.Version);

        Assert.True(submitted.Ok, submitted.Message);
        var saved = harness.Campaigns.Rows.Single();
        Assert.Equal(CampaignStatus.PendingApproval, saved.Status);
        Assert.Equal(1, saved.RecipientCount);
    }

    [Fact]
    public async Task Submitting_an_offer_whose_last_day_passed_is_refused()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.DraftCampaignAsync(validTo: Now.AddHours(-2));

        var submitted = await harness.Service.SubmitAsync(campaign.Id, campaign.Version);

        Assert.False(submitted.Ok);
        Assert.Contains("passed", submitted.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Only_a_tenant_admin_can_approve_and_a_rejection_needs_a_note()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.DraftCampaignAsync();
        await harness.Service.SubmitAsync(campaign.Id, campaign.Version);
        var pending = harness.Campaigns.Rows.Single();

        var byAgent = await harness.Service.ApproveAsync(campaign.Id, pending.Version);
        Assert.False(byAgent.Ok);
        Assert.Contains("Tenant Admin", byAgent.Message, StringComparison.Ordinal);

        harness.UseAdmin();
        var noNote = await harness.Service.RejectAsync(campaign.Id, pending.Version, "  ");
        Assert.False(noNote.Ok);
        Assert.Contains("note", noNote.Message, StringComparison.OrdinalIgnoreCase);

        var rejected = await harness.Service.RejectAsync(campaign.Id, pending.Version, "Too broad");
        Assert.True(rejected.Ok, rejected.Message);
        Assert.Equal(CampaignStatus.Draft, harness.Campaigns.Rows.Single().Status);
        Assert.Equal("Too broad", harness.Campaigns.Rows.Single().ReviewNote);
    }

    [Fact]
    public async Task Approving_then_editing_returns_the_campaign_to_draft()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.DraftCampaignAsync();
        await harness.Service.SubmitAsync(campaign.Id, campaign.Version);
        await harness.UseAdminApproveAsync(campaign.Id);

        var approved = harness.Campaigns.Rows.Single();
        Assert.Equal(CampaignStatus.Approved, approved.Status);

        var edited = await harness.Service.SaveDraftAsync(Draft(approved.Id, approved.Version) with
        {
            Body = "Changed after approval"
        });

        Assert.True(edited.Ok, edited.Message);
        Assert.Equal(CampaignStatus.Draft, harness.Campaigns.Rows.Single().Status);
    }

    // ---- export ----------------------------------------------------------------------------------

    [Fact]
    public async Task Only_an_approved_campaign_can_be_exported()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.DraftCampaignAsync();

        var exported = await harness.Service.ExportAsync(campaign.Id);

        Assert.False(exported.Ok);
        Assert.Contains("approved", exported.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task An_expired_campaign_refuses_export_and_turns_expired()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.DraftCampaignAsync(validTo: Now.AddDays(3));
        await harness.Service.SubmitAsync(campaign.Id, campaign.Version);
        await harness.UseAdminApproveAsync(campaign.Id);
        harness.Clock.UtcNow = Now.AddDays(10);

        var exported = await harness.Service.ExportAsync(campaign.Id);

        Assert.False(exported.Ok);
        Assert.Contains("expired", exported.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(CampaignStatus.Expired, harness.Campaigns.Rows.Single().Status);
    }

    [Fact]
    public async Task Export_writes_one_row_per_consenting_recipient_and_never_duplicates()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true, phone: "09171110001");
        harness.AddLead("Jose Cruz", consentSms: false, phone: "09171110002");
        var campaign = await harness.ApprovedCampaignAsync();

        var first = await harness.Service.ExportAsync(campaign.Id);
        var second = await harness.Service.ExportAsync(campaign.Id);

        Assert.True(first.Ok, first.Message);
        Assert.Single(first.Value!.Recipients);
        Assert.Equal(1, first.Value.Added);
        Assert.True(second.Ok, second.Message);
        Assert.Equal(0, second.Value!.Added);
        Assert.Single(harness.Logs.Rows);
        Assert.Equal(MessageLogStatus.Exported, harness.Logs.Rows.Single().Status);
        Assert.Equal("09171110001", harness.Logs.Rows.Single().Address);
    }

    [Fact]
    public async Task Marking_sent_skips_a_recipient_who_withdrew_consent_after_the_export()
    {
        var harness = new Harness();
        var maria = harness.AddLead("Maria Reyes", consentSms: true, phone: "09171110001");
        harness.AddLead("Jose Cruz", consentSms: true, phone: "09171110002");
        var campaign = await harness.ApprovedCampaignAsync();
        await harness.Service.ExportAsync(campaign.Id);

        maria.ConsentSms = false;
        var sent = await harness.Service.MarkSentAsync(campaign.Id, harness.Campaigns.Rows.Single().Version);

        Assert.True(sent.Ok, sent.Message);
        var skipped = harness.Logs.Rows.Single(row => row.ContactId == maria.Id);
        Assert.Equal(MessageLogStatus.Skipped, skipped.Status);
        Assert.Equal("consent withdrawn", skipped.Reason);
        Assert.Equal(MessageLogStatus.Sent,
            harness.Logs.Rows.Single(row => row.ContactId != maria.Id).Status);
        Assert.Equal(CampaignStatus.Sent, harness.Campaigns.Rows.Single().Status);
    }

    [Fact]
    public async Task Marking_sent_requires_an_export_first()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.ApprovedCampaignAsync();

        var sent = await harness.Service.MarkSentAsync(campaign.Id, harness.Campaigns.Rows.Single().Version);

        Assert.False(sent.Ok);
        Assert.Contains("Export", sent.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_promo_never_touches_the_lead_or_its_activity_date()
    {
        var harness = new Harness();
        var contact = harness.AddLead("Maria Reyes", consentSms: true, phone: "09171110001");
        var campaign = await harness.ApprovedCampaignAsync();
        await harness.Service.ExportAsync(campaign.Id);
        await harness.Service.MarkSentAsync(campaign.Id, harness.Campaigns.Rows.Single().Version);

        Assert.Empty(harness.Interactions.Rows);
        Assert.Equal(Now, harness.Leads.Rows.Single().LastActivityAtUtc);
        Assert.Equal(ContactType.Customer, contact.Type);
    }

    // ---- safety and scope -------------------------------------------------------------------------

    [Fact]
    public void The_export_file_holds_a_name_and_an_address_and_no_formula_runs()
    {
        var csv = CampaignCsv.Build(
        [
            new CampaignRecipient(Guid.NewGuid(), "Maria Reyes", "09171110001"),
            new CampaignRecipient(Guid.NewGuid(), "=HYPERLINK(\"http://evil\")", "+6312345")
        ]);

        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("Name,Address", lines[0]);
        Assert.Equal("Maria Reyes,09171110001", lines[1]);
        Assert.Contains("'=HYPERLINK", lines[2], StringComparison.Ordinal);
        Assert.Contains("'+6312345", lines[2], StringComparison.Ordinal);
        Assert.DoesNotContain("Hot", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("Parcel", csv, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_agent_cannot_see_or_use_another_agents_campaign_or_audience()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        harness.AddLead("Maria Reyes", consentSms: true);
        var mine = await harness.DraftCampaignAsync();
        var theirs = harness.AddCampaign(OtherAgentId, CampaignStatus.Draft);

        var list = await harness.Service.LoadAsync();
        var loadTheirs = await harness.Service.GetAsync(theirs.Id);
        var exportTheirs = await harness.Service.ExportAsync(theirs.Id);
        var preview = await harness.Service.PreviewAudienceAsync(Draft());

        Assert.Single(list.Value!);
        Assert.Equal(mine.Id, list.Value![0].Id);
        Assert.False(loadTheirs.Ok);
        Assert.False(exportTheirs.Ok);
        Assert.True(preview.Ok);
        Assert.Equal(1, preview.Value!.Eligible);
    }

    [Fact]
    public async Task A_branch_manager_reads_but_cannot_write()
    {
        var harness = new Harness(Roles.BranchManager, null);
        harness.AddLead("Maria Reyes", consentSms: true);
        harness.AddCampaign(AgentId, CampaignStatus.Draft);

        var list = await harness.Service.LoadAsync();
        var saved = await harness.Service.SaveDraftAsync(Draft());
        var preview = await harness.Service.PreviewAudienceAsync(Draft());

        Assert.True(list.Ok, list.Message);
        Assert.False(saved.Ok);
        Assert.False(preview.Ok);
        Assert.False(harness.Service.CanWrite);
    }

    [Fact]
    public async Task A_super_admin_is_refused_every_tenant_call()
    {
        var harness = new Harness("SuperAdmin", null);

        var list = await harness.Service.LoadAsync();
        var saved = await harness.Service.SaveDraftAsync(Draft());

        Assert.False(list.Ok);
        Assert.False(saved.Ok);
    }

    [Fact]
    public async Task Only_creator_agent_or_admin_can_archive_sent_or_cancelled_campaigns()
    {
        var agent = new Harness(Roles.Agent, AgentId);
        var mine = agent.AddCampaign(AgentId, CampaignStatus.Sent);
        var theirs = agent.AddCampaign(OtherAgentId, CampaignStatus.Cancelled);
        var active = agent.AddCampaign(AgentId, CampaignStatus.Draft);

        var otherArchive = await agent.Service.ArchiveAsync(theirs.Id, theirs.Version);
        var activeArchive = await agent.Service.ArchiveAsync(active.Id, active.Version);
        var staleVersion = await agent.Service.ArchiveAsync(mine.Id, mine.Version + 1);
        var archive = await agent.Service.ArchiveAsync(mine.Id, mine.Version);

        Assert.False(otherArchive.Ok);
        Assert.False(activeArchive.Ok);
        Assert.Contains("sent or cancelled", activeArchive.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(staleVersion.Ok);
        Assert.Contains("changed", staleVersion.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(archive.Ok, archive.Message);
        Assert.True(mine.IsDeleted);

        var activeRows = await agent.Service.LoadAsync();
        var archivedRows = await agent.Service.LoadAsync(archivedOnly: true);
        Assert.Contains(activeRows.Value!, row => row.Id == active.Id);
        Assert.DoesNotContain(activeRows.Value!, row => row.Id == mine.Id);
        var archivedItem = Assert.Single(archivedRows.Value!);
        Assert.Equal(mine.Id, archivedItem.Id);
        Assert.True(archivedItem.IsArchived);
        Assert.False(archivedItem.CanArchive);
        Assert.Equal("Archived", archivedItem.StatusText);

        var detail = await agent.Service.GetAsync(mine.Id);
        Assert.True(detail.Ok, detail.Message);
        Assert.True(detail.Value!.IsArchived);
    }

    [Fact]
    public async Task Tenant_admin_can_archive_a_cancelled_campaign_but_branch_manager_cannot()
    {
        var admin = new Harness();
        var campaign = admin.AddCampaign(AgentId, CampaignStatus.Cancelled);
        var archived = await admin.Service.ArchiveAsync(campaign.Id, campaign.Version);
        Assert.True(archived.Ok, archived.Message);

        var branchManager = new Harness(Roles.BranchManager, null);
        var branchCampaign = branchManager.AddCampaign(AgentId, CampaignStatus.Sent);
        var refused = await branchManager.Service.ArchiveAsync(
            branchCampaign.Id, branchCampaign.Version);

        Assert.False(refused.Ok);
        Assert.Contains("read-only", refused.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(branchCampaign.IsDeleted);
    }

    // ---- harness -----------------------------------------------------------------------------------

    private sealed class Harness
    {
        private string _role;
        private Guid? _userId;

        public Harness(string role = Roles.TenantAdmin, Guid? userId = null)
        {
            _role = role;
            _userId = userId ?? AdminId;
            Clock = new TestClock();
        }

        public TestClock Clock { get; }

        public FakeCampaignRepository Campaigns { get; } = new();

        public FakeMessageLogRepository Logs { get; } = new();

        public FakeInteractionRepository Interactions { get; } = new();

        public FakeLeadRepository Leads { get; } = new();

        public FakeContactRepository Contacts { get; } = new();

        private TestUser User => new(_role, _userId);

        public CampaignService Service =>
            new(new FakeUnitOfWorkFactory(BuildUnitOfWork()),
                new FakeSender(),
                new TenantAccessPolicy(User),
                Clock,
                new AllFeatures(),
                new DefaultRules(),
                new Events());

        public void UseAdmin()
        {
            _role = Roles.TenantAdmin;
            _userId = AdminId;
        }

        public Contact AddLead(
            string name,
            bool consentSms,
            bool consentEmail = false,
            string? phone = "09170000000",
            string? email = "maria@example.test",
            ContactType type = ContactType.Customer,
            DateTime? activity = null)
        {
            var contact = new Contact
            {
                FullName = name,
                Phone = phone,
                Email = email,
                ConsentSms = consentSms,
                ConsentEmail = consentEmail,
                Type = type,
                Source = LeadSource.Facebook
            };
            Contacts.Rows.Add(contact);

            var lead = new Lead
            {
                ContactId = contact.Id,
                Contact = contact,
                ParcelId = ParcelId,
                Stage = LeadStage.Contacted,
                LastActivityAtUtc = activity ?? Now,
                AssignedStaffId = AgentId
            };
            Leads.Rows.Add(lead);
            return contact;
        }

        public Campaign AddCampaign(Guid createdBy, CampaignStatus status)
        {
            var campaign = new Campaign
            {
                Name = "December offer",
                Offer = "5% off",
                Channel = CampaignChannel.Sms,
                Body = "Hello from the team",
                ValidFromUtc = Now.AddDays(-1),
                ValidToUtc = Now.AddDays(20),
                AudienceJson = "{}",
                Status = status,
                CreatedByStaffId = createdBy,
                CreatedAtUtc = Now,
                UpdatedAtUtc = Now
            };
            Campaigns.Rows.Add(campaign);
            return campaign;
        }

        public async Task<Campaign> DraftCampaignAsync(DateTime? validTo = null)
        {
            var draft = Draft() with { ValidToUtc = validTo ?? Now.AddDays(20) };
            var saved = await Service.SaveDraftAsync(draft);
            Assert.True(saved.Ok, saved.Message);
            return Campaigns.Rows.Single();
        }

        public async Task<Campaign> ApprovedCampaignAsync()
        {
            var campaign = await DraftCampaignAsync();
            var submitted = await Service.SubmitAsync(campaign.Id, campaign.Version);
            Assert.True(submitted.Ok, submitted.Message);
            await UseAdminApproveAsync(campaign.Id);
            return Campaigns.Rows.Single();
        }

        public async Task UseAdminApproveAsync(Guid id)
        {
            UseAdmin();
            var approved = await Service.ApproveAsync(id, Campaigns.Rows.Single(row => row.Id == id).Version);
            Assert.True(approved.Ok, approved.Message);
        }

        private FakeUnitOfWork BuildUnitOfWork() => new(Leads, Contacts, Interactions, Campaigns, Logs);
    }

    private static CampaignDraft Draft(Guid? id = null, int version = 0) => new(
        id,
        "December offer",
        ParcelId,
        "5% off",
        Now.AddDays(-1),
        Now.AddDays(20),
        CampaignChannel.Sms,
        null,
        "Hello from the team",
        CampaignAudienceFilter.Everyone with { Temperatures = null, ParcelIds = null },
        version);

    [Fact]
    public async Task Promotions_are_saved_as_a_clean_checklist_and_read_back()
    {
        var harness = new Harness();

        var saved = await harness.Service.SaveDraftAsync(Draft() with
        {
            Promotions = ["Free cleaning", " Price discount ", "free cleaning", "", "Open house sale"]
        });

        Assert.True(saved.Ok, saved.Message);
        Assert.Equal(["Free cleaning", "Price discount", "Open house sale"], saved.Value!.Promotions);

        var reloaded = await harness.Service.GetAsync(saved.Value.Id);

        Assert.True(reloaded.Ok, reloaded.Message);
        Assert.Equal(["Free cleaning", "Price discount", "Open house sale"], reloaded.Value!.Promotions);
    }

    [Fact]
    public async Task A_campaign_saved_without_promotions_reads_back_an_empty_checklist()
    {
        var harness = new Harness();

        var saved = await harness.Service.SaveDraftAsync(Draft());

        Assert.True(saved.Ok, saved.Message);
        Assert.Empty(saved.Value!.Promotions);
    }

    // ---- fakes -------------------------------------------------------------------------------------

    private sealed class FakeUnitOfWork(
        ILeadRepository leads,
        IContactRepository contacts,
        IInteractionRepository interactions,
        ICampaignRepository campaigns,
        IMessageLogRepository logs) : ITenantUnitOfWork
    {
        public ILeadRepository Leads => leads;
        public IContactRepository Contacts => contacts;
        public IInteractionRepository Interactions => interactions;
        public ICampaignRepository Campaigns => campaigns;
        public IMessageLogRepository MessageLogs => logs;
        public IServiceCaseRepository ServiceCases => throw new NotSupportedException();
        public IStageHistoryRepository StageHistories { get; } = new FakeStageHistoryRepository();
        public IOwnerRepository Owners => null!;
        public IParcelRepository Parcels => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IStaffRepository Staff => null!;
        public IBranchRepository Branches => null!;
        public ISettingRepository Settings => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IDealRepository Deals => null!;
        public IPaymentRepository Payments => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;
        public ICommissionRepository Commissions => null!;
        public IReferralBonusRepository ReferralBonuses => null!;
        public Task<int> SaveAsync() => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeUnitOfWorkFactory(FakeUnitOfWork uow) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => uow;
    }

    private sealed class FakeCampaignRepository : ICampaignRepository
    {
        public List<Campaign> Rows { get; } = [];

        public Task<Campaign?> GetAsync(
            Guid id, TenantDataScope? scope = null, bool includeArchived = false) =>
            Task.FromResult(Scope(scope)
                .FirstOrDefault(row => row.Id == id && (includeArchived || !row.IsDeleted)));

        public Task<IReadOnlyList<Campaign>> ListAsync(
            TenantDataScope? scope = null, bool archivedOnly = false) =>
            Task.FromResult<IReadOnlyList<Campaign>>(Scope(scope)
                .Where(row => row.IsDeleted == archivedOnly).ToList());

        public Task<IReadOnlyList<Campaign>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Campaign>>(
                Scope(scope).Where(row => !row.IsDeleted && row.ParcelId == parcelId).ToList());

        public void Add(Campaign campaign) => Rows.Add(campaign);

        private IEnumerable<Campaign> Scope(TenantDataScope? scope) =>
            scope?.Kind == TenantDataScopeKind.Agent && scope.Value.StaffId is { } staffId
                ? Rows.Where(row => row.CreatedByStaffId == staffId)
                : Rows;
    }

    private sealed class FakeMessageLogRepository : IMessageLogRepository
    {
        public List<MessageLog> Rows { get; } = [];

        public Task<IReadOnlyList<MessageLog>> ListByCampaignAsync(Guid campaignId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<MessageLog>>(
                Rows.Where(row => row.CampaignId == campaignId).ToList());

        public Task<IReadOnlyList<MessageLog>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<MessageLog>>(
                Rows.Where(row => row.ContactId == contactId).ToList());

        public Task<bool> ExistsAsync(Guid campaignId, Guid contactId) =>
            Task.FromResult(Rows.Any(row => row.CampaignId == campaignId && row.ContactId == contactId));

        public void Add(MessageLog log) => Rows.Add(log);
    }

    private sealed class FakeLeadRepository : ILeadRepository
    {
        public List<Lead> Rows { get; } = [];

        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) =>
            Task.FromResult<Lead?>(Rows.FirstOrDefault(row => row.Id == id));

        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) =>
            GetAsync(id, scope);

        public Task<IReadOnlyList<Lead>> ListAsync(
            LeadStage? stage, string? search, Guid? assignedStaffId = null, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>(Scoped(scope).ToList());

        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>(
                Scoped(scope).Where(row => row.ContactId == contactId).ToList());

        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) => throw new NotSupportedException();
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) => throw new NotSupportedException();
        public void Add(Lead lead) => throw new NotSupportedException();

        private IEnumerable<Lead> Scoped(TenantDataScope? scope) =>
            scope?.Kind == TenantDataScopeKind.Agent && scope.Value.StaffId is { } staffId
                ? Rows.Where(row => row.AssignedStaffId == staffId)
                : Rows;
    }

    private sealed class FakeContactRepository : IContactRepository
    {
        public List<Contact> Rows { get; } = [];

        public Task<Contact?> GetAsync(Guid id, TenantDataScope? scope = null) =>
            Task.FromResult(Rows.FirstOrDefault(row => row.Id == id));

        public Task<IReadOnlyList<Contact>> ListReferralContactsAsync(TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<Contact?> FindByPhoneOrEmailAsync(string? phoneNormalized, string? email) => throw new NotSupportedException();
        public Task<IReadOnlyList<Contact>> FindMatchesAsync(IReadOnlyCollection<string> phoneNumbers, IReadOnlyCollection<string> emails, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Contact>> SearchAsync(string? text, TenantDataScope? scope = null) => throw new NotSupportedException();
        public void Add(Contact contact) => Rows.Add(contact);
    }

    private sealed class FakeInteractionRepository : IInteractionRepository
    {
        public List<Interaction> Rows { get; } = [];

        public Task<IReadOnlyList<Interaction>> ListAsync(Guid? leadId, InteractionType? type, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Interaction>>(Rows);

        public Task<IReadOnlyList<Interaction>> ListByLeadAsync(Guid leadId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Interaction>>(Rows.Where(row => row.LeadId == leadId).ToList());

        public void Add(Interaction interaction) => Rows.Add(interaction);
    }

    private sealed class FakeStageHistoryRepository : IStageHistoryRepository
    {
        public Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<StageHistory>>([]);

        public void Add(StageHistory history) { }
    }

    private sealed class FakeSender : IMessageSender
    {
        public Task<MessageSendResult> SendAsync(MessageRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(MessageSendResult.HandedOff);
    }

    private sealed class DefaultRules : ICampaignScoringRules
    {
        public Task<LeadScoringRules> GetAsync() => Task.FromResult(LeadScoringRules.Default);
    }

    private sealed class Events : IDomainEventDispatcher
    {
        public List<IDomainEvent> Dispatched { get; } = [];

        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default)
        {
            Dispatched.Add(domainEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class AllFeatures : ITenantFeatures
    {
        public bool DataCollection => true;
        public bool MainTransaction => true;
        public bool DealsPayments => true;
        public bool BusinessIntelligence => true;
        public bool Actions => true;
        public bool Branching => true;
    }

    private sealed class TestUser(string role, Guid? userId) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string UserName => "tester";
        public Guid? TenantId => Guid.Parse("cccccccc-0000-0000-0000-000000000001");
        public Guid? BranchId => role == Roles.BranchManager
            ? Guid.Parse("cccccccc-0000-0000-0000-0000000000b9")
            : null;
        public string Role => role;
        public Tier? Tier => WayPlot.domain.Common.Tier.B;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow { get; set; } = Now;
        public DateTime ToLocal(DateTime utc) => utc;
    }
}
