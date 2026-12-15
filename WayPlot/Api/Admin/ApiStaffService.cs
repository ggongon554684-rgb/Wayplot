using WayPlot.domain.Common;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Entities;

namespace WayPlot.Api.Admin;

/// <summary>
/// IStaffService over WayPlot.api. Sends the same request records the in-process service takes and
/// returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiStaffService(HttpClient http, AuthClient auth) : IStaffService
{
    private const string BaseRoute = "api/v1/staff";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<IReadOnlyList<StaffListItem>>> ListStaffAsync() =>
        call.SendAsync<IReadOnlyList<StaffListItem>>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<IReadOnlyList<BranchListItem>>> ListBranchesAsync() =>
        call.SendAsync<IReadOnlyList<BranchListItem>>(HttpMethod.Get, $"{BaseRoute}/branches");

    public Task<ServiceResult<bool>> DeactivateAsync(Guid staffId, int expectedVersion) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{BaseRoute}/{staffId}/deactivate",
            new StaffVersionRequest(expectedVersion));

    public Task<ServiceResult<bool>> ReactivateAsync(Guid staffId, int expectedVersion) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{BaseRoute}/{staffId}/reactivate",
            new StaffVersionRequest(expectedVersion));

    public Task<ServiceResult<bool>> ChangeBranchAsync(Guid staffId, Guid branchId, int expectedVersion) =>
        call.SendAsync<bool>(
            HttpMethod.Put,
            $"{BaseRoute}/{staffId}/branch",
            new ChangeStaffBranchRequest(branchId, expectedVersion));
}
