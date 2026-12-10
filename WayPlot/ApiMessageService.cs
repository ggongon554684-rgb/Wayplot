using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Campaigns;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot;

/// <summary>
/// IMessageService over WayPlot.api for preparing manual payment-reminder text and recording manual sends.
/// </summary>
public sealed class ApiMessageService(
    HttpClient http,
    AuthClient auth,
    TenantAccessPolicy access,
    ITenantFeatures features) : IMessageService
{
    private const string BaseRoute = "api/v1/actions/payment-reminders";

    private readonly ApiCall call = new(http, auth);

    public RuleResult TextPermission() =>
        !features.Actions
            ? RuleResult.Fail(MessageService.NotInPlanMessage)
            : access.RequireDataMutation("prepare a message");

    public Task<ServiceResult<PaymentReminderText>> PreparePaymentReminderAsync(string? signature) =>
        call.SendAsync<PaymentReminderText>(
            HttpMethod.Post, $"{BaseRoute}/prepare", new ActionSignatureRequest(signature));

    public Task<ServiceResult<bool>> MarkPaymentReminderTextedAsync(string? signature) =>
        call.SendAsync<bool>(
            HttpMethod.Post, $"{BaseRoute}/mark-texted", new ActionSignatureRequest(signature));
}
