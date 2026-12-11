using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Admin;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Admin;
internal sealed class BranchRepository(TenantDbContext db) : IBranchRepository
{
    public async Task<IReadOnlyList<Branch>> ListAsync() =>
        await db.Branches.AsNoTracking().OrderBy(branch => branch.Name).ToListAsync();

    public Task<bool> ExistsAsync(Guid branchId) =>
        db.Branches.AnyAsync(branch => branch.Id == branchId);
}
