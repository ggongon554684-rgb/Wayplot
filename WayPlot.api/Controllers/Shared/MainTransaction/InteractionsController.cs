using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.api.Controllers.Shared.MainTransaction;

/// <summary>
/// Lead interaction endpoints. Deliberately thin: bind the request, call IInteractionService, return
/// the envelope. Role gating on the controller refuses wrong JWT roles; row scope and lead mutation
/// rules stay in InteractionService through TenantAccessPolicy.
/// </summary>
[ApiController]
[Route("api/v1/interactions")]
[Authorize(Roles = TenantRoles)]
public sealed class InteractionsController(IInteractionService interactions) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    private const string MutatorRoles = $"{Roles.TenantAdmin},{Roles.Agent}";

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<InteractionListItem>>> ListAsync(
        [FromQuery] Guid? leadId = null,
        [FromQuery] InteractionType? type = null) =>
        ServiceResultEnvelope<IReadOnlyList<InteractionListItem>>.From(
            await interactions.ListAsync(leadId, type));

    [HttpPost]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<InteractionListItem>> LogAsync(
        [FromBody] LogInteractionRequest request) =>
        ServiceResultEnvelope<InteractionListItem>.From(await interactions.LogAsync(request));

    [HttpGet("contact-channel")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<string>> GetContactChannelAsync(
        [FromQuery] Guid leadId,
        [FromQuery] InteractionChannel channel) =>
        ServiceResultEnvelope<string>.From(await interactions.GetContactChannelAsync(leadId, channel));
}
