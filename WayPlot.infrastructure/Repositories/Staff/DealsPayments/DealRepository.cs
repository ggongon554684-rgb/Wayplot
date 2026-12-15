using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DealsPayments;
internal sealed class DealRepository(TenantDbContext db) : IDealRepository
{
    public Task<Deal?> GetAsync(Guid id) =>
        db.Deals
            .Include(d => d.Lead).ThenInclude(l => l.Contact).ThenInclude(c => c.Referral).ThenInclude(r => r!.ExternalReferrer)
            .Include(d => d.Lead).ThenInclude(l => l.Parcel)
            .Include(d => d.Contact).ThenInclude(c => c.Referral).ThenInclude(r => r!.ExternalReferrer)
            .Include(d => d.Parcel).ThenInclude(parcel => parcel.Owner)
            .Include(d => d.Payments)
            .FirstOrDefaultAsync(d => d.Id == id);

    public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) =>
        db.Deals.AsNoTracking()
            .Where(deal => deal.Id == id)
            .Select(deal => new DealDocumentAccess(deal.AgentStaffId, deal.BranchId))
            .FirstOrDefaultAsync();

    public Task<Deal?> GetForDocumentMutationAsync(Guid id) =>
        db.Deals.FirstOrDefaultAsync(deal => deal.Id == id);

    public async Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId)
    {
        IQueryable<Deal> query = db.Deals.AsNoTracking()
            .Include(d => d.Lead).ThenInclude(l => l.Contact)
            .Include(d => d.Lead).ThenInclude(l => l.Parcel)
            .Include(d => d.Payments);

        if (agentStaffId is { } staffId)
            query = query.Where(d => d.AgentStaffId == staffId);
        if (branchId is { } selectedBranchId)
            query = query.Where(d => d.BranchId == selectedBranchId);

        return await query
            .OrderByDescending(d => d.CreatedAtUtc)
            .ThenByDescending(d => d.Id)
            .Take(500)
            .ToListAsync();
    }

    /// <summary>
    /// Confirmed live deals for the reminder inbox. Deliberately uncapped and ordered oldest first: the
    /// browse list's newest-500 order would drop the oldest unpaid deals, whose balances matter most.
    /// </summary>
    public async Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope)
    {
        IQueryable<Deal> query = db.Deals.AsNoTracking()
            .Include(d => d.Lead).ThenInclude(l => l.Contact)
            .Include(d => d.Lead).ThenInclude(l => l.Parcel)
            .Include(d => d.Payments)
            .Where(d => d.IsActive
                && d.ConfirmedAtUtc != null
                && (d.Status == DealStatus.Current || d.Status == DealStatus.Overdue));

        if (scope.Kind == TenantDataScopeKind.Agent && scope.StaffId is { } staffId)
            query = query.Where(d => d.AgentStaffId == staffId);
        else if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } branchId)
            query = query.Where(d => d.BranchId == branchId);

        return await query
            .OrderBy(d => d.CreatedAtUtc)
            .ThenBy(d => d.Id)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() =>
        await db.Deals.AsNoTracking()
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Contact).ThenInclude(c => c.Referral).ThenInclude(r => r!.ExternalReferrer)
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Parcel)
            .Include(deal => deal.Contact).ThenInclude(c => c.Referral).ThenInclude(r => r!.ExternalReferrer)
            .Where(deal => deal.Status == DealStatus.FullyPaid
                && deal.ConfirmedAtUtc != null
                && !db.Commissions.Any(commission => commission.DealId == deal.Id))
            .OrderBy(deal => deal.ConfirmedAtUtc)
            .Take(500)
            .ToListAsync();

    public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) =>
        db.Deals.AnyAsync(d => d.ParcelId == parcelId && d.IsActive);

    public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) =>
        db.Deals
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Parcel)
            .Include(deal => deal.Payments)
            .FirstOrDefaultAsync(deal => deal.ParcelId == parcelId && deal.IsActive);

    public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) =>
        db.Deals.AnyAsync(deal => deal.ContactId == contactId && deal.Id != exceptDealId
            && (deal.Status == DealStatus.Current
                || deal.Status == DealStatus.Overdue
                || deal.Status == DealStatus.FullyPaid));

    public async Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) =>
        await db.Deals.IgnoreQueryFilters()
            .Where(deal => deal.ParcelId == parcelId)
            .Select(deal => deal.Status)
            .ToListAsync();

    public async Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() =>
        await db.Deals.AsNoTracking()
            .Where(deal => deal.Status == DealStatus.FullyPaid)
            .Select(deal => deal.ParcelId)
            .Distinct()
            .ToListAsync();

    public async Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) =>
        await db.Deals.AsNoTracking()
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Parcel)
            .Include(deal => deal.Payments)
            .Include(deal => deal.Parcel)
            .Where(deal => deal.LeadId == leadId)
            .OrderByDescending(deal => deal.CreatedAtUtc)
            .ToListAsync();

    public async Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null)
    {
        IQueryable<Deal> query = db.Deals.AsNoTracking()
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Parcel)
            .Include(deal => deal.Payments)
            .Include(deal => deal.Parcel)
            .Where(deal => deal.ContactId == contactId);

        if (scope?.Kind == TenantDataScopeKind.Agent && scope.Value.StaffId is { } staffId)
            query = query.Where(deal => deal.AgentStaffId == staffId);
        else if (scope?.Kind == TenantDataScopeKind.Branch && scope.Value.BranchId is { } branchId)
            query = query.Where(deal => deal.BranchId == branchId);

        return await query
            .OrderByDescending(deal => deal.ConfirmedAtUtc ?? deal.CreatedAtUtc)
            .ThenByDescending(deal => deal.Id)
            .ToListAsync();
    }

    public void Add(Deal deal) => db.Deals.Add(deal);

    public void Touch(Deal deal) =>
        db.Entry(deal).Property(item => item.Version).IsModified = true;
}
