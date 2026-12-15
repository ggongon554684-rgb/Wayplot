using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Repositories.Staff.Admin;
public interface IStaffRepository
{
    Task<global::WayPlot.domain.Entities.Staff?> GetAsync(Guid staffId);
    Task<IReadOnlyList<global::WayPlot.domain.Entities.Staff>> ListAsync(TenantDataScope? scope = null);
    /// <summary>Active Agent staff, without tracking.</summary>
    Task<IReadOnlyList<global::WayPlot.domain.Entities.Staff>> ListActiveAgentsAsync();
    Task<bool> IsActiveAgentAsync(Guid staffId);
    Task<IReadOnlyList<global::WayPlot.domain.Entities.Staff>> ListActiveReferralStaffAsync();
    Task<IReadOnlyList<global::WayPlot.domain.Entities.Staff>> ListActiveBranchManagersAsync(Guid branchId);
    Task<IReadOnlyList<global::WayPlot.domain.Entities.Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds);
    Task<bool> IsActiveReferralStaffAsync(Guid staffId);
    Task<int> CountActiveTenantAdminsAsync();
}

public interface IBranchRepository
{
    Task<Branch?> GetAsync(Guid branchId);
    Task<IReadOnlyList<Branch>> ListAsync();
    Task<bool> ExistsAsync(Guid branchId);
    Task<bool> NameExistsAsync(string name, Guid? exceptBranchId = null);
    void Add(Branch branch);
    Task<BranchCommissionSplit?> GetSplitAsync(Guid branchId);
    Task<IReadOnlyList<BranchCommissionSplit>> ListSplitsAsync();
    void AddSplit(BranchCommissionSplit split);
}

public interface ISettingRepository
{
    Task<Setting?> GetForDisplayAsync(string key);
    Task<Setting?> GetByKeyAsync(string key);
    void Add(Setting setting);
}

public interface IActionDismissalRepository
{
    Task<IReadOnlyList<ActionDismissalRecord>> ListForStaffAsync(Guid staffId);
    Task<IReadOnlyList<ActionDismissalRecord>> ListAllAsync();
    Task<ActionDismissalRecord?> GetAsync(Guid staffId, string signature);
    void Add(ActionDismissalRecord record);
    void Remove(ActionDismissalRecord record);
}
