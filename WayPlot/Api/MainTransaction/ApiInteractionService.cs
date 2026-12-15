using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.Api.MainTransaction;

/// <summary>IInteractionService over WayPlot.api through <see cref="ApiCall"/>.</summary>
public sealed class ApiInteractionService(HttpClient http, AuthClient auth) : IInteractionService
{
    private const string BaseRoute = "api/v1/interactions";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<InteractionListItem>> LogAsync(LogInteractionRequest request) =>
        call.SendAsync<InteractionListItem>(HttpMethod.Post, BaseRoute, request);

    public Task<ServiceResult<string>> GetContactChannelAsync(Guid leadId, InteractionChannel channel) =>
        call.SendAsync<string>(
            HttpMethod.Get,
            $"{BaseRoute}/contact-channel?leadId={leadId}&channel={Uri.EscapeDataString(channel.ToString())}");

    public Task<ServiceResult<IReadOnlyList<InteractionListItem>>> ListAsync(
        Guid? leadId, InteractionType? type)
    {
        var query = new List<string>();
        if (leadId is { } selectedLeadId)
            query.Add($"leadId={selectedLeadId}");
        if (type is { } selectedType)
            query.Add($"type={Uri.EscapeDataString(selectedType.ToString())}");
        var route = query.Count == 0 ? BaseRoute : $"{BaseRoute}?{string.Join("&", query)}";
        return call.SendAsync<IReadOnlyList<InteractionListItem>>(HttpMethod.Get, route);
    }
}
