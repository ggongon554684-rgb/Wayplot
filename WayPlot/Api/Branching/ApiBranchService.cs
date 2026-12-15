using WayPlot.Api.Auth;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Admin.Admin;

namespace WayPlot.Api.Branching;

/// <summary>
/// IBranchService over WayPlot.api through <see cref="ApiCall"/>. Keeps UI availability hints in
/// sync with <see cref="BranchService"/> while the API enforces role, tier, and version checks.
/// </summary>
public sealed class ApiBranchService(
    HttpClient http,
    AuthClient auth,
    ICurrentUser user,
    TenantAccessPolicy access,
    ITenantFeatures features) : IBranchService
{
    private const string BaseRoute = "api/v1/branches";

    private readonly ApiCall call = new(http, auth);

    public bool CanManageBranches => features.Branching && access.IsTenantAdmin && access.CanMutateData && !user.ReadOnly;

    public string? ManageUnavailableReason =>
        !features.Branching ? BranchService.TierCOnlyMessage
        : user.Role == Roles.BranchManager ? BranchService.OwnerOnlyMessage
        : user.Role != Roles.TenantAdmin ? BranchService.OwnerOnlyMessage
        : user.ReadOnly && !user.IsSystemOperation ? TenantAccessPolicy.ReadOnlyWorkspaceMessage
        : null;

    public Task<ServiceResult<IReadOnlyList<BranchSummaryItem>>> ListAsync() =>
        call.SendAsync<IReadOnlyList<BranchSummaryItem>>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<BranchDetailDto>> GetDetailAsync(Guid branchId) =>
        call.SendAsync<BranchDetailDto>(HttpMethod.Get, $"{BaseRoute}/{branchId}");

    public Task<ServiceResult<BranchSummaryItem>> CreateAsync(CreateBranchRequest request) =>
        call.SendAsync<BranchSummaryItem>(HttpMethod.Post, BaseRoute, request);

    public Task<ServiceResult<BranchSummaryItem>> RenameAsync(Guid branchId, RenameBranchRequest request) =>
        call.SendAsync<BranchSummaryItem>(HttpMethod.Put, $"{BaseRoute}/{branchId}", request);

    public Task<ServiceResult<bool>> DeactivateAsync(Guid branchId, DeactivateBranchRequest request) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{branchId}/deactivate", request);

    public Task<ServiceResult<BranchSummaryItem>> SaveSplitAsync(Guid branchId, SaveBranchSplitRequest request) =>
        call.SendAsync<BranchSummaryItem>(HttpMethod.Put, $"{BaseRoute}/{branchId}/split", request);

    public Task<ServiceResult<bool>> TransferParcelBranchAsync(
        Guid sourceBranchId, TransferParcelBranchRequest request) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{sourceBranchId}/transfer-parcel", request);
}
