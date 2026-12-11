using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.MainTransaction;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.MainTransaction;
internal sealed class StageHistoryRepository(TenantDbContext db) : IStageHistoryRepository
{
    public async Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
        await db.StageHistories.AsNoTracking()
            .Where(h => h.LeadId == leadId)
            .OrderBy(h => h.ChangedAtUtc)
            .ThenBy(h => h.Id)
            .ToListAsync();

    public void Add(StageHistory history) => db.StageHistories.Add(history);
}
