using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.Admin;

namespace WayPlot.domain.Services.Staff.Admin;

/// <summary>
/// Contract for listing staff and branches and administering staff account state and branch assignments.
/// Implemented by <see cref="StaffService"/> in-process and by ApiStaffService over WayPlot.api.
/// </summary>
public interface IStaffService
{
    Task<ServiceResult<IReadOnlyList<StaffListItem>>> ListStaffAsync();
    Task<ServiceResult<IReadOnlyList<BranchListItem>>> ListBranchesAsync();
    Task<ServiceResult<bool>> DeactivateAsync(Guid staffId, int expectedVersion);
    Task<ServiceResult<bool>> ReactivateAsync(Guid staffId, int expectedVersion);
    Task<ServiceResult<bool>> ChangeBranchAsync(Guid staffId, Guid branchId, int expectedVersion);
}
