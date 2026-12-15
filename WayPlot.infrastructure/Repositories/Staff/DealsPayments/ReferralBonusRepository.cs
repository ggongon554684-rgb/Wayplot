using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DealsPayments;
internal sealed class ReferralBonusRepository(TenantDbContext db) : IReferralBonusRepository
{
    public Task<ReferralBonus?> GetAsync(Guid id) =>
        db.ReferralBonuses.Include(bonus => bonus.Deal).ThenInclude(deal => deal.Payments)
            .FirstOrDefaultAsync(bonus => bonus.Id == id);

    public async Task<IReadOnlyList<ReferralBonus>> ListAsync(Guid? referrerStaffId, Guid? branchId)
    {
        IQueryable<ReferralBonus> query = db.ReferralBonuses.AsNoTracking()
            .Include(bonus => bonus.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(bonus => bonus.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Parcel)
            .Include(bonus => bonus.Deal).ThenInclude(deal => deal.Payments);

        if (referrerStaffId is { } staffId && branchId is { } selectedBranchId)
            query = query.Where(bonus => bonus.ReferrerStaffId == staffId || bonus.Deal.BranchId == selectedBranchId);
        else if (referrerStaffId is { } selectedStaffId)
            query = query.Where(bonus => bonus.ReferrerStaffId == selectedStaffId);
        else if (branchId is { } selectedOnlyBranchId)
            query = query.Where(bonus => bonus.Deal.BranchId == selectedOnlyBranchId);

        return await query
            .OrderByDescending(bonus => bonus.CreatedAtUtc)
            .ThenByDescending(bonus => bonus.Id)
            .Take(500)
            .ToListAsync();
    }

    public Task<bool> ExistsForDealAsync(Guid dealId) =>
        db.ReferralBonuses.AnyAsync(bonus => bonus.DealId == dealId);

    public async Task<IReadOnlyList<ReferralBonus>> ListByDealAsync(Guid dealId) =>
        await db.ReferralBonuses.Where(bonus => bonus.DealId == dealId).ToListAsync();

    public void Add(ReferralBonus bonus) => db.ReferralBonuses.Add(bonus);
}
