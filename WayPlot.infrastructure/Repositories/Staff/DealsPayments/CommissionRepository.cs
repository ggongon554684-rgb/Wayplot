using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DealsPayments;
internal sealed class CommissionRepository(TenantDbContext db) : ICommissionRepository
{
    public Task<Commission?> GetAsync(Guid id) =>
        db.Commissions
            .Include(commission => commission.RecipientStaff)
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Payments)
            .FirstOrDefaultAsync(commission => commission.Id == id);

    public async Task<IReadOnlyList<Commission>> ListAsync(
        Guid? recipientStaffId, Guid? branchId, bool includeCompanyShares)
    {
        IQueryable<Commission> query = db.Commissions.AsNoTracking()
            .Include(commission => commission.RecipientStaff)
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Parcel)
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Payments);

        if (recipientStaffId is { } staffId && branchId is { } selectedBranchId)
            query = query.Where(commission => commission.RecipientStaffId == staffId
                || commission.Deal.BranchId == selectedBranchId);
        else if (recipientStaffId is { } selectedStaffId)
            query = query.Where(commission => commission.RecipientStaffId == selectedStaffId);
        else if (branchId is { } selectedOnlyBranchId)
            query = query.Where(commission => commission.Deal.BranchId == selectedOnlyBranchId);

        if (!includeCompanyShares)
            query = query.Where(commission => commission.RecipientKind != CommissionRecipientKind.Company);

        return await query
            .OrderByDescending(commission => commission.CreatedAtUtc)
            .ThenByDescending(commission => commission.Id)
            .Take(500)
            .ToListAsync();
    }

    public Task<bool> ExistsForDealAsync(Guid dealId) =>
        db.Commissions.AnyAsync(commission => commission.DealId == dealId);

    public async Task<IReadOnlyList<Commission>> ListByDealAsync(Guid dealId) =>
        await db.Commissions.Where(commission => commission.DealId == dealId).ToListAsync();

    public void Add(Commission commission) => db.Commissions.Add(commission);
}
