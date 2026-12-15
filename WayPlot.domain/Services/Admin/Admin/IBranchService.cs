using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Admin.Admin;

namespace WayPlot.domain.Services.Admin.Admin;

public interface IBranchService
{
    bool CanManageBranches { get; }
    string? ManageUnavailableReason { get; }
    Task<ServiceResult<IReadOnlyList<BranchSummaryItem>>> ListAsync();
    Task<ServiceResult<BranchDetailDto>> GetDetailAsync(Guid branchId);
    Task<ServiceResult<BranchSummaryItem>> CreateAsync(CreateBranchRequest request);
    Task<ServiceResult<BranchSummaryItem>> RenameAsync(Guid branchId, RenameBranchRequest request);
    Task<ServiceResult<bool>> DeactivateAsync(Guid branchId, DeactivateBranchRequest request);
    Task<ServiceResult<BranchSummaryItem>> SaveSplitAsync(Guid branchId, SaveBranchSplitRequest request);
    Task<ServiceResult<bool>> TransferParcelBranchAsync(Guid sourceBranchId, TransferParcelBranchRequest request);
}
