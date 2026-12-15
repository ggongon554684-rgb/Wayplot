using WayPlot.domain.Common;
using Xunit;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.Campaigns;

namespace WayPlot.Tests.Campaigns;

/// <summary>
/// The Campaigns screen keeps its list filter and its toolbar rules in <see cref="CampaignsScreenState"/>,
/// not in the view. These tests prove the rules without a window: which rows a Show filter keeps, and
/// which buttons a role sees, may press, or reads a reason on.
/// </summary>
public sealed class CampaignsScreenStateTests
{
    private static readonly Guid Id = Guid.NewGuid();

    private static CampaignListItem Row(
        CampaignStatus status,
        bool archived = false,
        bool canEdit = false,
        bool canReview = false,
        bool canExport = false,
        bool canMarkSent = false,
        bool canCancel = false,
        bool canArchive = false) => new(
        Id, "December offer", "Lot 5", CampaignChannel.Sms, status, 4,
        DateTime.UtcNow, DateTime.UtcNow.AddDays(20), null, null,
        archived ? "Archived" : status.ToString(), 3,
        canEdit, canReview, canExport, canMarkSent, canCancel, archived, canArchive);

    [Theory]
    [InlineData(CampaignStatus.Draft, CampaignFilter.Active, true)]
    [InlineData(CampaignStatus.PendingApproval, CampaignFilter.Active, true)]
    [InlineData(CampaignStatus.Approved, CampaignFilter.Active, true)]
    [InlineData(CampaignStatus.Expired, CampaignFilter.Active, false)]
    [InlineData(CampaignStatus.Sent, CampaignFilter.Finished, true)]
    [InlineData(CampaignStatus.Expired, CampaignFilter.Finished, true)]
    [InlineData(CampaignStatus.Cancelled, CampaignFilter.Finished, false)]
    [InlineData(CampaignStatus.Cancelled, CampaignFilter.Cancelled, true)]
    [InlineData(CampaignStatus.Draft, CampaignFilter.Cancelled, false)]
    public void The_show_filter_keeps_only_its_own_rows(
        CampaignStatus status, CampaignFilter filter, bool expected)
    {
        Assert.Equal(expected, CampaignsScreenState.Matches(Row(status), filter));
    }

    [Fact]
    public void An_archived_campaign_is_listed_only_under_archived()
    {
        var archived = Row(CampaignStatus.Sent, archived: true);

        Assert.True(CampaignsScreenState.Matches(archived, CampaignFilter.Archived));
        Assert.False(CampaignsScreenState.Matches(archived, CampaignFilter.Active));
        Assert.False(CampaignsScreenState.Matches(archived, CampaignFilter.Finished));
        Assert.False(CampaignsScreenState.Matches(archived, CampaignFilter.Cancelled));
    }

    [Fact]
    public void A_tenant_admin_may_delete_a_campaign_in_any_state()
    {
        var state = CampaignsScreenState.For(
            Row(CampaignStatus.Sent), canWrite: true, canReview: true, canDeleteAny: true);

        Assert.True(state.Delete.Visible);
        Assert.True(state.Delete.Enabled);
        Assert.Null(state.Delete.Reason);
    }

    [Fact]
    public void An_agent_deletes_only_their_own_draft_and_reads_why_otherwise()
    {
        var ownDraft = CampaignsScreenState.For(
            Row(CampaignStatus.Draft, canEdit: true), canWrite: true, canReview: false, canDeleteAny: false);
        Assert.True(ownDraft.Delete.Enabled);

        var ownSent = CampaignsScreenState.For(
            Row(CampaignStatus.Sent, canEdit: true), canWrite: true, canReview: false, canDeleteAny: false);
        Assert.True(ownSent.Delete.Visible);
        Assert.False(ownSent.Delete.Enabled);
        Assert.Equal("Agents may delete only their own draft campaigns.", ownSent.Delete.Reason);
    }

    [Fact]
    public void The_delete_button_is_muted_on_no_selection_and_on_an_archived_row()
    {
        var none = CampaignsScreenState.For(null, canWrite: true, canReview: true, canDeleteAny: true);
        Assert.True(none.Delete.Visible);
        Assert.False(none.Delete.Enabled);
        Assert.Equal("Select a campaign first.", none.Delete.Reason);

        var archived = CampaignsScreenState.For(
            Row(CampaignStatus.Sent, archived: true), canWrite: true, canReview: true, canDeleteAny: true);
        Assert.False(archived.Delete.Enabled);
        Assert.Equal("This campaign is already archived.", archived.Delete.Reason);
    }

    [Fact]
    public void A_read_only_session_sees_no_writing_button_at_all()
    {
        var branchManager = CampaignsScreenState.For(
            Row(CampaignStatus.Draft), canWrite: false, canReview: false, canDeleteAny: false);

        Assert.False(branchManager.New.Visible);
        Assert.False(branchManager.Edit.Visible);
        Assert.False(branchManager.Submit.Visible);
        Assert.False(branchManager.Delete.Visible);
        Assert.False(branchManager.Approve.Visible);
        // Reading the list and refreshing it stays available.
        Assert.True(branchManager.Refresh.Visible);
        Assert.True(branchManager.Refresh.Enabled);
    }

    [Fact]
    public void Review_is_offered_only_while_a_campaign_waits_for_approval()
    {
        var waiting = CampaignsScreenState.For(
            Row(CampaignStatus.PendingApproval, canReview: true), canWrite: true, canReview: true, canDeleteAny: true);
        Assert.True(waiting.Approve.Visible);
        Assert.True(waiting.Approve.Enabled);
        Assert.True(waiting.Reject.Enabled);

        var draft = CampaignsScreenState.For(
            Row(CampaignStatus.Draft), canWrite: true, canReview: true, canDeleteAny: true);
        Assert.False(draft.Approve.Enabled);
        Assert.Equal("Nothing is waiting for approval. Submit the draft first.", draft.Approve.Reason);
    }

    [Fact]
    public void Export_and_mark_sent_follow_the_row_and_explain_their_order()
    {
        var approved = CampaignsScreenState.For(
            Row(CampaignStatus.Approved, canExport: true, canMarkSent: true),
            canWrite: true, canReview: true, canDeleteAny: true);
        Assert.True(approved.Export.Enabled);
        Assert.True(approved.MarkSent.Enabled);

        var draft = CampaignsScreenState.For(
            Row(CampaignStatus.Draft), canWrite: true, canReview: true, canDeleteAny: true);
        Assert.False(draft.Export.Enabled);
        Assert.Equal("An approved campaign can be exported.", draft.Export.Reason);
        Assert.Equal("Export an approved campaign first.", draft.MarkSent.Reason);
    }

    [Fact]
    public void Archive_appears_only_when_the_row_can_be_archived()
    {
        var sent = CampaignsScreenState.For(
            Row(CampaignStatus.Sent, canArchive: true), canWrite: true, canReview: true, canDeleteAny: true);
        Assert.True(sent.Archive.Visible);
        Assert.True(sent.Archive.Enabled);

        var draft = CampaignsScreenState.For(
            Row(CampaignStatus.Draft), canWrite: true, canReview: true, canDeleteAny: true);
        Assert.False(draft.Archive.Visible);
    }
}
