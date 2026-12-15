using System.Data;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using WayPlot.api.Controllers.Staff.Campaigns;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.Tests.UI;

namespace WayPlot.Tests.Campaigns;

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
        Assert.Single(saved.Audience);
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

        var edited = await harness.Service.SaveCampaignAsync(Draft(approved.Id, approved.Version) with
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
        var saved = await harness.Service.SaveCampaignAsync(Draft());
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
        var saved = await harness.Service.SaveCampaignAsync(Draft());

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

    // ---- Phase 4: draft first, audience later, delete with a reason ---------------------------------

    [Fact]
    public async Task A_draft_can_be_started_with_a_reason_and_no_audience()
    {
        var harness = new Harness();

        var created = await harness.Service.CreateDraftAsync(new CampaignCreateRequest(
            "December offer", "Fill the December lots", CampaignChannel.Sms,
            OriginKpiKey: "open-leads", OriginRowKey: "open-leads:0:Ana Cruz"));

        Assert.True(created.Ok, created.Message);
        var campaign = Assert.Single(harness.Campaigns.Rows);
        Assert.Equal(CampaignStatus.Draft, campaign.Status);
        Assert.Equal("Fill the December lots", campaign.Reason);
        Assert.Equal("open-leads", campaign.OriginKpiKey);
        Assert.Equal("open-leads:0:Ana Cruz", campaign.OriginRowKey);
        // An empty audience is not "everyone": the audience is chosen in a later step.
        Assert.False(campaign.AudienceFilterSet);
        Assert.Empty(harness.Campaigns.Audience);
    }

    [Fact]
    public async Task Starting_a_draft_without_a_reason_is_refused()
    {
        var harness = new Harness();

        var created = await harness.Service.CreateDraftAsync(new CampaignCreateRequest(
            "December offer", "  ", CampaignChannel.Sms));

        Assert.False(created.Ok);
        Assert.Equal("Say why this campaign exists.", created.Message);
        Assert.Empty(harness.Campaigns.Rows);
    }

    [Fact]
    public async Task A_draft_may_be_saved_before_the_message_is_written()
    {
        var harness = new Harness();

        var saved = await harness.Service.SaveCampaignAsync(Draft() with { Body = string.Empty });

        Assert.True(saved.Ok, saved.Message);
        Assert.Equal(string.Empty, saved.Value!.Body);

        // The message is still required to move the campaign on.
        harness.AddLead("Maria Santo", consentSms: true);
        var submitted = await harness.Service.SubmitAsync(saved.Value.Id, saved.Value.Version);
        Assert.False(submitted.Ok);
        Assert.Equal("Write the message before submitting it.", submitted.Message);
    }

    [Fact]
    public async Task Saving_a_campaign_stores_the_draft_its_promotions_and_its_audience_in_one_call()
    {
        var harness = new Harness();
        harness.AddLead("Maria Santo", consentSms: true);

        var saved = await harness.Service.SaveCampaignAsync(Draft() with
        {
            Promotions = ["Free cleaning", "Price discount"]
        });

        Assert.True(saved.Ok, saved.Message);
        var campaign = Assert.Single(harness.Campaigns.Rows);
        Assert.Equal(1, saved.Value!.RecipientCount);
        Assert.Single(harness.Campaigns.Audience);
        Assert.Equal(["Free cleaning", "Price discount"],
            harness.Campaigns.Promotions.Select(row => row.Label));
        Assert.Equal(harness.Campaigns.Promotions.Count, campaign.Promotions.Count);
    }

    [Fact]
    public async Task A_failed_save_stores_no_draft_its_promotions_or_its_audience()
    {
        var harness = new Harness();
        harness.AddLead("Maria Santo", consentSms: true);
        harness.FailOnSave = true;

        var saved = await harness.Service.SaveCampaignAsync(Draft() with
        {
            Promotions = ["Free cleaning"]
        });

        Assert.False(saved.Ok);
        Assert.Equal("The campaign could not be saved. Try again.", saved.Message);
        // The transaction is all or nothing: no half-saved draft, no orphan audience, no promotions.
        Assert.Empty(harness.Campaigns.Rows);
        Assert.Empty(harness.Campaigns.Audience);
        Assert.Empty(harness.Campaigns.Promotions);
    }

    [Fact]
    public async Task Only_the_save_path_stores_the_audience_and_the_consent_snapshot()
    {
        var harness = new Harness();
        harness.AddLead("Maria Santo", consentSms: true);
        var created = await harness.Service.CreateDraftAsync(new CampaignCreateRequest(
            "December offer", "Fill the December lots", CampaignChannel.Sms));
        Assert.True(created.Ok, created.Message);
        // A campaign written as a draft has no audience and no count yet.
        Assert.Empty(harness.Campaigns.Audience);
        Assert.Equal(0, created.Value!.RecipientCount);

        var saved = await harness.Service.SaveCampaignAsync(
            Draft(created.Value!.Id, created.Value.Version));

        Assert.True(saved.Ok, saved.Message);
        var member = Assert.Single(harness.Campaigns.Audience);
        Assert.True(member.ConsentSmsAtSelection);
        Assert.Equal(harness.Clock.UtcNow, member.SelectedAtUtc);
        Assert.Equal(1, saved.Value!.RecipientCount);
    }

    [Fact]
    public async Task A_draft_with_no_audience_cannot_be_submitted()
    {
        var harness = new Harness();
        harness.AddLead("Maria Santo", consentSms: true);
        var created = await harness.Service.CreateDraftAsync(new CampaignCreateRequest(
            "December offer", "Fill the December lots", CampaignChannel.Sms));

        var submitted = await harness.Service.SubmitAsync(created.Value!.Id, created.Value.Version);

        Assert.False(submitted.Ok);
        Assert.Equal("Choose the audience before submitting the campaign.", submitted.Message);
    }

    [Fact]
    public async Task A_tenant_admin_deletes_any_state_with_a_reason_and_the_row_is_kept()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        var campaign = harness.AddCampaign(AgentId, CampaignStatus.Sent);

        var deleted = await harness.Service.DeleteAsync(campaign.Id, new CampaignDeleteRequest(
            campaign.Version, CampaignDeletionReason.NoLeadsGenerated, "Nobody replied"));

        Assert.True(deleted.Ok, deleted.Message);
        // The status carries the deletion, so the soft-delete filter does not hide the row from BI.
        Assert.Equal(CampaignStatus.Deleted, campaign.Status);
        Assert.False(campaign.IsDeleted);
        Assert.Equal(CampaignDeletionReason.NoLeadsGenerated, campaign.DeletionReason);
        Assert.Equal("Nobody replied", campaign.DeletionNote);
        Assert.Equal(AdminId, campaign.DeletedByStaffId);

        var reasons = await harness.Service.LoadDeletionReasonsAsync();
        Assert.True(reasons.Ok, reasons.Message);
        var summary = Assert.Single(reasons.Value!);
        Assert.Equal(CampaignDeletionReason.NoLeadsGenerated, summary.Reason);
        Assert.Equal(1, summary.Count);
    }

    [Fact]
    public async Task An_agent_deletes_only_their_own_draft()
    {
        var harness = new Harness(Roles.Agent, AgentId);
        var draft = harness.AddCampaign(AgentId, CampaignStatus.Draft);
        var approved = harness.AddCampaign(AgentId, CampaignStatus.Approved);
        var somebodyElse = harness.AddCampaign(Guid.NewGuid(), CampaignStatus.Draft);

        var own = await harness.Service.DeleteAsync(draft.Id, new CampaignDeleteRequest(
            draft.Version, CampaignDeletionReason.WrongAudience));
        Assert.True(own.Ok, own.Message);
        Assert.Equal(CampaignStatus.Deleted, draft.Status);

        var notDraft = await harness.Service.DeleteAsync(approved.Id, new CampaignDeleteRequest(
            approved.Version, CampaignDeletionReason.WrongAudience));
        Assert.False(notDraft.Ok);
        Assert.Equal("Agents may delete only their own draft campaigns.", notDraft.Message);
        Assert.NotEqual(CampaignStatus.Deleted, approved.Status);

        // Another agent's campaign is outside this session's scope, so it reads as not found.
        var foreign = await harness.Service.DeleteAsync(somebodyElse.Id, new CampaignDeleteRequest(
            somebodyElse.Version, CampaignDeletionReason.WrongAudience));
        Assert.False(foreign.Ok);
        Assert.NotEqual(CampaignStatus.Deleted, somebodyElse.Status);
    }

    [Fact]
    public async Task The_other_reason_needs_a_note()
    {
        var harness = new Harness(Roles.TenantAdmin, AdminId);
        var campaign = harness.AddCampaign(AgentId, CampaignStatus.Cancelled);

        var refused = await harness.Service.DeleteAsync(campaign.Id, new CampaignDeleteRequest(
            campaign.Version, CampaignDeletionReason.Other));
        Assert.False(refused.Ok);
        Assert.Equal("Write a short note that explains the deletion.", refused.Message);

        var accepted = await harness.Service.DeleteAsync(campaign.Id, new CampaignDeleteRequest(
            campaign.Version, CampaignDeletionReason.Other, "Lot was withdrawn by the owner"));
        Assert.True(accepted.Ok, accepted.Message);
        Assert.Equal(CampaignDeletionReason.Other, campaign.DeletionReason);
    }

    [Fact]
    public async Task A_branch_manager_cannot_delete_and_a_super_admin_is_refused()
    {
        var branch = new Harness(Roles.BranchManager, AdminId);
        var campaign = branch.AddCampaign(AgentId, CampaignStatus.Draft);
        var refused = await branch.Service.DeleteAsync(campaign.Id, new CampaignDeleteRequest(
            campaign.Version, CampaignDeletionReason.WrongAudience));
        Assert.False(refused.Ok);
        Assert.NotEqual(CampaignStatus.Deleted, campaign.Status);

        var superAdmin = new Harness(Roles.SuperAdmin, AdminId);
        var other = superAdmin.AddCampaign(AgentId, CampaignStatus.Draft);
        var refusedSuperAdmin = await superAdmin.Service.DeleteAsync(other.Id,
            new CampaignDeleteRequest(other.Version, CampaignDeletionReason.WrongAudience));
        Assert.False(refusedSuperAdmin.Ok);
        Assert.NotEqual(CampaignStatus.Deleted, other.Status);
    }

    // ---- harness -----------------------------------------------------------------------------------

    private sealed class Harness
    {
        private string _role;
        private Guid? _userId;

        // Campaign drafting is Agent work under the strict split, so that is the default author.
        public Harness(string role = Roles.Agent, Guid? userId = null)
        {
            _role = role;
            _userId = userId ?? (role == Roles.Agent ? AgentId : AdminId);
            Clock = new TestClock();
            // Every campaign in these tests names this lot, and the parcel check reads it.
            Parcels.Rows.Add(new Parcel
            {
                Id = ParcelId,
                Label = "Lot 1",
                Status = ParcelStatus.Available
            });
        }

        public TestClock Clock { get; }

        public FakeCampaignRepository Campaigns { get; } = new();

        public FakeMessageLogRepository Logs { get; } = new();

        public FakeInteractionRepository Interactions { get; } = new();

        public FakeLeadRepository Leads { get; } = new();

        public FakeParcelRepository Parcels { get; } = new();

        public FakeDealRepository Deals { get; } = new();

        public FakeContactRepository Contacts { get; } = new();

        private TestUser User => new(_role, _userId);

        public CampaignService Service =>
            new(new FakeUnitOfWorkFactory(BuildUnitOfWork()),
                new FakeSender(),
                new TenantAccessPolicy(User),
                Clock,
                new FakeTenantFeatures(),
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
                AudienceFilterSet = true,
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
            var saved = await Service.SaveCampaignAsync(draft);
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
            UseAgent();
        }

        public void UseAgent()
        {
            _role = Roles.Agent;
            _userId = AgentId;
        }

        /// <summary>When true, the next save fails, as a database failure would.</summary>
        public bool FailOnSave { get; set; }

        private FakeUnitOfWork BuildUnitOfWork() =>
            new(Leads, Contacts, Interactions, Campaigns, Logs, Parcels, Deals)
            {
                FailOnSave = FailOnSave
            };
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
        version,
        Reason: "Fill the December lots");

    [Fact]
    public async Task Promotions_are_saved_as_a_clean_checklist_and_read_back()
    {
        var harness = new Harness();

        var saved = await harness.Service.SaveCampaignAsync(Draft() with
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

        var saved = await harness.Service.SaveCampaignAsync(Draft());

        Assert.True(saved.Ok, saved.Message);
        Assert.Empty(saved.Value!.Promotions);
    }

    // ---- goals, results and delete -----------------------------------------------------------------

    [Fact]
    public void A_goal_can_only_name_a_figure_the_dashboard_computes()
    {
        Assert.Equal(5, CampaignGoalRules.Metrics.Count);
        // A metric the dashboard does not report cannot be stored.
        Assert.NotNull(CampaignGoalRules.InvalidReason(
            new CampaignGoal((CampaignGoalMetric)99, 10, 30)));
        // Viewings is not a figure BI reports, so no goal text offers it.
        Assert.DoesNotContain(
            CampaignGoalRules.Metrics.Select(CampaignGoalRules.Text),
            text => text.Contains("Viewing", StringComparison.Ordinal));
    }

    [Fact]
    public void A_goal_with_a_zero_target_or_a_window_longer_than_a_year_is_refused()
    {
        Assert.NotNull(CampaignGoalRules.InvalidReason(
            new CampaignGoal(CampaignGoalMetric.LeadsOnParcel, 0, 30)));
        Assert.NotNull(CampaignGoalRules.InvalidReason(
            new CampaignGoal(CampaignGoalMetric.LeadsOnParcel, 5, 0)));
        Assert.NotNull(CampaignGoalRules.InvalidReason(
            new CampaignGoal(CampaignGoalMetric.LeadsOnParcel, 5, 366)));
        Assert.Null(CampaignGoalRules.InvalidReason(
            new CampaignGoal(CampaignGoalMetric.LeadsOnParcel, 5, 30)));
    }

    [Fact]
    public async Task Setting_a_goal_stores_the_dashboard_baseline_as_an_audit_line()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        harness.Leads.Rows[0].CreatedAtUtc = Now.AddDays(-5);

        var saved = await harness.Service.SaveCampaignAsync(Draft() with
        {
            Goal = new CampaignGoal(CampaignGoalMetric.LeadsOnParcel, 3, 14)
        });

        Assert.True(saved.Ok, saved.Message);
        var campaign = harness.Campaigns.Rows.Single();
        Assert.Equal(CampaignGoalMetric.LeadsOnParcel, campaign.GoalMetric);
        Assert.Equal(3m, campaign.GoalTarget);
        Assert.Equal(14, campaign.GoalWindowDays);
        // One lead arrived in the 90 days before the goal was set.
        Assert.Equal(1m, campaign.BaselineMeasure);
        Assert.Contains("Leads on this parcel", campaign.BaselineSnapshot!, StringComparison.Ordinal);
        Assert.Contains("Lot 1", campaign.BaselineSnapshot!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_audience_step_stores_consenting_people_once()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        harness.AddLead("Jose Cruz", consentSms: false);
        var campaign = await harness.DraftCampaignAsync();

        var first = await harness.Service.SaveAudienceAsync(campaign.Id,
            new CampaignAudienceSaveRequest(campaign.Version, CampaignAudienceFilter.Everyone));

        Assert.True(first.Ok, first.Message);
        Assert.Single(harness.Campaigns.Audience);
        Assert.Equal(1, first.Value!.RecipientCount);

        var second = await harness.Service.SaveAudienceAsync(campaign.Id,
            new CampaignAudienceSaveRequest(
                harness.Campaigns.Rows.Single().Version, CampaignAudienceFilter.Everyone));

        Assert.True(second.Ok, second.Message);
        // Re-choosing replaces the rows: one person is never counted twice.
        Assert.Single(harness.Campaigns.Audience);
    }

    [Fact]
    public async Task Choosing_an_audience_with_an_old_version_is_refused()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.DraftCampaignAsync();

        var stale = await harness.Service.SaveAudienceAsync(campaign.Id,
            new CampaignAudienceSaveRequest(campaign.Version + 5, CampaignAudienceFilter.Everyone));

        Assert.False(stale.Ok);
        // The refused save stored nothing: the count is the one the draft already had.
        Assert.Equal(campaign.Audience.Count, harness.Campaigns.Rows.Single().Audience.Count);
    }

    [Fact]
    public async Task Submitting_a_campaign_on_a_lot_that_is_not_available_is_refused()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        harness.Parcels.Rows.Single().Status = (ParcelStatus)99;
        var campaign = await harness.DraftCampaignAsync();

        var submitted = await harness.Service.SubmitAsync(campaign.Id, campaign.Version);

        Assert.False(submitted.Ok);
        Assert.Contains("Available", submitted.Message, StringComparison.Ordinal);
        Assert.Equal(CampaignStatus.Draft, harness.Campaigns.Rows.Single().Status);
    }

    [Fact]
    public async Task Send_returns_the_campaign_to_draft_when_the_lot_is_no_longer_available()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.ApprovedCampaignAsync();
        harness.Parcels.Rows.Single().Status = (ParcelStatus)99;

        var sent = await harness.Service.MarkSentAsync(
            campaign.Id, harness.Campaigns.Rows.Single().Version);

        Assert.False(sent.Ok);
        Assert.Contains("Returned automatically", sent.Message, StringComparison.Ordinal);
        var row = harness.Campaigns.Rows.Single();
        Assert.Equal(CampaignStatus.Draft, row.Status);
        Assert.Null(row.MarkedSentAtUtc);
    }

    [Fact]
    public async Task The_result_measures_the_days_after_the_send_against_the_baseline()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var draft = await harness.DraftCampaignAsync();
        var saved = await harness.Service.SaveCampaignAsync(
            Draft(draft.Id, harness.Campaigns.Rows.Single().Version) with
            {
                Goal = new CampaignGoal(CampaignGoalMetric.LeadsOnParcel, 1, 7)
            });
        Assert.True(saved.Ok, saved.Message);

        var current = harness.Campaigns.Rows.Single();
        var submitted = await harness.Service.SubmitAsync(current.Id, current.Version);
        Assert.True(submitted.Ok, submitted.Message);
        await harness.UseAdminApproveAsync(current.Id);
        var approved = harness.Campaigns.Rows.Single();
        var exported = await harness.Service.ExportAsync(approved.Id);
        Assert.True(exported.Ok, exported.Message);
        var sent = await harness.Service.MarkSentAsync(
            approved.Id, harness.Campaigns.Rows.Single().Version);
        Assert.True(sent.Ok, sent.Message);

        // One new inquiry arrives two days after the send and nobody else does.
        harness.Clock.UtcNow = Now.AddDays(3);
        harness.AddLead("New Inquiry", consentSms: true);
        harness.Leads.Rows[^1].CreatedAtUtc = Now.AddDays(2);

        var result = await harness.Service.GetResultAsync(approved.Id);

        Assert.True(result.Ok, result.Message);
        Assert.Equal(0m, result.Value!.Baseline);
        Assert.Equal(1m, result.Value.Actual);
        Assert.True(result.Value.TargetMet);
        Assert.Equal(Now, result.Value.FromUtc);
        Assert.Equal(Now.AddDays(7), result.Value.ToUtc);
    }

    [Fact]
    public async Task Deleting_a_sent_campaign_keeps_the_row_and_stores_the_numbers()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.ApprovedCampaignAsync();
        await harness.Service.ExportAsync(campaign.Id);
        var current = harness.Campaigns.Rows.Single();
        Assert.True((await harness.Service.MarkSentAsync(current.Id, current.Version)).Ok);

        harness.UseAdmin();
        var deleted = await harness.Service.DeleteAsync(campaign.Id,
            new CampaignDeleteRequest(
                harness.Campaigns.Rows.Single().Version, CampaignDeletionReason.SentInError));

        Assert.True(deleted.Ok, deleted.Message);
        var row = harness.Campaigns.Rows.Single();
        Assert.Equal(CampaignStatus.Deleted, row.Status);
        // The soft-delete filter stays false, so the dashboard still sees the row.
        Assert.False(row.IsDeleted);
        Assert.NotNull(row.MetricsSnapshotAtDelete);
        Assert.Contains("Recipients", row.MetricsSnapshotAtDelete!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_delete_basis_suggests_no_response_after_a_week_without_replies()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);
        var campaign = await harness.ApprovedCampaignAsync();
        await harness.Service.ExportAsync(campaign.Id);
        var current = harness.Campaigns.Rows.Single();
        Assert.True((await harness.Service.MarkSentAsync(current.Id, current.Version)).Ok);
        harness.Clock.UtcNow = Now.AddDays(8);

        var basis = await harness.Service.GetDeletionBasisAsync(campaign.Id);

        Assert.True(basis.Ok, basis.Message);
        Assert.Equal(CampaignDeletionReason.NoResponse, basis.Value!.SuggestedReason);
        Assert.Equal(1, basis.Value.SentCount);
        Assert.Equal(0, basis.Value.RepliesAfterSend);
    }

    [Fact]
    public async Task Saving_a_draft_with_deferred_audience_keeps_audience_unset_until_step2()
    {
        var harness = new Harness();
        harness.AddLead("Maria Reyes", consentSms: true);

        var saved = await harness.Service.SaveCampaignAsync(
            Draft() with { DeferAudience = true });

        Assert.True(saved.Ok, saved.Message);
        Assert.False(saved.Value!.AudienceFilterSet);
        Assert.Equal(0, saved.Value.RecipientCount);
        Assert.Contains("Choose its audience next", saved.Message, StringComparison.OrdinalIgnoreCase);

        // Step 2 must still run before the draft can be submitted.
        var prematureSubmit = await harness.Service.SubmitAsync(saved.Value.Id, saved.Value.Version);
        Assert.False(prematureSubmit.Ok);
        Assert.Contains("audience", prematureSubmit.Message, StringComparison.OrdinalIgnoreCase);

        var withAudience = await harness.Service.SaveAudienceAsync(
            saved.Value.Id, new CampaignAudienceSaveRequest(saved.Value.Version, CampaignAudienceFilter.Everyone));
        Assert.True(withAudience.Ok, withAudience.Message);
        Assert.True(withAudience.Value!.AudienceFilterSet);
        Assert.Equal(1, withAudience.Value.RecipientCount);

        var submitted = await harness.Service.SubmitAsync(withAudience.Value.Id, withAudience.Value.Version);
        Assert.True(submitted.Ok, submitted.Message);
    }

    [Fact]
    public async Task Exporting_succeeds_when_a_contact_has_multiple_leads()
    {
        var harness = new Harness();
        var contact = harness.AddLead("Maria Reyes", consentSms: true);
        harness.Leads.Rows.Add(new Lead
        {
            Id = Guid.NewGuid(),
            ContactId = contact.Id,
            Contact = contact,
            ParcelId = Guid.NewGuid(),
            Stage = LeadStage.Viewing,
            LastActivityAtUtc = Now,
            AssignedStaffId = AgentId
        });

        var approved = await harness.ApprovedCampaignAsync();
        var exported = await harness.Service.ExportAsync(approved.Id);

        Assert.True(exported.Ok, exported.Message);
        var recipient = Assert.Single(exported.Value!.Recipients);
        Assert.Equal("Maria Reyes", recipient.Name);
    }

    [Fact]
    public async Task Saving_audience_does_not_double_count_when_repository_attaches_navigation_like_ef()
    {
        var harness = new Harness();
        harness.Campaigns.SimulateEfFixup = true;
        harness.AddLead("Maria Reyes", consentSms: true);

        var saved = await harness.Service.SaveCampaignAsync(Draft() with { DeferAudience = true });
        Assert.True(saved.Ok, saved.Message);

        var withAudience = await harness.Service.SaveAudienceAsync(
            saved.Value!.Id, new CampaignAudienceSaveRequest(saved.Value.Version, CampaignAudienceFilter.Everyone));

        Assert.True(withAudience.Ok, withAudience.Message);
        Assert.Equal(1, withAudience.Value!.RecipientCount);
        Assert.Single(harness.Campaigns.Rows.Single().Audience);
    }

    [Fact]
    public void Delete_endpoint_authorizes_both_agent_and_tenant_admin()
    {
        var method = typeof(CampaignsController).GetMethod(nameof(CampaignsController.DeleteAsync));
        Assert.NotNull(method);

        var authorize = method!.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);

        var allowed = authorize!.Roles!.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains(Roles.Agent, allowed);
        Assert.Contains(Roles.TenantAdmin, allowed);
        Assert.DoesNotContain(Roles.BranchManager, allowed);
        Assert.DoesNotContain(Roles.SuperAdmin, allowed);
    }

    // ---- fakes -------------------------------------------------------------------------------------

    private sealed class FakeUnitOfWork(
        ILeadRepository leads,
        IContactRepository contacts,
        IInteractionRepository interactions,
        ICampaignRepository campaigns,
        IMessageLogRepository logs,
        IParcelRepository parcels,
        IDealRepository deals) : ITenantUnitOfWork
    {
        public ILeadRepository Leads => leads;
        public IContactRepository Contacts => contacts;
        public IInteractionRepository Interactions => interactions;
        public ICampaignRepository Campaigns => campaigns;
        public IMessageLogRepository MessageLogs => logs;
        public IServiceCaseRepository ServiceCases => throw new NotSupportedException();
        public IStageHistoryRepository StageHistories { get; } = new FakeStageHistoryRepository();
        public IOwnerRepository Owners => null!;
        public IParcelRepository Parcels => parcels;
        public IUtilityRepository Utilities => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IStaffRepository Staff => null!;
        public IBranchRepository Branches => null!;
        public ISettingRepository Settings => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IDealRepository Deals => deals;
        public IPaymentRepository Payments => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;
        public ICommissionRepository Commissions => null!;
        public ICommissionRuleRepository CommissionRules => null!;
        public IReferralBonusRepository ReferralBonuses => null!;
        /// <summary>When true, the save fails the way a database failure would.</summary>
        public bool FailOnSave { get; init; }

        public Task<int> SaveAsync() => FailOnSave
            ? Task.FromException<int>(new InvalidOperationException("the database refused the save"))
            : Task.FromResult(1);

        /// <summary>
        /// Runs the operation and, when it throws, puts every fake table back the way it was. That is
        /// what the real transaction does, so a test can prove that a failed save stores nothing.
        /// </summary>
        public async Task ExecuteInTransactionAsync(Func<Task> operation)
        {
            var campaigns = Campaigns as FakeCampaignRepository;
            var rows = campaigns?.Rows.ToList();
            var audience = campaigns?.Audience.ToList();
            var promotions = campaigns?.Promotions.ToList();
            var filterParcels = campaigns?.FilterParcels.ToList();
            var filterTemps = campaigns?.FilterTemperatures.ToList();
            var logs = (MessageLogs as FakeMessageLogRepository)?.Rows.ToList();
            try
            {
                await operation();
            }
            catch
            {
                if (campaigns is not null)
                {
                    if (rows is not null) { campaigns.Rows.Clear(); campaigns.Rows.AddRange(rows); }
                    if (audience is not null) { campaigns.Audience.Clear(); campaigns.Audience.AddRange(audience); }
                    if (promotions is not null) { campaigns.Promotions.Clear(); campaigns.Promotions.AddRange(promotions); }
                    if (filterParcels is not null) { campaigns.FilterParcels.Clear(); campaigns.FilterParcels.AddRange(filterParcels); }
                    if (filterTemps is not null) { campaigns.FilterTemperatures.Clear(); campaigns.FilterTemperatures.AddRange(filterTemps); }
                }
                if (logs is not null)
                {
                    var logRows = (MessageLogs as FakeMessageLogRepository)!.Rows;
                    logRows.Clear();
                    logRows.AddRange(logs);
                }
                throw;
            }
        }

        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) =>
            ExecuteInTransactionAsync(operation);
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

        public List<CampaignAudienceMember> Audience { get; } = [];

        public List<CampaignPromotion> Promotions { get; } = [];

        public List<CampaignFilterParcel> FilterParcels { get; } = [];

        public List<CampaignFilterTemperature> FilterTemperatures { get; } = [];

        public Task<IReadOnlyList<CampaignPromotion>> ListPromotionsAsync(Guid campaignId) =>
            Task.FromResult<IReadOnlyList<CampaignPromotion>>(
                Promotions.Where(row => row.CampaignId == campaignId).ToList());

        public void AddPromotion(CampaignPromotion promotion) => Promotions.Add(promotion);

        public void RemovePromotion(CampaignPromotion promotion) => Promotions.Remove(promotion);

        public Task<IReadOnlyList<CampaignFilterParcel>> ListFilterParcelsAsync(Guid campaignId) =>
            Task.FromResult<IReadOnlyList<CampaignFilterParcel>>(
                FilterParcels.Where(row => row.CampaignId == campaignId).ToList());

        public void AddFilterParcel(CampaignFilterParcel item) => FilterParcels.Add(item);

        public void RemoveFilterParcel(CampaignFilterParcel item) => FilterParcels.Remove(item);

        public Task<IReadOnlyList<CampaignFilterTemperature>> ListFilterTemperaturesAsync(Guid campaignId) =>
            Task.FromResult<IReadOnlyList<CampaignFilterTemperature>>(
                FilterTemperatures.Where(row => row.CampaignId == campaignId).ToList());

        public void AddFilterTemperature(CampaignFilterTemperature item) => FilterTemperatures.Add(item);

        public void RemoveFilterTemperature(CampaignFilterTemperature item) => FilterTemperatures.Remove(item);

        public Task<IReadOnlyList<Campaign>> ListDeletedAsync(TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Campaign>>(Scope(scope)
                .Where(row => (row.IsDeleted || row.Status == CampaignStatus.Deleted)
                    && row.DeletionReason is not null).ToList());

        public Task<IReadOnlyList<CampaignAudienceMember>> ListAudienceAsync(Guid campaignId) =>
            Task.FromResult<IReadOnlyList<CampaignAudienceMember>>(
                Audience.Where(row => row.CampaignId == campaignId).ToList());

        public bool SimulateEfFixup { get; set; }

        public void AddAudience(CampaignAudienceMember member)
        {
            Audience.Add(member);
            if (SimulateEfFixup && member.Campaign is not null)
                member.Campaign.Audience.Add(member);
        }

        public void RemoveAudience(CampaignAudienceMember member) => Audience.Remove(member);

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
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>(
                Scoped(scope).Where(row => row.ParcelId == parcelId).ToList());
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

    private sealed class FakeParcelRepository : IParcelRepository
    {
        public List<Parcel> Rows { get; } = [];

        public Task<Parcel?> GetAsync(Guid id) =>
            Task.FromResult<Parcel?>(Rows.FirstOrDefault(row => row.Id == id));
        public Task<IReadOnlyList<Parcel>> ListAsync() =>
            Task.FromResult<IReadOnlyList<Parcel>>(Rows.ToList());
        public Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope) => ListAsync();
        public Task<IReadOnlyList<ParcelFilterOption>> ListFilterOptionsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null) =>
            Task.FromResult(Rows.Any(row => row.Id != exceptParcelId && row.Label == label));
        public Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId) => throw new NotSupportedException();
        public void Add(Parcel parcel) => Rows.Add(parcel);
        public void Touch(Parcel parcel) { }
    }

    private sealed class FakeDealRepository : IDealRepository
    {
        public List<Deal> Rows { get; } = [];

        public Task<Deal?> GetAsync(Guid id) =>
            Task.FromResult<Deal?>(Rows.FirstOrDefault(row => row.Id == id));
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<Deal>>(Rows.ToList());
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() => throw new NotSupportedException();
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) => throw new NotSupportedException();
        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public void Add(Deal deal) => Rows.Add(deal);
        public void Touch(Deal deal) { }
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
