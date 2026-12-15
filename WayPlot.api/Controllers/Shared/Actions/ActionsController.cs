using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Actions;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;

namespace WayPlot.api.Controllers.Shared.Actions;

/// <summary>
/// Tier B Actions inbox, reminder rules, and manual payment-reminder hand-off endpoints. Deliberately
/// thin: bind the request, call the domain service, return the envelope. Role gating refuses wrong
/// JWT roles; tier, consent, scope, and rule range checks stay in the domain services.
/// </summary>
[ApiController]
[Route("api/v1/actions")]
[Authorize(Roles = TenantRoles)]
public sealed class ActionsController(
    IActionInboxService inbox,
    IActionRulesService rules,
    IMessageService messages) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    private const string MutatorRoles = $"{Roles.TenantAdmin},{Roles.Agent}";

    [HttpGet("inbox")]
    public async Task<ServiceResultEnvelope<WayPlot.domain.Services.Staff.Actions.ActionInbox>> LoadInboxAsync() =>
        ServiceResultEnvelope<WayPlot.domain.Services.Staff.Actions.ActionInbox>.From(await inbox.LoadAsync());

    [HttpPost("inbox/dismiss")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> DismissAsync(
        [FromBody] ActionSignatureRequest request) =>
        ServiceResultEnvelope<bool>.From(await inbox.DismissAsync(request.Signature));

    [HttpPost("inbox/restore")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> RestoreAsync(
        [FromBody] ActionSignatureRequest request) =>
        ServiceResultEnvelope<bool>.From(await inbox.RestoreAsync(request.Signature ?? string.Empty));

    [HttpGet("rules")]
    public async Task<ServiceResultEnvelope<ActionRulesSnapshot>> GetRulesAsync() =>
        ServiceResultEnvelope<ActionRulesSnapshot>.From(await rules.GetAsync());

    [HttpPut("rules")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<ActionRulesSnapshot>> SaveRulesAsync(
        [FromBody] ActionRulesRequest request) =>
        ServiceResultEnvelope<ActionRulesSnapshot>.From(await rules.SaveAsync(request));

    [HttpPost("payment-reminders/prepare")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<PaymentReminderText>> PreparePaymentReminderAsync(
        [FromBody] ActionSignatureRequest request) =>
        ServiceResultEnvelope<PaymentReminderText>.From(
            await messages.PreparePaymentReminderAsync(request.Signature));

    [HttpPost("payment-reminders/mark-texted")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<bool>> MarkPaymentReminderTextedAsync(
        [FromBody] ActionSignatureRequest request) =>
        ServiceResultEnvelope<bool>.From(
            await messages.MarkPaymentReminderTextedAsync(request.Signature));
}
