using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DealsPayments;
internal sealed class LandownerPayoutRepository(TenantDbContext db) : ILandownerPayoutRepository
{
    public async Task<IReadOnlyList<LandownerPayout>> ListByDealAsync(Guid dealId) =>
        await db.LandownerPayouts.AsNoTracking()
            .Where(payout => payout.DealId == dealId)
            .OrderByDescending(payout => payout.PaidAtUtc)
            .ThenByDescending(payout => payout.Id)
            .ToListAsync();

    public void Add(LandownerPayout payout) => db.LandownerPayouts.Add(payout);
}
