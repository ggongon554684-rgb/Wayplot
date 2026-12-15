using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.MainTransaction;
internal sealed class LeadRepository(TenantDbContext db) : ILeadRepository
{
    public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) =>
        ApplyScope(db.Leads.Include(l => l.Contact).Include(l => l.Parcel), scope)
            .FirstOrDefaultAsync(l => l.Id == id);

    public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) =>
        ApplyScope(db.Leads.AsNoTracking().Include(l => l.Contact).Include(l => l.Parcel), scope)
            .FirstOrDefaultAsync(l => l.Id == id);

    public async Task<IReadOnlyList<Lead>> ListAsync(
        LeadStage? stage,
        string? search,
        Guid? assignedStaffId = null,
        TenantDataScope? scope = null)
    {
        IQueryable<Lead> query = ApplyScope(db.Leads.AsNoTracking()
            .Include(l => l.Contact)
            .Include(l => l.Parcel), scope);

        if (assignedStaffId is { } staffId)
            query = query.Where(l => l.AssignedStaffId == staffId);

        if (stage is { } selectedStage)
            query = query.Where(l => l.Stage == selectedStage);

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(l => l.Contact.FullName.Contains(term) || l.Parcel.Label.Contains(term));

        return await query
            .OrderByDescending(l => l.LastActivityAtUtc)
            .ThenByDescending(l => l.Id)
            .Take(500)
            .ToListAsync();
    }

    /// <summary>
    /// Open leads for the reminder inbox. Deliberately uncapped and ordered quietest first: the browse
    /// list's newest-500 order would drop the quietest leads, which are the ones the inbox exists to show.
    /// </summary>
    public async Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) =>
        await ApplyScope(db.Leads.AsNoTracking()
                .Include(l => l.Contact)
                .Include(l => l.Parcel)
                .Where(l => l.Stage != LeadStage.Closed && l.Stage != LeadStage.Lost), scope)
            .OrderBy(l => l.LastActivityAtUtc)
            .ThenBy(l => l.Id)
            .ToListAsync();

    public Task<int> CountOpenByStageAsync(LeadStage stage) =>
        db.Leads.CountAsync(lead => lead.Stage == stage
            && lead.Stage != LeadStage.Closed
            && lead.Stage != LeadStage.Lost);

    public async Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
        await ApplyScope(db.Leads.AsNoTracking()
            .Include(l => l.Contact).Include(l => l.Parcel)
            .Where(l => l.ParcelId == parcelId), scope)
            .OrderByDescending(l => l.LastActivityAtUtc)
            .ToListAsync();

    public async Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) =>
        await db.Leads.IgnoreQueryFilters()
            .Where(lead => lead.ParcelId == parcelId)
            .Select(lead => lead.Stage)
            .ToListAsync();

    public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) =>
        db.Leads
            .Where(l => l.ContactId == contactId && l.Stage != LeadStage.Lost)
            .OrderByDescending(l => l.LastActivityAtUtc)
            .FirstOrDefaultAsync();

    public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) =>
        db.Leads.AnyAsync(l => l.ContactId == contactId && l.ParcelId == parcelId && l.Stage != LeadStage.Lost);

    public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) =>
        db.Leads.AnyAsync(l => l.ParcelId == parcelId && l.Id != exceptLeadId && l.Stage == LeadStage.Negotiation);

    public async Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
        await ApplyScope(db.Leads.AsNoTracking()
            .Include(l => l.Contact).Include(l => l.Parcel)
            .Where(l => l.ContactId == contactId), scope)
            .OrderByDescending(l => l.LastActivityAtUtc)
            .ToListAsync();

    public void Add(Lead lead) => db.Leads.Add(lead);

    private static IQueryable<Lead> ApplyScope(IQueryable<Lead> query, TenantDataScope? scope) =>
        scope?.Kind switch
        {
            TenantDataScopeKind.Agent when scope.Value.StaffId is { } staffId =>
                query.Where(lead => lead.AssignedStaffId == staffId),
            TenantDataScopeKind.Branch when scope.Value.BranchId is { } branchId =>
                query.Where(lead => lead.BranchId == branchId),
            _ => query
        };
}
