using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.MainTransaction;
internal sealed class InteractionRepository(TenantDbContext db) : IInteractionRepository
{
    public async Task<IReadOnlyList<Interaction>> ListAsync(
        Guid? leadId,
        InteractionType? type,
        TenantDataScope? scope = null)
    {
        IQueryable<Interaction> query = ApplyScope(db.Interactions.AsNoTracking()
            .Include(i => i.Lead).ThenInclude(l => l.Contact)
            .Include(i => i.Lead).ThenInclude(l => l.Parcel), scope);

        if (leadId is { } selectedLeadId)
            query = query.Where(i => i.LeadId == selectedLeadId);
        if (type is { } selectedType)
            query = query.Where(i => i.Type == selectedType);

        return await query
            .OrderByDescending(i => i.OccurredAtUtc)
            .ThenByDescending(i => i.Id)
            .Take(500)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Interaction>> ListByLeadAsync(Guid leadId, TenantDataScope? scope = null) =>
        await ApplyScope(db.Interactions.AsNoTracking()
            .Include(i => i.Lead).ThenInclude(l => l.Contact)
            .Include(i => i.Lead).ThenInclude(l => l.Parcel)
            .Where(i => i.LeadId == leadId), scope)
            .OrderByDescending(i => i.OccurredAtUtc)
            .ThenByDescending(i => i.Id)
            .ToListAsync();

    public void Add(Interaction interaction) => db.Interactions.Add(interaction);

    private static IQueryable<Interaction> ApplyScope(IQueryable<Interaction> query, TenantDataScope? scope) =>
        scope?.Kind switch
        {
            TenantDataScopeKind.Agent when scope.Value.StaffId is { } staffId =>
                query.Where(interaction => interaction.Lead.AssignedStaffId == staffId),
            TenantDataScopeKind.Branch when scope.Value.BranchId is { } branchId =>
                query.Where(interaction => interaction.Lead.BranchId == branchId),
            _ => query
        };
}
