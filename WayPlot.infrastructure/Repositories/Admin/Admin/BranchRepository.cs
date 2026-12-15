using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Admin.Admin;

internal sealed class BranchRepository(TenantDbContext db) : IBranchRepository
{
    public Task<Branch?> GetAsync(Guid branchId) =>
        db.Branches.FirstOrDefaultAsync(branch => branch.Id == branchId);

    public async Task<IReadOnlyList<Branch>> ListAsync() =>
        await db.Branches.AsNoTracking().OrderBy(branch => branch.Name).ToListAsync();

    public Task<bool> ExistsAsync(Guid branchId) =>
        db.Branches.AnyAsync(branch => branch.Id == branchId);

    public Task<bool> NameExistsAsync(string name, Guid? exceptBranchId = null)
    {
        var normalized = name.Trim();
        return db.Branches.AnyAsync(branch =>
            branch.Name == normalized
            && (exceptBranchId == null || branch.Id != exceptBranchId.Value));
    }

    public void Add(Branch branch) => db.Branches.Add(branch);

    public Task<BranchCommissionSplit?> GetSplitAsync(Guid branchId) =>
        db.BranchCommissionSplits.FirstOrDefaultAsync(split => split.BranchId == branchId);

    public async Task<IReadOnlyList<BranchCommissionSplit>> ListSplitsAsync() =>
        await db.BranchCommissionSplits.AsNoTracking().ToListAsync();

    public void AddSplit(BranchCommissionSplit split) => db.BranchCommissionSplits.Add(split);
}
