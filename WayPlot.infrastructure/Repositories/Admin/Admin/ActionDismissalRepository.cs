using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Admin.Admin;

internal sealed class ActionDismissalRepository(TenantDbContext db) : IActionDismissalRepository
{
    public async Task<IReadOnlyList<ActionDismissalRecord>> ListForStaffAsync(Guid staffId) =>
        await db.ActionDismissals
            .Where(d => d.StaffId == staffId)
            .OrderByDescending(d => d.DismissedAtUtc)
            .ThenByDescending(d => d.Id)
            .ToListAsync();

    public async Task<IReadOnlyList<ActionDismissalRecord>> ListAllAsync() =>
        await db.ActionDismissals.AsNoTracking()
            .OrderByDescending(d => d.DismissedAtUtc)
            .ToListAsync();

    public Task<ActionDismissalRecord?> GetAsync(Guid staffId, string signature) =>
        db.ActionDismissals.FirstOrDefaultAsync(d => d.StaffId == staffId && d.Signature == signature);

    public void Add(ActionDismissalRecord record) => db.ActionDismissals.Add(record);

    public void Remove(ActionDismissalRecord record) => db.ActionDismissals.Remove(record);
}
