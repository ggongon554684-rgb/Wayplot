using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.domain.Services.Staff.Campaigns;

/// <summary>
/// Promo campaigns from draft to hand-off. Nothing here sends over a network: the app prepares each
/// message through <see cref="IMessageSender"/>, writes the log rows, and a person sends the file.
/// A message is never an <see cref="Interaction"/>, so no lead score, activity date or quiet-lead
/// reminder changes because of a campaign.
/// </summary>
public sealed class CampaignService(
    ITenantUnitOfWorkFactory uowFactory,
    IMessageSender sender,
    TenantAccessPolicy access,
    IClock clock,
    ITenantFeatures features,
    ICampaignScoringRules scoringRules,
    IDomainEventDispatcher events) : ICampaignService
{
    public const string NotInPlanMessage = "Promo campaigns are not included in your plan.";
    public const string ConflictMessage = "The campaign changed at the same time. Refresh and try again.";
    public const string MissingMessage = "That campaign was not found or is outside your access scope.";
    private const string LoadFailed = "The campaigns could not be loaded. Check the database connection and try again.";
    private const string SaveFailed = "The campaign could not be saved. Try again.";
    private const string ManualSender = "manual";
    /// <summary>The note appended when the send step itself finds the lot is no longer Available.</summary>
    public const string AutomaticReturnNote = "Returned automatically: parcel no longer Available.";
    /// <summary>How many days after sending a campaign with no reply is called "no response".</summary>
    public const int DeletionNoResponseDays = 7;

    /// <summary>Whether this session may write at all. Branch Manager is read-only.</summary>
    public bool CanWrite => features.Actions && access.CanOperationalWork;

    public bool CanReview => features.Actions && access.IsTenantAdmin;

    public string? WriteUnavailableReason =>
        !features.Actions ? NotInPlanMessage
        : access.OperationalUnavailableReason;

    public string? ReviewUnavailableReason =>
        !features.Actions ? NotInPlanMessage
        : access.IsTenantAdmin ? null
        : "Only a Tenant Admin can approve or reject a campaign.";

    // ---- lists and loads -----------------------------------------------------------------------

    public async Task<ServiceResult<IReadOnlyList<CampaignListItem>>> LoadAsync(bool archivedOnly = false)
    {
        if (!features.Actions)
            return ServiceResult<IReadOnlyList<CampaignListItem>>.Fail(NotInPlanMessage);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<CampaignListItem>>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var rows = await uow.Campaigns.ListAsync(scope.Value, archivedOnly);
            var items = rows
                .OrderByDescending(row => row.UpdatedAtUtc)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
                .Select(row => ToListItem(row))
                .ToList();
            return ServiceResult<IReadOnlyList<CampaignListItem>>.Success(
                items, $"{items.Count} campaign{(items.Count == 1 ? string.Empty : "s")}.");
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<CampaignListItem>>.Fail(LoadFailed);
        }
    }

    public async Task<ServiceResult<CampaignDetail>> GetAsync(Guid id)
    {
        if (!features.Actions)
            return ServiceResult<CampaignDetail>.Fail(NotInPlanMessage);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignDetail>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, scope.Value, includeArchived: true);
            return campaign is null
                ? ServiceResult<CampaignDetail>.Fail(MissingMessage)
                : ServiceResult<CampaignDetail>.Success(ToDetail(campaign));
        }
        catch (Exception)
        {
            return ServiceResult<CampaignDetail>.Fail(LoadFailed);
        }
    }

    // ---- draft ---------------------------------------------------------------------------------

    /// <summary>
    /// Starts a campaign as a draft. A reason is required and an audience is not: the person writes
    /// why the campaign exists first, and chooses who it reaches afterwards.
    /// </summary>
    public async Task<ServiceResult<CampaignDetail>> CreateDraftAsync(CampaignCreateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var permission = WritePermission("start a campaign");
        if (!permission.Ok)
            return ServiceResult<CampaignDetail>.Fail(permission.Message);

        if (string.IsNullOrWhiteSpace(request.Name))
            return ServiceResult<CampaignDetail>.Fail("Give the campaign a name.");
        if (request.Name.Trim().Length > 120)
            return ServiceResult<CampaignDetail>.Fail("The campaign name must be 120 characters or fewer.");
        if (string.IsNullOrWhiteSpace(request.Reason))
            return ServiceResult<CampaignDetail>.Fail("Say why this campaign exists.");
        if (request.Reason.Trim().Length > 500)
            return ServiceResult<CampaignDetail>.Fail("The reason must be 500 characters or fewer.");
        if (CampaignGoalRules.InvalidReason(request.Goal) is { } goalError)
            return ServiceResult<CampaignDetail>.Fail(goalError);

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<CampaignDetail>.Fail(
                "Cannot start a campaign: your staff account could not be identified. Sign in again.");

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignDetail>.Fail(scope.Message);

        var today = clock.UtcNow.Date;
        var from = request.ValidFromUtc ?? today;
        var to = request.ValidToUtc ?? from.AddDays(30);
        if (to <= from)
            return ServiceResult<CampaignDetail>.Fail("The last valid day must be after the first valid day.");

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = new Campaign
            {
                CreatedByStaffId = staffId,
                Name = request.Name.Trim(),
                Reason = request.Reason.Trim(),
                Channel = request.Channel,
                Offer = (request.Offer ?? string.Empty).Trim(),
                ParcelId = request.ParcelId,
                ValidFromUtc = from,
                ValidToUtc = to,
                Subject = null,
                Body = string.Empty,
                // An empty audience is not "everyone": the audience is chosen in a later step.
                AudienceFilterSet = false,
                OriginKpiKey = Clean(request.OriginKpiKey, 60),
                OriginRowKey = Clean(request.OriginRowKey, 200),
                Status = CampaignStatus.Draft
            };
            uow.Campaigns.Add(campaign);
            await ApplyGoalAsync(uow, scope.Value, campaign, request.Goal, clock.UtcNow);
            await uow.SaveAsync();

            await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
            return ServiceResult<CampaignDetail>.Success(ToDetail(campaign),
                "Campaign saved as a draft. Choose its audience next.");
        }
        catch (Exception)
        {
            return ServiceResult<CampaignDetail>.Fail(SaveFailed);
        }
    }

    /// <summary>
    /// Deletes a campaign with a reason. A Tenant Admin may delete one in any state; an Agent only
    /// their own draft. The row is kept (soft delete) with its reason, so the dashboard can report why
    /// campaigns stop instead of silently losing them.
    /// </summary>
    public async Task<ServiceResult<bool>> DeleteAsync(Guid id, CampaignDeleteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Reason == CampaignDeletionReason.Other && string.IsNullOrWhiteSpace(request.Note))
            return ServiceResult<bool>.Fail("Write a short note that explains the deletion.");

        // Deleting is shared work with different rules: an Agent may delete only their own draft, a
        // Tenant Admin may delete any state. The per-state check below decides which one applies.
        var permission = features.Actions
            ? access.RequireDataMutation("delete a campaign")
            : RuleResult.Fail(NotInPlanMessage);
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<bool>.Fail(
                "Cannot delete a campaign: your staff account could not be identified. Sign in again.");

        ServiceResult<bool> result = ServiceResult<bool>.Fail(SaveFailed);
        Campaign? deleted = null;
        try
        {
            await using var uow = uowFactory.Create();
            await uow.ExecuteInTransactionAsync(async () =>
            {
                var campaign = await uow.Campaigns.GetAsync(id, scope.Value);
                if (campaign is null)
                {
                    result = ServiceResult<bool>.Fail(MissingMessage);
                    return;
                }
                // An Agent may delete only a draft they created; a Tenant Admin may delete any state.
                if (!access.IsTenantAdmin && !(access.IsAgent
                        && campaign.CreatedByStaffId == access.CurrentStaffId
                        && campaign.Status == CampaignStatus.Draft))
                {
                    result = ServiceResult<bool>.Fail(access.IsAgent
                        ? "Agents may delete only their own draft campaigns."
                        : WriteUnavailableReason ?? "You cannot delete this campaign.");
                    return;
                }
                if (campaign.Version != request.Version)
                {
                    result = ServiceResult<bool>.Fail(ConflictMessage);
                    return;
                }
                if (campaign.Status == CampaignStatus.Deleted)
                {
                    result = ServiceResult<bool>.Fail("This campaign is already deleted.");
                    return;
                }

                // An approved campaign may still be waiting to go out. Its prepared rows are
                // cancelled first, so no message leaves the app after the campaign is deleted.
                if (campaign.Status is CampaignStatus.Approved or CampaignStatus.PendingApproval)
                    await CancelPreparedMessagesAsync(uow, campaign.Id);

                var basis = await DeletionBasisAsync(uow, scope.Value, campaign);
                // Status becomes Deleted instead of IsDeleted: the soft-delete filter hides IsDeleted
                // rows from the dashboard, and a deleted campaign must stay countable there.
                campaign.Status = CampaignStatus.Deleted;
                campaign.DeletionReason = request.Reason;
                campaign.DeletionNote = Clean(request.Note, 500);
                campaign.DeletedAtUtc = clock.UtcNow;
                campaign.DeletedByStaffId = staffId;
                campaign.MetricsSnapshotAtDelete = basis.MetricsSnapshot;
                await uow.SaveAsync();
                deleted = campaign;
                result = ServiceResult<bool>.Success(true, campaign.MarkedSentAtUtc is null
                    ? "Campaign deleted and archived."
                    : "Campaign deleted. Its sent messages stay logged against the customers.");
            });
        }
        catch (CampaignConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail(ConflictMessage);
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(SaveFailed);
        }

        if (!result.Ok || deleted is null)
            return result;

        await events.DispatchAsync(new CampaignChanged(deleted.Id, deleted.Status, clock.UtcNow));
        return result;
    }

    /// <summary>Deleted campaigns counted by the reason a person gave. Counts only, no names.</summary>
    public async Task<ServiceResult<IReadOnlyList<CampaignDeletionSummary>>> LoadDeletionReasonsAsync()
    {
        if (!features.Actions)
            return ServiceResult<IReadOnlyList<CampaignDeletionSummary>>.Fail(NotInPlanMessage);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<CampaignDeletionSummary>>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var rows = await uow.Campaigns.ListDeletedAsync(scope.Value);
            var items = rows
                .Where(campaign => campaign.DeletionReason is not null)
                .GroupBy(campaign => campaign.DeletionReason!.Value)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .Select(group => new CampaignDeletionSummary(
                    group.Key, DeletionReasonText(group.Key), group.Count()))
                .ToList();
            return ServiceResult<IReadOnlyList<CampaignDeletionSummary>>.Success(
                items, $"{rows.Count} deleted campaign{(rows.Count == 1 ? string.Empty : "s")}.");
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<CampaignDeletionSummary>>.Fail(LoadFailed);
        }
    }

    /// <summary>The short sentence a reason is shown with, in one place for the screen and the report.</summary>
    public static string DeletionReasonText(CampaignDeletionReason reason) => reason switch
    {
        CampaignDeletionReason.NoResponse => "No response",
        CampaignDeletionReason.NoLeadsGenerated => "No leads generated",
        CampaignDeletionReason.LotNoLongerAvailable => "Lot no longer available",
        CampaignDeletionReason.PriceOrOfferChanged => "Price or offer changed",
        CampaignDeletionReason.WrongAudience => "Wrong audience",
        CampaignDeletionReason.SentInError => "Sent in error",
        _ => "Other reason"
    };

    /// <summary>Trims an optional text and drops it when blank or over the column width.</summary>
    private static string? Clean(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var trimmed = text.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }

    /// <summary>Replaces the stored audience with the people who match now, with today's consent.</summary>
    private async Task ReplaceAudienceAsync(
        ITenantUnitOfWork uow, Campaign campaign, IReadOnlyList<AudienceCandidate> eligible)
    {
        foreach (var existing in await uow.Campaigns.ListAudienceAsync(campaign.Id))
        {
            uow.Campaigns.RemoveAudience(existing);
            campaign.Audience.Remove(existing);
        }

        var now = clock.UtcNow;
        foreach (var candidate in eligible)
        {
            var row = new CampaignAudienceMember
            {
                CampaignId = campaign.Id,
                Campaign = campaign,
                ContactId = candidate.ContactId,
                // The snapshot records both flags, so a later reader can tell which consent the
                // selection relied on instead of guessing from the campaign's channel.
                ConsentSmsAtSelection = candidate.ConsentSms,
                ConsentEmailAtSelection = candidate.ConsentEmail,
                SelectedAtUtc = now
            };
            uow.Campaigns.AddAudience(row);
            if (!campaign.Audience.Contains(row))
                campaign.Audience.Add(row);
        }
    }

    /// <summary>Replaces the normalized audience filter rows (parcels, temperatures and source).</summary>
    private static async Task ReplaceFilterAsync(
        ITenantUnitOfWork uow, Campaign campaign, CampaignAudienceFilter filter)
    {
        campaign.AudienceFilterSet = true;
        campaign.AudienceFilterSource = filter.Source;

        foreach (var existing in await uow.Campaigns.ListFilterParcelsAsync(campaign.Id))
        {
            uow.Campaigns.RemoveFilterParcel(existing);
            campaign.FilterParcels.Remove(existing);
        }

        foreach (var parcelId in filter.ParcelIdList.Distinct())
        {
            var row = new CampaignFilterParcel
            {
                CampaignId = campaign.Id,
                Campaign = campaign,
                ParcelId = parcelId
            };
            uow.Campaigns.AddFilterParcel(row);
            if (!campaign.FilterParcels.Contains(row))
                campaign.FilterParcels.Add(row);
        }

        foreach (var existing in await uow.Campaigns.ListFilterTemperaturesAsync(campaign.Id))
        {
            uow.Campaigns.RemoveFilterTemperature(existing);
            campaign.FilterTemperatures.Remove(existing);
        }

        foreach (var temperature in filter.TemperatureList.Distinct())
        {
            var row = new CampaignFilterTemperature
            {
                CampaignId = campaign.Id,
                Campaign = campaign,
                Temperature = temperature
            };
            uow.Campaigns.AddFilterTemperature(row);
            if (!campaign.FilterTemperatures.Contains(row))
                campaign.FilterTemperatures.Add(row);
        }
    }

    /// <summary>
    /// Saves the editor in one call and one transaction: the draft row, its promotions and its audience
    /// are written together. A draft can therefore never be stored without the audience it was saved
    /// with, and a failure at any step leaves none of the three changed.
    /// </summary>
    public async Task<ServiceResult<CampaignDetail>> SaveCampaignAsync(CampaignDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var permission = WritePermission("save a campaign");
        if (!permission.Ok)
            return ServiceResult<CampaignDetail>.Fail(permission.Message);

        var validation = Validate(draft);
        if (!validation.Ok)
            return ServiceResult<CampaignDetail>.Fail(validation.Message);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignDetail>.Fail(scope.Message);

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<CampaignDetail>.Fail(
                "Cannot save a campaign: your staff account could not be identified. Sign in again.");

        ServiceResult<CampaignDetail> result = ServiceResult<CampaignDetail>.Fail(SaveFailed);
        Campaign? saved = null;
        try
        {
            await using var uow = uowFactory.Create();
            await uow.ExecuteInTransactionAsync(async () =>
            {
                Campaign campaign;
                if (draft.Id is { } id)
                {
                    var existing = await uow.Campaigns.GetAsync(id, scope.Value);
                    if (existing is null)
                    {
                        result = ServiceResult<CampaignDetail>.Fail(MissingMessage);
                        return;
                    }
                    if (!CanEdit(existing))
                    {
                        result = ServiceResult<CampaignDetail>.Fail(EditRefusal(existing));
                        return;
                    }
                    if (existing.Version != draft.Version)
                    {
                        result = ServiceResult<CampaignDetail>.Fail(ConflictMessage);
                        return;
                    }
                    campaign = existing;
                    if (campaign.Status is CampaignStatus.Approved or CampaignStatus.PendingApproval
                        or CampaignStatus.Rejected)
                    {
                        campaign.Status = CampaignStatus.Draft;
                        campaign.ReviewNote = null;
                        campaign.SubmittedAtUtc = null;
                        campaign.SubmittedByStaffId = null;
                        campaign.ReviewedAtUtc = null;
                        campaign.ReviewedByStaffId = null;
                    }
                }
                else
                {
                    campaign = new Campaign { CreatedByStaffId = staffId };
                    uow.Campaigns.Add(campaign);
                }

                campaign.Name = draft.Name.Trim();
                campaign.Reason = draft.Reason.Trim();
                campaign.OriginKpiKey = Clean(draft.OriginKpiKey, 60);
                campaign.OriginRowKey = Clean(draft.OriginRowKey, 200);
                campaign.ParcelId = draft.ParcelId;
                campaign.Offer = draft.Offer.Trim();
                campaign.ValidFromUtc = draft.ValidFromUtc;
                campaign.ValidToUtc = draft.ValidToUtc;
                campaign.Channel = draft.Channel;
                campaign.Subject = string.IsNullOrWhiteSpace(draft.Subject) ? null : draft.Subject.Trim();
                campaign.Body = draft.Body;
                // A goal may be set, changed or cleared here. Changing it re-reads the baseline, so
                // the comparison always starts from a figure that was true when the goal was chosen.
                await ApplyGoalAsync(uow, scope.Value, campaign, draft.Goal, clock.UtcNow);
                await ReplacePromotionsAsync(uow, campaign, draft.Promotions);

                if (draft.DeferAudience)
                {
                    if (draft.Id is null)
                        campaign.AudienceFilterSet = false;

                    await uow.SaveAsync();
                    saved = campaign;
                    result = ServiceResult<CampaignDetail>.Success(ToDetail(campaign),
                        "Campaign saved as a draft. Choose its audience next.");
                    return;
                }

                var filter = draft.Filter ?? CampaignAudienceFilter.Everyone;
                await ReplaceFilterAsync(uow, campaign, filter);

                var candidates = await CandidatesAsync(uow, scope.Value);
                var eligible = CampaignAudience.Eligible(
                    candidates, filter, campaign.ParcelId, campaign.Channel);
                await ReplaceAudienceAsync(uow, campaign, eligible);

                // One save for the campaign, its promotions and its audience: EF sends them in one
                // transaction, so either all three are stored or none of them is.
                await uow.SaveAsync();
                saved = campaign;
                result = ServiceResult<CampaignDetail>.Success(ToDetail(campaign),
                    $"Campaign saved as a draft for {eligible.Count} "
                    + $"recipient{(eligible.Count == 1 ? string.Empty : "s")}.");
            });
        }
        catch (CampaignConcurrencyConflictException)
        {
            return ServiceResult<CampaignDetail>.Fail(ConflictMessage);
        }
        catch (Exception)
        {
            return ServiceResult<CampaignDetail>.Fail(SaveFailed);
        }

        if (!result.Ok || saved is null)
            return result;

        await events.DispatchAsync(new CampaignChanged(saved.Id, saved.Status, clock.UtcNow));
        return result;
    }

    /// <summary>The numbers the editor shows. Removed people are a count, never a name.</summary>
    public async Task<ServiceResult<CampaignAudiencePreview>> PreviewAudienceAsync(CampaignDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var permission = WritePermission("build an audience");
        if (!permission.Ok)
            return ServiceResult<CampaignAudiencePreview>.Fail(permission.Message);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignAudiencePreview>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var candidates = await CandidatesAsync(uow, scope.Value);
            var preview = CampaignAudience.Preview(
                candidates, draft.Filter, draft.ParcelId, draft.Channel);
            return ServiceResult<CampaignAudiencePreview>.Success(
                preview,
                $"{preview.Eligible} recipient{(preview.Eligible == 1 ? string.Empty : "s")} "
                + $"({preview.RemovedForNoConsent} removed for no consent).");
        }
        catch (Exception)
        {
            return ServiceResult<CampaignAudiencePreview>.Fail(
                "The audience could not be counted. Check the database connection and try again.");
        }
    }

    /// <summary>
    /// The audience step on a saved draft. The filter is stored, the people who match it today are
    /// written to the junction table with their consent, and consent for the campaign's channel is
    /// required: somebody who has not consented is never selected in the first place.
    /// </summary>
    public async Task<ServiceResult<CampaignDetail>> SaveAudienceAsync(
        Guid id, CampaignAudienceSaveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var permission = WritePermission("choose an audience");
        if (!permission.Ok)
            return ServiceResult<CampaignDetail>.Fail(permission.Message);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignDetail>.Fail(scope.Message);

        ServiceResult<CampaignDetail> result = ServiceResult<CampaignDetail>.Fail(SaveFailed);
        Campaign? saved = null;
        try
        {
            await using var uow = uowFactory.Create();
            await uow.ExecuteInTransactionAsync(async () =>
            {
                var campaign = await uow.Campaigns.GetAsync(id, scope.Value);
                if (campaign is null)
                {
                    result = ServiceResult<CampaignDetail>.Fail(MissingMessage);
                    return;
                }
                if (!CanEdit(campaign) || campaign.Status is CampaignStatus.Sent
                        or CampaignStatus.Cancelled or CampaignStatus.Expired or CampaignStatus.Deleted)
                {
                    result = ServiceResult<CampaignDetail>.Fail(EditRefusal(campaign));
                    return;
                }
                if (campaign.Version != request.Version)
                {
                    result = ServiceResult<CampaignDetail>.Fail(ConflictMessage);
                    return;
                }

                var filter = request.Filter ?? CampaignAudienceFilter.Everyone;
                await ReplaceFilterAsync(uow, campaign, filter);
                var candidates = await CandidatesAsync(uow, scope.Value);
                var eligible = CampaignAudience.Eligible(
                    candidates, filter, campaign.ParcelId, campaign.Channel);
                await ReplaceAudienceAsync(uow, campaign, eligible);
                await uow.SaveAsync();

                saved = campaign;
                result = ServiceResult<CampaignDetail>.Success(ToDetail(campaign),
                    $"Audience saved for {eligible.Count} "
                    + $"recipient{(eligible.Count == 1 ? string.Empty : "s")}.");
            });
        }
        catch (CampaignConcurrencyConflictException)
        {
            return ServiceResult<CampaignDetail>.Fail(ConflictMessage);
        }
        catch (Exception)
        {
            return ServiceResult<CampaignDetail>.Fail(SaveFailed);
        }

        if (!result.Ok || saved is null)
            return result;

        await events.DispatchAsync(new CampaignChanged(saved.Id, saved.Status, clock.UtcNow));
        return result;
    }

    /// <summary>
    /// The goal measured after the send against the baseline, both computed now from the tenant's
    /// records. Nothing is stored, so a corrected payment or a moved lead is reflected the next time
    /// somebody asks instead of being frozen into an old answer.
    /// </summary>
    public async Task<ServiceResult<CampaignResult>> GetResultAsync(Guid id)
    {
        if (!features.Actions)
            return ServiceResult<CampaignResult>.Fail(NotInPlanMessage);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignResult>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, scope.Value, includeArchived: true);
            if (campaign is null)
                return ServiceResult<CampaignResult>.Fail(MissingMessage);

            if (GoalOf(campaign) is not { } goal)
                return ServiceResult<CampaignResult>.Fail(
                    "This campaign has no goal, so there is no result to compare.");
            if (campaign.ParcelId is not { } parcelId)
                return ServiceResult<CampaignResult>.Fail(
                    "This campaign names no parcel, so its goal cannot be measured.");

            var sentAt = await SentAtAsync(uow, campaign);
            if (sentAt is null)
                return ServiceResult<CampaignResult>.Fail(
                    "The campaign has not been sent yet, so there is no result.");

            var from = sentAt.Value;
            var to = from.AddDays(goal.WindowDays);
            var actual = await MeasureAsync(uow, scope.Value, goal.Metric, parcelId, from, to);
            var baseline = campaign.BaselineMeasure
                ?? await MeasureAsync(uow, scope.Value, goal.Metric, parcelId,
                    from.AddDays(-90), from);
            var met = actual >= goal.Target;

            var summary = met
                ? $"{CampaignGoalRules.Text(goal.Metric)} reached {CampaignGoalRules.Value(goal.Metric, actual)} "
                  + $"against a target of {CampaignGoalRules.Value(goal.Metric, goal.Target)} in the {goal.WindowDays} days after sending."
                : $"{CampaignGoalRules.Text(goal.Metric)} reached {CampaignGoalRules.Value(goal.Metric, actual)} "
                  + $"of the {CampaignGoalRules.Value(goal.Metric, goal.Target)} target in the {goal.WindowDays} days after sending.";

            return ServiceResult<CampaignResult>.Success(new CampaignResult(
                goal.Metric, baseline, actual, met, from, to, summary), summary);
        }
        catch (Exception)
        {
            return ServiceResult<CampaignResult>.Fail(
                "The campaign result could not be measured. Check the database connection and try again.");
        }
    }

    /// <summary>
    /// The numbers the delete dialog shows beside the reasons. It also suggests one reason: a lot that
    /// is no longer Available, or a campaign sent at least seven days ago that brought no reply.
    /// </summary>
    public async Task<ServiceResult<CampaignDeletionBasis>> GetDeletionBasisAsync(Guid id)
    {
        if (!features.Actions)
            return ServiceResult<CampaignDeletionBasis>.Fail(NotInPlanMessage);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignDeletionBasis>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, scope.Value, includeArchived: true);
            return campaign is null
                ? ServiceResult<CampaignDeletionBasis>.Fail(MissingMessage)
                : ServiceResult<CampaignDeletionBasis>.Success(
                    await DeletionBasisAsync(uow, scope.Value, campaign));
        }
        catch (Exception)
        {
            return ServiceResult<CampaignDeletionBasis>.Fail(
                "The numbers behind this campaign could not be read. Check the database connection and try again.");
        }
    }

    // ---- approval ------------------------------------------------------------------------------

    public async Task<ServiceResult<bool>> SubmitAsync(Guid id, int version)
    {
        var permission = WritePermission("submit a campaign");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<bool>.Fail(
                "Cannot submit a campaign: your staff account could not be identified. Sign in again.");

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, scope.Value);
            if (campaign is null)
                return ServiceResult<bool>.Fail(MissingMessage);
            if (!CanEdit(campaign))
                return ServiceResult<bool>.Fail(EditRefusal(campaign));
            if (campaign.Version != version)
                return ServiceResult<bool>.Fail(ConflictMessage);
            if (campaign.Status is not (CampaignStatus.Draft or CampaignStatus.Rejected))
                return ServiceResult<bool>.Fail("Only a draft can be submitted for approval.");
            // An offer on a lot that is no longer Available cannot be approved: the business would
            // be promoting something it cannot sell. The same check runs again at approval and send.
            if (await ParcelRefusalAsync(uow, campaign.ParcelId) is { } parcelRefusal)
                return ServiceResult<bool>.Fail(parcelRefusal);
            // A draft started with no audience has never had one chosen, and an empty filter would
            // otherwise mean "everyone". Refuse instead of guessing who the message is for.
            if (!campaign.AudienceFilterSet)
                return ServiceResult<bool>.Fail("Choose the audience before submitting the campaign.");
            if (campaign.ValidToUtc <= clock.UtcNow)
                return ServiceResult<bool>.Fail("The offer's last valid day has already passed.");
            var filter = FilterOf(campaign);
            if (string.IsNullOrWhiteSpace(campaign.Body))
                return ServiceResult<bool>.Fail("Write the message before submitting it.");

            var candidates = await CandidatesAsync(uow, scope.Value);
            var preview = CampaignAudience.Preview(candidates, filter, campaign.ParcelId, campaign.Channel);
            if (preview.Eligible == 0)
                return ServiceResult<bool>.Fail(
                    preview.Matched > 0
                        ? "Nobody in this audience has consented to this channel yet."
                        : "This audience is empty. Widen the filters and try again.");

            campaign.Status = CampaignStatus.PendingApproval;
            // The count is not written here. SaveCampaignAsync is the only writer of a campaign's
            // audience and its size; submit only checks that somebody is still eligible.
            campaign.SubmittedAtUtc = clock.UtcNow;
            campaign.SubmittedByStaffId = staffId;
            campaign.ReviewNote = null;

            await uow.SaveAsync();

            await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
            return ServiceResult<bool>.Success(true,
                $"Submitted for approval for {preview.Eligible} recipient{(preview.Eligible == 1 ? string.Empty : "s")}.");
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(SaveFailed);
        }
    }

    public async Task<ServiceResult<bool>> ApproveAsync(Guid id, int version) =>
        await ReviewAsync(id, version, approve: true, note: null);

    /// <summary>A rejection returns the campaign to Draft with the note that explains why.</summary>
    public async Task<ServiceResult<bool>> RejectAsync(Guid id, int version, string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
            return ServiceResult<bool>.Fail("Write a note so the agent knows what to change.");

        return await ReviewAsync(id, version, approve: false, note: note.Trim());
    }

    private async Task<ServiceResult<bool>> ReviewAsync(Guid id, int version, bool approve, string? note)
    {
        var permission = access.RequireTenantAdmin("review a campaign");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(
                features.Actions ? permission.Message : NotInPlanMessage);

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<bool>.Fail(
                "Cannot review a campaign: your staff account could not be identified. Sign in again.");

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, new TenantDataScope(TenantDataScopeKind.Tenant));
            if (campaign is null)
                return ServiceResult<bool>.Fail(MissingMessage);
            if (campaign.Version != version)
                return ServiceResult<bool>.Fail(ConflictMessage);
            if (campaign.Status != CampaignStatus.PendingApproval)
                return ServiceResult<bool>.Fail("Only a campaign waiting for approval can be reviewed.");
            if (approve && await ParcelRefusalAsync(uow, campaign.ParcelId) is { } parcelRefusal)
                return ServiceResult<bool>.Fail(parcelRefusal);

            campaign.Status = approve ? CampaignStatus.Approved : CampaignStatus.Draft;
            campaign.ReviewNote = note;
            campaign.ReviewedAtUtc = clock.UtcNow;
            campaign.ReviewedByStaffId = staffId;

            await uow.SaveAsync();

            await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
            return ServiceResult<bool>.Success(true,
                approve ? "Campaign approved." : "Campaign rejected and returned to the agent.");
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(SaveFailed);
        }
    }

    // ---- export and send -------------------------------------------------------------------------

    /// <summary>
    /// Writes one log row per eligible recipient through the sender and returns the exact rows a person
    /// copies into a file. Consent is read now, so a re-export of an old campaign adds only people who
    /// are still eligible and never repeats a recipient who is already logged.
    /// </summary>
    public async Task<ServiceResult<CampaignExport>> ExportAsync(Guid id)
    {
        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<CampaignExport>.Fail(scope.Message);

        if (!features.Actions)
            return ServiceResult<CampaignExport>.Fail(NotInPlanMessage);

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, scope.Value);
            if (campaign is null)
                return ServiceResult<CampaignExport>.Fail(MissingMessage);
            if (!CanEdit(campaign))
                return ServiceResult<CampaignExport>.Fail(SendRefusal(campaign));

            // The last gate: if the lot stopped being Available while the campaign waited, nothing
            // is handed off. The campaign goes back to Draft with a note saying why.
            if (await ParcelRefusalAsync(uow, campaign.ParcelId) is { } parcelRefusal)
            {
                campaign.Status = CampaignStatus.Draft;
                campaign.ReviewNote = string.IsNullOrWhiteSpace(campaign.ReviewNote)
                    ? AutomaticReturnNote
                    : $"{campaign.ReviewNote} {AutomaticReturnNote}";
                await uow.SaveAsync();
                await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
                return ServiceResult<CampaignExport>.Fail($"{AutomaticReturnNote} {parcelRefusal}");
            }

            if (campaign.ValidToUtc <= clock.UtcNow)
            {
                if (campaign.Status != CampaignStatus.Expired)
                {
                    campaign.Status = CampaignStatus.Expired;
                    await uow.SaveAsync();
                    await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
                }

                return ServiceResult<CampaignExport>.Fail(
                    "The offer has expired. Change the dates and submit the campaign for approval again.");
            }

            if (campaign.Status != CampaignStatus.Approved)
                return ServiceResult<CampaignExport>.Fail("Only an approved campaign can be exported.");

            var filter = FilterOf(campaign);
            var candidates = await CandidatesAsync(uow, scope.Value);
            var eligible = CampaignAudience.Eligible(candidates, filter, campaign.ParcelId, campaign.Channel);
            // The stored audience is a snapshot for the audit trail. The send uses today's consent, so
            // anybody who dropped out since the selection is marked here with the reason instead of
            // being quietly messaged or quietly forgotten.
            var eligibleIds = eligible.Select(candidate => candidate.ContactId).ToHashSet();
            var withdrawn = 0;
            foreach (var stored in (await uow.Campaigns.ListAudienceAsync(campaign.Id))
                         .Where(row => row.ExcludedReason is null && !eligibleIds.Contains(row.ContactId)))
            {
                var contact = await uow.Contacts.GetAsync(stored.ContactId, scope.Value);
                stored.ExcludedReason = contact is null
                    ? CampaignAudienceExclusion.ContactArchived
                    : CampaignAudienceExclusion.ConsentWithdrawn;
                withdrawn++;
            }

            var added = 0;
            foreach (var candidate in eligible)
            {
                if (await uow.MessageLogs.ExistsAsync(campaign.Id, candidate.ContactId))
                    continue;
                if (CampaignAudience.Address(candidate, campaign.Channel) is not { } address)
                    continue;

                var result = await sender.SendAsync(new MessageRequest(
                    MessageKind.Promo, candidate.ContactId, campaign.Id, null,
                    campaign.Channel, address, campaign.Subject, campaign.Body));
                if (result.Delivery == MessageDelivery.Failed)
                    continue;

                uow.MessageLogs.Add(new MessageLog
                {
                    Kind = MessageKind.Promo,
                    CampaignId = campaign.Id,
                    ContactId = candidate.ContactId,
                    Channel = campaign.Channel,
                    Address = address,
                    Status = StatusFor(result),
                    Reason = result.Reason,
                    QueuedAtUtc = clock.UtcNow,
                    SentAtUtc = result.Delivery == MessageDelivery.Sent ? clock.UtcNow : null,
                    SentVia = result.Delivery == MessageDelivery.Sent ? campaign.Channel.ToString().ToLowerInvariant() : null,
                });
                added++;
            }

            await uow.SaveAsync();

            var logs = await uow.MessageLogs.ListByCampaignAsync(campaign.Id);
            var names = candidates
                .GroupBy(candidate => candidate.ContactId)
                .ToDictionary(group => group.Key, group => group.First().Name);
            var recipients = logs
                .Where(log => log.Status != MessageLogStatus.Failed)
                .Select(log => new CampaignRecipient(
                    log.ContactId,
                    names.TryGetValue(log.ContactId, out var name) ? name : "Customer",
                    log.Address))
                .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var excludedNote = withdrawn == 0
                ? string.Empty
                : $" {withdrawn} removed for withdrawn consent or an archived record.";
            return ServiceResult<CampaignExport>.Success(
                new CampaignExport(recipients, added),
                (added == 0
                    ? $"No new recipients. The file holds the {recipients.Count} already exported."
                    : $"Exported {recipients.Count} recipient{(recipients.Count == 1 ? string.Empty : "s")} ({added} new).")
                + excludedNote);
        }
        catch (Exception)
        {
            return ServiceResult<CampaignExport>.Fail(
                "The audience could not be exported. Check the database connection and try again.");
        }
    }

    /// <summary>
    /// Records that a person sent the prepared messages. Anyone whose consent was withdrawn after the
    /// export is skipped and the reason is kept, so the log never claims a message went out.
    /// </summary>
    public async Task<ServiceResult<bool>> MarkSentAsync(Guid id, int version)
    {
        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        if (!features.Actions)
            return ServiceResult<bool>.Fail(NotInPlanMessage);

        if (access.CurrentStaffId is not { } staffId)
            return ServiceResult<bool>.Fail(
                "Cannot mark the campaign sent: your staff account could not be identified. Sign in again.");

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, scope.Value);
            if (campaign is null)
                return ServiceResult<bool>.Fail(MissingMessage);
            if (!CanEdit(campaign))
                return ServiceResult<bool>.Fail(SendRefusal(campaign));
            if (campaign.Version != version)
                return ServiceResult<bool>.Fail(ConflictMessage);
            if (campaign.Status != CampaignStatus.Approved)
                return ServiceResult<bool>.Fail("Only an approved campaign can be marked as sent.");
            // The same gate the hand-off runs. A lot that stopped being Available after an earlier
            // export must not be recorded as sent, so the campaign goes back to Draft with the note.
            if (await ParcelRefusalAsync(uow, campaign.ParcelId) is { } parcelRefusal)
            {
                campaign.Status = CampaignStatus.Draft;
                campaign.ReviewNote = string.IsNullOrWhiteSpace(campaign.ReviewNote)
                    ? AutomaticReturnNote
                    : $"{campaign.ReviewNote} {AutomaticReturnNote}";
                await uow.SaveAsync();
                await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
                return ServiceResult<bool>.Fail($"{AutomaticReturnNote} {parcelRefusal}");
            }

            var logs = await uow.MessageLogs.ListByCampaignAsync(campaign.Id);
            var exported = logs.Where(log => log.Status == MessageLogStatus.Exported).ToList();
            if (exported.Count == 0)
                return ServiceResult<bool>.Fail("Export the audience first, then mark the campaign as sent.");

            var sent = 0;
            var skipped = 0;
            foreach (var log in exported)
            {
                var contact = await uow.Contacts.GetAsync(log.ContactId, scope.Value);
                var address = contact is null ? null : ConsentAddress(contact, campaign.Channel);
                if (address is null)
                {
                    log.Status = MessageLogStatus.Skipped;
                    log.Reason = "consent withdrawn";
                    skipped++;
                }
                else
                {
                    log.Status = MessageLogStatus.Sent;
                    log.SentAtUtc = clock.UtcNow;
                    log.SentVia = ManualSender;
                    sent++;
                }

            }

            campaign.Status = CampaignStatus.Sent;
            campaign.MarkedSentAtUtc = clock.UtcNow;
            campaign.MarkedSentByStaffId = staffId;

            await uow.SaveAsync();

            await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
            return ServiceResult<bool>.Success(true,
                skipped == 0
                    ? $"Marked {sent} message{(sent == 1 ? string.Empty : "s")} as sent."
                    : $"Marked {sent} as sent and skipped {skipped} whose consent was withdrawn.");
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(SaveFailed);
        }
    }

    public async Task<ServiceResult<bool>> CancelAsync(Guid id, int version)
    {
        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        if (!features.Actions)
            return ServiceResult<bool>.Fail(NotInPlanMessage);

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(id, scope.Value);
            if (campaign is null)
                return ServiceResult<bool>.Fail(MissingMessage);
            if (!CanEdit(campaign))
                return ServiceResult<bool>.Fail(EditRefusal(campaign));
            if (campaign.Version != version)
                return ServiceResult<bool>.Fail(ConflictMessage);
            if (campaign.Status is CampaignStatus.Sent or CampaignStatus.Cancelled or CampaignStatus.Expired)
                return ServiceResult<bool>.Fail("This campaign is finished and cannot be cancelled.");

            campaign.Status = CampaignStatus.Cancelled;
            await uow.SaveAsync();

            await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
            return ServiceResult<bool>.Success(true, "Campaign cancelled.");
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(SaveFailed);
        }
    }

    public async Task<ServiceResult<bool>> ArchiveAsync(Guid id, int version)
    {
        var permission = WritePermission("archive a campaign");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        ServiceResult<bool> result = ServiceResult<bool>.Fail(SaveFailed);
        Campaign? archived = null;
        try
        {
            await using var uow = uowFactory.Create();
            await uow.ExecuteInTransactionAsync(async () =>
            {
                var campaign = await uow.Campaigns.GetAsync(id, scope.Value);
                if (campaign is null)
                {
                    result = ServiceResult<bool>.Fail(MissingMessage);
                    return;
                }
                if (!CanEdit(campaign))
                {
                    result = ServiceResult<bool>.Fail(EditRefusal(campaign));
                    return;
                }
                if (campaign.Version != version)
                {
                    result = ServiceResult<bool>.Fail(ConflictMessage);
                    return;
                }
                if (campaign.Status is not (CampaignStatus.Sent or CampaignStatus.Cancelled))
                {
                    result = ServiceResult<bool>.Fail(
                        "Only a sent or cancelled campaign can be archived.");
                    return;
                }

                campaign.IsDeleted = true;
                await uow.SaveAsync();
                archived = campaign;
                result = ServiceResult<bool>.Success(true, "Campaign archived.");
            });
        }
        catch (CampaignConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail(ConflictMessage);
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(SaveFailed);
        }

        if (!result.Ok || archived is null)
            return result;

        await events.DispatchAsync(new CampaignChanged(archived.Id, archived.Status, clock.UtcNow));
        return result;
    }

    // ---- message log reads ---------------------------------------------------------------------

    public async Task<ServiceResult<IReadOnlyList<CampaignMessage>>> LoadMessagesAsync(Guid campaignId)
    {
        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<CampaignMessage>>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var campaign = await uow.Campaigns.GetAsync(campaignId, scope.Value);
            if (campaign is null)
                return ServiceResult<IReadOnlyList<CampaignMessage>>.Fail(MissingMessage);

            var logs = await uow.MessageLogs.ListByCampaignAsync(campaignId, scope.Value);
            var items = logs
                .OrderBy(log => log.Contact?.FullName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Select(log => new CampaignMessage(
                    log.Id, log.Contact?.FullName ?? "Customer", log.Address,
                    log.Status, log.Reason, log.QueuedAtUtc, log.SentAtUtc))
                .ToList();
            return ServiceResult<IReadOnlyList<CampaignMessage>>.Success(items);
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<CampaignMessage>>.Fail(LoadFailed);
        }
    }

    /// <summary>The short "Messages" list on a contact. Promo and payment reminders together.</summary>
    public async Task<ServiceResult<IReadOnlyList<ContactMessage>>> LoadContactMessagesAsync(Guid contactId)
    {
        var scope = access.GetDataReadScope("contact messages");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<ContactMessage>>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var logs = await uow.MessageLogs.ListByContactAsync(contactId, scope.Value);
            var items = logs
                .OrderByDescending(log => log.QueuedAtUtc)
                .Select(log => new ContactMessage(
                    log.Id, log.Kind, log.Channel, log.Status, log.QueuedAtUtc,
                    log.SentAtUtc, log.Campaign?.Name ?? null, log.Reason))
                .ToList();
            return ServiceResult<IReadOnlyList<ContactMessage>>.Success(items);
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<ContactMessage>>.Fail(LoadFailed);
        }
    }

    /// <summary>
    /// The campaigns that name a parcel: the lot its offer features, or a lot inside its audience
    /// filter. The promo log on the parcel screen reads this, so a lot shows what it was offered with.
    /// </summary>
    public async Task<ServiceResult<IReadOnlyList<ParcelCampaign>>> LoadParcelCampaignsAsync(Guid parcelId)
    {
        if (!features.Actions)
            return ServiceResult<IReadOnlyList<ParcelCampaign>>.Success([]);

        var scope = access.GetDataReadScope("campaigns");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<ParcelCampaign>>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var rows = await uow.Campaigns.ListAsync(scope.Value);
            var items = rows
                .Where(campaign => campaign.ParcelId == parcelId
                    || campaign.FilterParcels.Any(fp => !fp.IsDeleted && fp.ParcelId == parcelId))
                .OrderByDescending(campaign => campaign.UpdatedAtUtc)
                .Select(campaign => new ParcelCampaign(
                    campaign.Name,
                    StatusText(campaign.Status),
                    PromotionsOf(campaign),
                    campaign.ValidFromUtc,
                    campaign.ValidToUtc,
                    campaign.Channel,
                    ActiveRecipientCount(campaign),
                    campaign.ParcelId == parcelId))
                .ToList();
            return ServiceResult<IReadOnlyList<ParcelCampaign>>.Success(items);
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<ParcelCampaign>>.Fail(LoadFailed);
        }
    }

    // ---- rules ---------------------------------------------------------------------------------

    private RuleResult WritePermission(string action)
    {
        if (!features.Actions)
            return RuleResult.Fail(NotInPlanMessage);

        return access.RequireOperationalMutation(action);
    }

    public bool CanEdit(Campaign campaign) =>
        access.IsAgent && campaign.CreatedByStaffId == access.CurrentStaffId;

    private string EditRefusal(Campaign campaign) =>
        campaign.Status is CampaignStatus.Sent or CampaignStatus.Cancelled or CampaignStatus.Expired
            ? "This campaign is finished. Create a new one instead of changing it."
            : access.IsAgent
                ? "Agents may only change campaigns they created."
                : WriteUnavailableReason ?? "You cannot change this campaign.";

    private string SendRefusal(Campaign campaign) =>
        campaign.Status is CampaignStatus.Sent or CampaignStatus.Cancelled
            ? "This campaign is finished."
            : CanEdit(campaign)
                ? WriteUnavailableReason ?? "You cannot send this campaign."
                : "Agents may only export and send campaigns they created.";

    private static RuleResult Validate(CampaignDraft draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Name))
            return RuleResult.Fail("Give the campaign a name.");
        if (draft.Name.Trim().Length > 120)
            return RuleResult.Fail("The campaign name must be 120 characters or fewer.");
        if (string.IsNullOrWhiteSpace(draft.Reason))
            return RuleResult.Fail("Say why this campaign exists.");
        if (draft.Reason.Trim().Length > 500)
            return RuleResult.Fail("The reason must be 500 characters or fewer.");
        // A draft may be saved before the message is written: the message is required at submit time,
        // where SubmitAsync refuses an empty body with its own sentence.
        if (draft.Body.Length > 2000)
            return RuleResult.Fail("The message must be 2000 characters or fewer.");
        if (draft.Channel == CampaignChannel.Email && string.IsNullOrWhiteSpace(draft.Subject))
            return RuleResult.Fail("An email campaign needs a subject.");
        if (draft.ValidToUtc <= draft.ValidFromUtc)
            return RuleResult.Fail("The last valid day must be after the first valid day.");
        if (CampaignGoalRules.InvalidReason(draft.Goal) is { } goalError)
            return RuleResult.Fail(goalError);
        return RuleResult.Success();
    }

    private static MessageLogStatus StatusFor(MessageSendResult result) => result.Delivery switch
    {
        MessageDelivery.Sent => MessageLogStatus.Sent,
        MessageDelivery.HandedOff => MessageLogStatus.Exported,
        _ => MessageLogStatus.Failed
    };

    private static string? ConsentAddress(Contact contact, CampaignChannel channel) => channel switch
    {
        CampaignChannel.Sms => contact.ConsentSms && !string.IsNullOrWhiteSpace(contact.Phone)
            ? contact.Phone.Trim()
            : null,
        CampaignChannel.Email => contact.ConsentEmail && !string.IsNullOrWhiteSpace(contact.Email)
            ? contact.Email.Trim()
            : null,
        _ => null
    };

    /// <summary>The audience filter travels with the campaign as JSON; a blank one means everyone.</summary>
    public static CampaignAudienceFilter Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return CampaignAudienceFilter.Everyone;

        try
        {
            return JsonSerializer.Deserialize<CampaignAudienceFilter>(json) ?? CampaignAudienceFilter.Everyone;
        }
        catch (JsonException)
        {
            return CampaignAudienceFilter.Everyone;
        }
    }

    /// <summary>
    /// Everyone inside the caller's scope with the facts the filter and consent need. Temperature is
    /// computed with the same calculator the pipeline uses, so an audience cannot disagree with the
    /// badge a person sees on the lead.
    /// </summary>
    private async Task<List<AudienceCandidate>> CandidatesAsync(ITenantUnitOfWork uow, TenantDataScope scope)
    {
        var rules = await scoringRules.GetAsync();
        var leads = await uow.Leads.ListAsync(null, null, null, scope);
        var parcelCounts = new Dictionary<Guid, int>();
        var candidates = new List<AudienceCandidate>();

        foreach (var lead in leads)
        {
            if (lead.Contact is null)
                continue;
            if (!parcelCounts.TryGetValue(lead.ContactId, out var parcelCount))
            {
                var contactLeads = await uow.Leads.ListByContactAsync(lead.ContactId, scope);
                parcelCount = contactLeads.Select(item => item.ParcelId).Distinct().Count();
                parcelCounts[lead.ContactId] = parcelCount;
            }

            var history = await uow.StageHistories.ListByLeadAsync(lead.Id);
            var interactions = await uow.Interactions.ListByLeadAsync(lead.Id, scope);
            var facts = LeadScoreCalculator.Facts(
                interactions, history, lead.Stage, parcelCount, lead.LastActivityAtUtc);
            var temperature = LeadScoreCalculator.Calculate(facts, rules, clock.UtcNow).Temperature;

            candidates.Add(new AudienceCandidate(
                lead.ContactId, lead.Contact.FullName, lead.Contact.Phone, lead.Contact.Email,
                lead.Contact.ConsentSms, lead.Contact.ConsentEmail, temperature,
                lead.ParcelId, lead.Contact.Source, lead.Contact.Type));
        }

        return candidates;
    }

    private CampaignListItem ToListItem(Campaign campaign)
    {
        var editable = !campaign.IsDeleted && CanEdit(campaign);
        var open = campaign.Status is CampaignStatus.Draft or CampaignStatus.PendingApproval
            or CampaignStatus.Approved or CampaignStatus.Expired;
        return new CampaignListItem(
            campaign.Id, campaign.Name, campaign.Parcel?.Label, campaign.Channel, campaign.Status,
            ActiveRecipientCount(campaign), campaign.ValidFromUtc, campaign.ValidToUtc,
            campaign.SubmittedAtUtc, campaign.ReviewNote,
            campaign.IsDeleted ? "Archived" : StatusText(campaign.Status), campaign.Version,
            CanWrite && editable && campaign.Status is not (CampaignStatus.Sent or CampaignStatus.Cancelled),
            CanReview && campaign.Status == CampaignStatus.PendingApproval,
            CanWrite && editable && campaign.Status == CampaignStatus.Approved,
            CanWrite && editable && campaign.Status == CampaignStatus.Approved,
            CanWrite && editable && open,
            campaign.IsDeleted,
            CanWrite && editable && campaign.Status is (CampaignStatus.Sent or CampaignStatus.Cancelled),
            campaign.Reason,
            campaign.DeletionReason is { } reason ? DeletionReasonText(reason) : null,
            CampaignGoalRules.Text(GoalOf(campaign)),
            CanWrite && editable && campaign.Status == CampaignStatus.Draft,
            CanWrite && editable && campaign.Status == CampaignStatus.Draft);
    }

    /// <summary>The goal a campaign carries, or null when nobody set one.</summary>
    private static CampaignGoal? GoalOf(Campaign campaign) =>
        campaign.GoalMetric is { } metric && campaign.GoalTarget is { } target
            && campaign.GoalWindowDays is { } days
            ? new CampaignGoal(metric, target, days)
            : null;

    private static string StatusText(CampaignStatus status) => status switch
    {
        CampaignStatus.PendingApproval => "Waiting for approval",
        CampaignStatus.Approved => "Approved",
        CampaignStatus.Rejected => "Rejected",
        CampaignStatus.Sent => "Sent",
        CampaignStatus.Cancelled => "Cancelled",
        CampaignStatus.Expired => "Expired",
        CampaignStatus.Deleted => "Deleted",
        _ => "Draft"
    };

    private static CampaignDetail ToDetail(Campaign campaign) => new(
        campaign.Id, campaign.Name, campaign.ParcelId, campaign.Offer,
        campaign.ValidFromUtc, campaign.ValidToUtc, campaign.Channel, campaign.Subject, campaign.Body,
        FilterOf(campaign), campaign.Status, campaign.ReviewNote,
        ActiveRecipientCount(campaign), campaign.Version, PromotionsOf(campaign), campaign.IsDeleted,
        campaign.Reason, campaign.OriginKpiKey, campaign.OriginRowKey,
        campaign.DeletionReason, campaign.DeletionNote, null,
        GoalOf(campaign), campaign.BaselineSnapshot,
        campaign.DeletedAtUtc, campaign.MetricsSnapshotAtDelete, campaign.AudienceFilterSet);

    /// <summary>Reconstructs the typed audience filter from normalized filter columns and junction rows.</summary>
    public static CampaignAudienceFilter FilterOf(Campaign campaign)
    {
        var temperatures = campaign.FilterTemperatures
            .Where(row => !row.IsDeleted)
            .Select(row => row.Temperature)
            .Distinct()
            .ToList();
        var parcelIds = campaign.FilterParcels
            .Where(row => !row.IsDeleted)
            .Select(row => row.ParcelId)
            .Distinct()
            .ToList();
        if (temperatures.Count == 0 && parcelIds.Count == 0 && campaign.AudienceFilterSource is null)
            return CampaignAudienceFilter.Everyone;
        return new CampaignAudienceFilter(
            temperatures.Count > 0 ? temperatures : null,
            parcelIds.Count > 0 ? parcelIds : null,
            campaign.AudienceFilterSource);
    }

    private static int ActiveRecipientCount(Campaign campaign) =>
        campaign.Audience.Count(member => !member.IsDeleted);

    /// <summary>
    /// The checklist is a short list of labels, so blanks, repeats and over-long entries are dropped
    /// here rather than stored. Twelve is enough to describe any campaign the editor offers.
    /// </summary>
    private static IReadOnlyList<string> NormalizePromotions(IReadOnlyList<string>? promotions) =>
        (promotions ?? [])
            .Select(item => (item ?? string.Empty).Trim())
            .Where(item => item.Length > 0)
            .Select(item => item.Length > 60 ? item[..60] : item)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(12)
            .ToList();

    /// <summary>
    /// The promotion labels of one campaign, read from its junction rows. Promotions are a set, not a
    /// sequence, so the order is whatever the rows were stored in rather than a rule.
    /// </summary>
    private static IReadOnlyList<string> PromotionsOf(Campaign campaign) =>
        campaign.Promotions
            .Where(promotion => !promotion.IsDeleted)
            .Select(promotion => promotion.Label)
            .ToList();

    // ---- goal, parcel and delete helpers --------------------------------------------------------

    /// <summary>
    /// Why a campaign that names a parcel may not be offered, or null when it may. A campaign with no
    /// parcel is never refused here: there is nothing to check.
    /// </summary>
    private static async Task<string?> ParcelRefusalAsync(ITenantUnitOfWork uow, Guid? parcelId)
    {
        if (parcelId is not { } id)
            return null;

        var parcel = await uow.Parcels.GetAsync(id);
        return parcel is null
            ? "The parcel on this campaign no longer exists."
            : parcel.Status == ParcelStatus.Available
                ? null
                : $"The parcel {parcel.Label} is {parcel.Status}. Only an Available lot can be offered.";
    }

    /// <summary>
    /// Stores the goal, and re-reads the baseline whenever the goal changes. The baseline is what the
    /// dashboard said about the parcel and this metric on the day the goal was chosen: an audit record
    /// of the numbers the person was looking at, plus the number itself for the comparison.
    /// </summary>
    private async Task ApplyGoalAsync(
        ITenantUnitOfWork uow, TenantDataScope scope, Campaign campaign, CampaignGoal? goal, DateTime nowUtc)
    {
        var invalid = CampaignGoalRules.InvalidReason(goal);
        if (invalid is not null)
        {
            campaign.GoalMetric = null;
            campaign.GoalTarget = null;
            campaign.GoalWindowDays = null;
            campaign.BaselineSnapshot = null;
            campaign.BaselineMeasure = null;
            return;
        }

        if (goal is null)
        {
            campaign.GoalMetric = null;
            campaign.GoalTarget = null;
            campaign.GoalWindowDays = null;
            campaign.BaselineSnapshot = null;
            campaign.BaselineMeasure = null;
            return;
        }

        var unchanged = campaign.GoalMetric == goal.Metric && campaign.GoalTarget == goal.Target
            && campaign.GoalWindowDays == goal.WindowDays && campaign.BaselineSnapshot is not null;
        campaign.GoalMetric = goal.Metric;
        campaign.GoalTarget = goal.Target;
        campaign.GoalWindowDays = goal.WindowDays;
        if (unchanged)
            return;

        if (campaign.ParcelId is not { } parcelId)
        {
            campaign.BaselineSnapshot = "No parcel was chosen, so the dashboard has no figure for this goal.";
            campaign.BaselineMeasure = null;
            return;
        }

        var parcel = await uow.Parcels.GetAsync(parcelId);
        var label = parcel?.Label ?? "the parcel";
        var from = nowUtc.Date.AddDays(-90);
        var measure = await MeasureAsync(uow, scope, goal.Metric, parcelId, from, nowUtc);
        campaign.BaselineMeasure = measure;
        campaign.BaselineSnapshot = CampaignGoalRules.Snapshot(goal.Metric, label, measure, from, nowUtc, nowUtc);
    }

    /// <summary>The goal metric for one parcel inside a window, read from the tenant's own records.</summary>
    private static async Task<decimal> MeasureAsync(
        ITenantUnitOfWork uow, TenantDataScope scope, CampaignGoalMetric metric, Guid parcelId,
        DateTime fromUtc, DateTime toUtc)
    {
        var leads = await uow.Leads.ListAsync(null, null, null, scope);
        var deals = await uow.Deals.ListAsync(null, null);
        return CampaignGoalRules.Measure(metric, parcelId, leads, deals, fromUtc, toUtc);
    }

    /// <summary>When the campaign actually went out: the recorded send, or the oldest sent log row.</summary>
    private static async Task<DateTime?> SentAtAsync(ITenantUnitOfWork uow, Campaign campaign)
    {
        if (campaign.MarkedSentAtUtc is { } marked)
            return marked;

        var logs = await uow.MessageLogs.ListByCampaignAsync(campaign.Id);
        return logs
            .Where(log => log.Status == MessageLogStatus.Sent && log.SentAtUtc is not null)
            .Select(log => log.SentAtUtc)
            .DefaultIfEmpty(null)
            .Min();
    }

    /// <summary>
    /// The numbers the delete dialog shows: how many were selected, exported and sent, how many replied
    /// and how many leads arrived after the send, the lot's status, and the reason they suggest.
    /// </summary>
    private async Task<CampaignDeletionBasis> DeletionBasisAsync(
        ITenantUnitOfWork uow, TenantDataScope scope, Campaign campaign)
    {
        var logs = await uow.MessageLogs.ListByCampaignAsync(campaign.Id);
        var sent = logs.Count(log => log.Status == MessageLogStatus.Sent);
        var exported = logs.Count(log => log.Status == MessageLogStatus.Exported);
        var sentAt = campaign.MarkedSentAtUtc
            ?? logs.Where(log => log.SentAtUtc is not null).Select(log => log.SentAtUtc).DefaultIfEmpty(null).Min();

        var parcel = campaign.ParcelId is { } parcelId ? await uow.Parcels.GetAsync(parcelId) : null;

        var replies = 0;
        var leadsAfter = 0;
        if (campaign.ParcelId is { } campaignParcel)
        {
            var parcelLeads = await uow.Leads.ListByParcelAsync(campaignParcel, scope);
            if (sentAt is { } after)
            {
                leadsAfter = parcelLeads.Count(lead => lead.CreatedAtUtc >= after);
                var leadIds = parcelLeads.Select(lead => lead.Id).ToHashSet();
                var interactions = await uow.Interactions.ListAsync(null, null, scope);
                replies = interactions.Count(interaction => leadIds.Contains(interaction.LeadId)
                    && interaction.Direction == InteractionDirection.CustomerToUs
                    && interaction.OccurredAtUtc >= after);
            }
        }

        var lotUnavailable = parcel is not null && parcel.Status != ParcelStatus.Available;
        CampaignDeletionReason? suggested = lotUnavailable
            ? CampaignDeletionReason.LotNoLongerAvailable
            : sentAt is { } sentAtValue
              && sentAtValue <= clock.UtcNow.AddDays(-DeletionNoResponseDays) && replies == 0
                ? CampaignDeletionReason.NoResponse
                : null;

        var recipientCount = ActiveRecipientCount(campaign);
        var snapshot =
            $"Recipients {recipientCount}, exported {exported}, sent {sent}, replies {replies}, "
            + $"new leads {leadsAfter}"
            + (parcel is null ? ", no parcel." : $", lot {parcel.Label} is {parcel.Status}.");

        return new CampaignDeletionBasis(
            campaign.Name, StatusText(campaign.Status), recipientCount, exported, sent,
            replies, leadsAfter,
            parcel is null ? "No parcel" : parcel.Status.ToString(),
            suggested, snapshot);
    }

    /// <summary>Cancels the prepared rows of a campaign that will never be sent.</summary>
    private static async Task CancelPreparedMessagesAsync(ITenantUnitOfWork uow, Guid campaignId)
    {
        foreach (var log in await uow.MessageLogs.ListByCampaignAsync(campaignId))
        {
            if (log.Status != MessageLogStatus.Exported)
                continue;
            log.Status = MessageLogStatus.Skipped;
            log.Reason = "campaign deleted";
        }
    }

    /// <summary>Replaces the stored promotions with the cleaned set, one row per label.</summary>
    private async Task ReplacePromotionsAsync(
        ITenantUnitOfWork uow, Campaign campaign, IReadOnlyList<string>? promotions)
    {
        foreach (var existing in await uow.Campaigns.ListPromotionsAsync(campaign.Id))
        {
            uow.Campaigns.RemovePromotion(existing);
            campaign.Promotions.Remove(existing);
        }

        foreach (var label in NormalizePromotions(promotions))
        {
            var row = new CampaignPromotion
            {
                CampaignId = campaign.Id,
                Campaign = campaign,
                Label = label
            };
            uow.Campaigns.AddPromotion(row);
            if (!campaign.Promotions.Contains(row))
                campaign.Promotions.Add(row);
        }
    }
}
