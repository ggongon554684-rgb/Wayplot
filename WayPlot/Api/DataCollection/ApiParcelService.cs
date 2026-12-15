using WayPlot.domain.Common;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.DataCollection;

namespace WayPlot.Api.DataCollection;

/// <summary>
/// IParcelService over WayPlot.api. It sends the same request records the in-process service takes and
/// returns the same ServiceResult, so the presenter cannot tell the difference; the transport itself,
/// its messages and its status mapping live in <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiParcelService(HttpClient http, AuthClient auth) : IParcelService, IParcelAdminService
{
    private const string BaseRoute = "api/v1/parcels";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<OwnerDto>> CreateOwnerAsync(CreateOwnerRequest request) =>
        call.SendAsync<OwnerDto>(HttpMethod.Post, $"{BaseRoute}/owners", request);

    public Task<ServiceResult<OwnerDto>> UpdateOwnerAsync(UpdateOwnerRequest request) =>
        call.SendAsync<OwnerDto>(HttpMethod.Put, $"{BaseRoute}/owners/{request.OwnerId}", request);

    public Task<ServiceResult<bool>> ArchiveOwnerAsync(Guid ownerId) =>
        call.SendAsync<bool>(HttpMethod.Delete, $"{BaseRoute}/owners/{ownerId}");

    public Task<ServiceResult<IReadOnlyList<OwnerDto>>> ListOwnersAsync() =>
        call.SendAsync<IReadOnlyList<OwnerDto>>(HttpMethod.Get, $"{BaseRoute}/owners");

    public Task<ServiceResult<IReadOnlyList<ParcelAgentOption>>> ListActiveAgentsAsync() =>
        call.SendAsync<IReadOnlyList<ParcelAgentOption>>(HttpMethod.Get, $"{BaseRoute}/agents");

    public Task<ServiceResult<ParcelDto>> CreateAsync(CreateParcelRequest request) =>
        call.SendAsync<ParcelDto>(HttpMethod.Post, BaseRoute, request);

    public Task<ServiceResult<ParcelDto>> UpdateAsync(UpdateParcelRequest request) =>
        call.SendAsync<ParcelDto>(HttpMethod.Put, $"{BaseRoute}/{request.ParcelId}", request);

    public Task<ServiceResult<ParcelDto>> ChangePriceAsync(ChangeParcelPriceRequest request) =>
        call.SendAsync<ParcelDto>(HttpMethod.Patch, $"{BaseRoute}/{request.ParcelId}/price", request);

    public Task<ServiceResult<ParcelDto>> ReassignAsync(ReassignParcelRequest request) =>
        call.SendAsync<ParcelDto>(HttpMethod.Post, $"{BaseRoute}/{request.ParcelId}/reassign", request);

    public Task<ServiceResult<bool>> ArchiveAsync(Guid parcelId) =>
        call.SendAsync<bool>(HttpMethod.Delete, $"{BaseRoute}/{parcelId}");

    public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ListAsync() =>
        call.SendAsync<IReadOnlyList<ParcelDto>>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<IReadOnlyList<ParcelFilterOption>>> ListFilterOptionsAsync() =>
        call.SendAsync<IReadOnlyList<ParcelFilterOption>>(HttpMethod.Get, $"{BaseRoute}/filter-options");

    public Task<ServiceResult<ParcelDto>> GetAsync(Guid id) =>
        call.SendAsync<ParcelDto>(HttpMethod.Get, $"{BaseRoute}/{id}");
}
