using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Admin;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Admin;
internal sealed class StaffRepository(TenantDbContext db) : IStaffRepository
{
    public Task<Staff?> GetAsync(Guid staffId) =>
        db.Staffs.FirstOrDefaultAsync(staff => staff.Id == staffId);

    public async Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null)
    {
        var query = db.Staffs.AsNoTracking();
        if (scope?.Kind == TenantDataScopeKind.Branch && scope.Value.BranchId is { } branchId)
            query = query.Where(staff => staff.BranchId == branchId);
        else if (scope?.Kind == TenantDataScopeKind.Agent)
            return Array.Empty<Staff>();
        return await query.OrderBy(staff => staff.FullName).ToListAsync();
    }

    public async Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() =>
        await db.Staffs.AsNoTracking()
            .Where(staff => staff.IsActive && staff.Role == Roles.Agent)
            .OrderBy(staff => staff.FullName)
            .ToListAsync();

    public Task<bool> IsActiveAgentAsync(Guid staffId) =>
        db.Staffs.AnyAsync(staff => staff.Id == staffId && staff.IsActive && staff.Role == Roles.Agent);

    public async Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() =>
        await db.Staffs.AsNoTracking()
            .Where(staff => staff.IsActive
                && (staff.Role == Roles.Agent || staff.Role == Roles.BranchManager || staff.Role == Roles.TenantAdmin))
            .OrderBy(staff => staff.FullName)
            .Take(500)
            .ToListAsync();

    public async Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) =>
        await db.Staffs.AsNoTracking()
            .Where(staff => staff.IsActive && staff.Role == Roles.BranchManager && staff.BranchId == branchId)
            .OrderBy(staff => staff.FullName)
            .ToListAsync();

    public async Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds)
    {
        if (staffIds.Count == 0) return Array.Empty<Staff>();
        return await db.Staffs.AsNoTracking()
            .Where(staff => staffIds.Contains(staff.Id))
            .ToListAsync();
    }

    public Task<bool> IsActiveReferralStaffAsync(Guid staffId) =>
        db.Staffs.AnyAsync(staff => staff.Id == staffId && staff.IsActive
            && (staff.Role == Roles.Agent || staff.Role == Roles.BranchManager || staff.Role == Roles.TenantAdmin));

    public Task<int> CountActiveTenantAdminsAsync() =>
        db.Staffs.CountAsync(staff => staff.IsActive && staff.Role == Roles.TenantAdmin);
}
