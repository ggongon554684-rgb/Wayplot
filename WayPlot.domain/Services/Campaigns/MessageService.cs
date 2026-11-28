using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Actions;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot.domain.Services.Campaigns;

/// <summary>
/// Payment reminder text. The app prepares the words and records that a person sent them; it never
/// sends anything itself. The reminder stays in the inbox until it is dismissed on its own.
/// </summary>
public sealed class MessageService(
    ITenantUnitOfWorkFactory uowFactory,
    ActionInboxService inbox,
    TenantAccessPolicy access,
    ICurrentUser user,
    IClock clock,
    ITenantFeatures features)
{
    public const string NotInPlanMessage = "Actions are not included in your plan.";
    public const string NoConsentMessage =
        "This customer has not consented to text messages, so no reminder can be prepared.";
    private const string MissingMessage =
        "That reminder is no longer in your inbox. Refresh and try again.";

    /// <summary>The same rule the screen mutes its buttons with, so both say the same thing.</summary>
    public RuleResult TextPermission() =>
        !features.Actions ? RuleResult.Fail(NotInPlanMessage) : access.RequireDataMutation("prepare a message");

    /// <summary>
    /// The words to copy for one payment reminder. Agents may only prepare their own deals, and consent
    /// for SMS is required before any text exists.
    /// </summary>
    public async Task<ServiceResult<PaymentReminderText>> PreparePaymentReminderAsync(string? signature)
    {
        var loaded = await ReminderAsync(signature);
        if (!loaded.Ok)
            return ServiceResult<PaymentReminderText>.Fail(loaded.Message);

        var (item, contact) = loaded.Value;

        var address = ConsentAddress(contact);
        if (address is null)
            return ServiceResult<PaymentReminderText>.Fail(NoConsentMessage);

        var firstName = contact.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        var text = string.Format(
            CultureInfo.InvariantCulture,
            "Hi {0}, this is a reminder about {1}: {2} Please let us know once it is settled. Thank you.",
            firstName, item.ParcelLabel, item.Detail);

        return ServiceResult<PaymentReminderText>.Success(
            new PaymentReminderText(item.DealId ?? Guid.Empty, contact.Id, address, text),
            "The reminder text is ready to copy.");
    }

    /// <summary>
    /// Records that a person texted the reminder. One log row, status Sent, and the reminder is left
    /// alone: this does not dismiss it.
    /// </summary>
    public async Task<ServiceResult<bool>> MarkPaymentReminderTextedAsync(string? signature)
    {
        var loaded = await ReminderAsync(signature);
        if (!loaded.Ok)
            return ServiceResult<bool>.Fail(loaded.Message);

        var (item, contact) = loaded.Value;

        var address = ConsentAddress(contact);
        if (address is null)
            return ServiceResult<bool>.Fail(NoConsentMessage);

        if (access.CurrentStaffId is null)
            return ServiceResult<bool>.Fail(
                "Cannot record the message: your staff account could not be identified. Sign in again.");

        try
        {
            await using var uow = uowFactory.Create();
            uow.MessageLogs.Add(new MessageLog
            {
                Kind = MessageKind.PaymentReminder,
                CampaignId = null,
                ContactId = contact.Id,
                DealId = item.DealId,
                Channel = CampaignChannel.Sms,
                Address = address,
                Status = MessageLogStatus.Sent,
                QueuedAtUtc = clock.UtcNow,
                SentAtUtc = clock.UtcNow,
                SentVia = "manual",
                CreatedAtUtc = clock.UtcNow,
                CreatedBy = user.UserName,
                UpdatedAtUtc = clock.UtcNow,
                UpdatedBy = user.UserName
            });
            await uow.SaveAsync();

            return ServiceResult<bool>.Success(true, "Recorded that you texted this reminder.");
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail("The message could not be recorded. Try again.");
        }
    }

    private async Task<ServiceResult<(ActionItem Item, Contact Contact)>> ReminderAsync(string? signature)
    {
        var permission = TextPermission();
        if (!permission.Ok)
            return ServiceResult<(ActionItem, Contact)>.Fail(permission.Message);

        if (string.IsNullOrWhiteSpace(signature))
            return ServiceResult<(ActionItem, Contact)>.Fail("Select a reminder first.");

        var loaded = await inbox.LoadAsync();
        if (!loaded.Ok || loaded.Value is null)
            return ServiceResult<(ActionItem, Contact)>.Fail(loaded.Message);

        var item = loaded.Value.Items.FirstOrDefault(candidate =>
            candidate.Signature == signature
            && candidate.Kind is ActionKind.PaymentDueSoon or ActionKind.PaymentOverdue
            && candidate.ContactId is not null);
        if (item is null)
            return ServiceResult<(ActionItem, Contact)>.Fail(MissingMessage);

        var scope = access.GetDataReadScope("contact messages");
        if (!scope.Ok)
            return ServiceResult<(ActionItem, Contact)>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var contact = await uow.Contacts.GetAsync(item.ContactId!.Value, scope.Value);
            return contact is null
                ? ServiceResult<(ActionItem, Contact)>.Fail(MissingMessage)
                : ServiceResult<(ActionItem, Contact)>.Success((item, contact));
        }
        catch (Exception)
        {
            return ServiceResult<(ActionItem, Contact)>.Fail(
                "The reminder could not be loaded. Check the database connection and try again.");
        }
    }

    private static string? ConsentAddress(Contact contact) =>
        contact.ConsentSms && !string.IsNullOrWhiteSpace(contact.Phone) ? contact.Phone.Trim() : null;
}
