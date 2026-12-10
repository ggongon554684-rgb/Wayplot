using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Services.Intelligence;

namespace WayPlot.domain.Services.Campaigns;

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

    /// <summary>Whether this session may write at all. Branch Manager is read-only.</summary>
    public bool CanWrite => features.Actions && (access.IsTenantAdmin || access.IsAgent);

    public bool CanReview => features.Actions && access.IsTenantAdmin;

    public string? WriteUnavailableReason =>
        !features.Actions ? NotInPlanMessage
        : access.MutationUnavailableReason;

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
    /// Saves the draft. An Agent may only change a campaign they created. Changing a campaign that was
    /// approved, submitted or rejected puts it back in Draft, so an approved message can never be edited
    /// into something else.
    /// </summary>
    public async Task<ServiceResult<CampaignDetail>> SaveDraftAsync(CampaignDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var permission = WritePermission("change a campaign");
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

        try
        {
            await using var uow = uowFactory.Create();
            Campaign campaign;
            if (draft.Id is { } id)
            {
                var existing = await uow.Campaigns.GetAsync(id, scope.Value);
                if (existing is null)
                    return ServiceResult<CampaignDetail>.Fail(MissingMessage);
                if (!CanEdit(existing))
                    return ServiceResult<CampaignDetail>.Fail(EditRefusal(existing));
                if (existing.Version != draft.Version)
                    return ServiceResult<CampaignDetail>.Fail(ConflictMessage);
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
                campaign = new Campaign
                {
                    CreatedByStaffId = staffId
                };
                uow.Campaigns.Add(campaign);
            }

            campaign.Name = draft.Name.Trim();
            campaign.ParcelId = draft.ParcelId;
            campaign.Offer = draft.Offer.Trim();
            campaign.PromotionsJson = JsonSerializer.Serialize(NormalizePromotions(draft.Promotions));
            campaign.ValidFromUtc = draft.ValidFromUtc;
            campaign.ValidToUtc = draft.ValidToUtc;
            campaign.Channel = draft.Channel;
            campaign.Subject = string.IsNullOrWhiteSpace(draft.Subject) ? null : draft.Subject.Trim();
            campaign.Body = draft.Body;
            campaign.AudienceJson = JsonSerializer.Serialize(draft.Filter);

            await uow.SaveAsync();

            await events.DispatchAsync(new CampaignChanged(campaign.Id, campaign.Status, clock.UtcNow));
            return ServiceResult<CampaignDetail>.Success(ToDetail(campaign), "Campaign saved as a draft.");
        }
        catch (Exception)
        {
            return ServiceResult<CampaignDetail>.Fail(SaveFailed);
        }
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
            if (campaign.ValidToUtc <= clock.UtcNow)
                return ServiceResult<bool>.Fail("The offer's last valid day has already passed.");
            if (string.IsNullOrWhiteSpace(campaign.Body))
                return ServiceResult<bool>.Fail("Write the message before submitting it.");

            var filter = Deserialize(campaign.AudienceJson);
            var candidates = await CandidatesAsync(uow, scope.Value);
            var preview = CampaignAudience.Preview(candidates, filter, campaign.ParcelId, campaign.Channel);
            if (preview.Eligible == 0)
                return ServiceResult<bool>.Fail(
                    preview.Matched > 0
                        ? "Nobody in this audience has consented to this channel yet."
                        : "This audience is empty. Widen the filters and try again.");

            campaign.Status = CampaignStatus.PendingApproval;
            campaign.RecipientCount = preview.Eligible;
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

            var filter = Deserialize(campaign.AudienceJson);
            var candidates = await CandidatesAsync(uow, scope.Value);
            var eligible = CampaignAudience.Eligible(candidates, filter, campaign.ParcelId, campaign.Channel);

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
            var names = candidates.ToDictionary(candidate => candidate.ContactId, candidate => candidate.Name);
            var recipients = logs
                .Where(log => log.Status != MessageLogStatus.Failed)
                .Select(log => new CampaignRecipient(
                    log.ContactId,
                    names.TryGetValue(log.ContactId, out var name) ? name : "Customer",
                    log.Address))
                .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return ServiceResult<CampaignExport>.Success(
                new CampaignExport(recipients, added),
                added == 0
                    ? $"No new recipients. The file holds the {recipients.Count} already exported."
                    : $"Exported {recipients.Count} recipient{(recipients.Count == 1 ? string.Empty : "s")} ({added} new).");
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
                    || Deserialize(campaign.AudienceJson).ParcelIdList.Contains(parcelId))
                .OrderByDescending(campaign => campaign.UpdatedAtUtc)
                .Select(campaign => new ParcelCampaign(
                    campaign.Name,
                    StatusText(campaign.Status),
                    Promotions(campaign.PromotionsJson),
                    campaign.ValidFromUtc,
                    campaign.ValidToUtc,
                    campaign.Channel,
                    campaign.RecipientCount,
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

        return access.RequireDataMutation(action);
    }

    public bool CanEdit(Campaign campaign) =>
        access.IsTenantAdmin || (access.IsAgent && campaign.CreatedByStaffId == access.CurrentStaffId);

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
        if (string.IsNullOrWhiteSpace(draft.Body))
            return RuleResult.Fail("Write the message.");
        if (draft.Body.Length > 2000)
            return RuleResult.Fail("The message must be 2000 characters or fewer.");
        if (draft.Channel == CampaignChannel.Email && string.IsNullOrWhiteSpace(draft.Subject))
            return RuleResult.Fail("An email campaign needs a subject.");
        if (draft.ValidToUtc <= draft.ValidFromUtc)
            return RuleResult.Fail("The last valid day must be after the first valid day.");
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
            campaign.RecipientCount, campaign.ValidFromUtc, campaign.ValidToUtc,
            campaign.SubmittedAtUtc, campaign.ReviewNote,
            campaign.IsDeleted ? "Archived" : StatusText(campaign.Status), campaign.Version,
            CanWrite && editable && campaign.Status is not (CampaignStatus.Sent or CampaignStatus.Cancelled),
            CanReview && campaign.Status == CampaignStatus.PendingApproval,
            CanWrite && editable && campaign.Status == CampaignStatus.Approved,
            CanWrite && editable && campaign.Status == CampaignStatus.Approved,
            CanWrite && editable && open,
            campaign.IsDeleted,
            CanWrite && editable && campaign.Status is (CampaignStatus.Sent or CampaignStatus.Cancelled));
    }

    private static string StatusText(CampaignStatus status) => status switch
    {
        CampaignStatus.PendingApproval => "Waiting for approval",
        CampaignStatus.Approved => "Approved",
        CampaignStatus.Sent => "Sent",
        CampaignStatus.Cancelled => "Cancelled",
        CampaignStatus.Expired => "Expired",
        _ => "Draft"
    };

    private static CampaignDetail ToDetail(Campaign campaign) => new(
        campaign.Id, campaign.Name, campaign.ParcelId, campaign.Offer,
        campaign.ValidFromUtc, campaign.ValidToUtc, campaign.Channel, campaign.Subject, campaign.Body,
        Deserialize(campaign.AudienceJson), campaign.Status, campaign.ReviewNote,
        campaign.RecipientCount, campaign.Version, Promotions(campaign.PromotionsJson), campaign.IsDeleted);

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

    private static IReadOnlyList<string> Promotions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return NormalizePromotions(JsonSerializer.Deserialize<List<string>>(json));
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
