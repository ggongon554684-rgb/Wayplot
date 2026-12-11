using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Repositories.Admin;
public interface IStaffRepository
{
    Task<Staff?> GetAsync(Guid staffId);
    Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null);
    /// <summary>Active Agent staff, without tracking.</summary>
    Task<IReadOnlyList<Staff>> ListActiveAgentsAsync();
    Task<bool> IsActiveAgentAsync(Guid staffId);
    Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync();
    Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId);
    Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds);
    Task<bool> IsActiveReferralStaffAsync(Guid staffId);
    Task<int> CountActiveTenantAdminsAsync();
}

public interface IBranchRepository
{
    Task<IReadOnlyList<Branch>> ListAsync();
    Task<bool> ExistsAsync(Guid branchId);
}

public interface ISettingRepository
{
    Task<Setting?> GetForDisplayAsync(string key);
    Task<Setting?> GetByKeyAsync(string key);
    void Add(Setting setting);
}
