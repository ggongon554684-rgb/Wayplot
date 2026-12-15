using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DataCollection;
internal sealed class ParcelRepository(TenantDbContext db) : IParcelRepository
{
    public Task<Parcel?> GetAsync(Guid id) =>
        db.Parcels
            .Include(p => p.Owner)
            .Include(p => p.ParcelUtilities).ThenInclude(pu => pu.Utility)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<Parcel>> ListAsync() =>
        await db.Parcels.AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.ParcelUtilities).ThenInclude(pu => pu.Utility)
            .OrderBy(p => p.Label)
            .ToListAsync();

    public async Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope) =>
        await ApplyParcelScope(
                db.Parcels.AsNoTracking()
                    .Include(parcel => parcel.Owner)
                    .Include(parcel => parcel.ParcelUtilities).ThenInclude(pu => pu.Utility),
                scope)
            .OrderBy(parcel => parcel.Label)
            .ToListAsync();

    public async Task<IReadOnlyList<ParcelFilterOption>> ListFilterOptionsAsync() =>
        await db.Parcels.AsNoTracking()
            .OrderBy(parcel => parcel.Label)
            .Select(parcel => new ParcelFilterOption(parcel.Id, parcel.Label))
            .ToListAsync();

    public async Task<IReadOnlyList<ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope) =>
        await ApplyParcelScope(db.Parcels.AsNoTracking(), scope)
            .Select(parcel => new ParcelAssignmentInfo(parcel.AssignedStaffId, parcel.Status))
            .ToListAsync();

    public async Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope) =>
        await ApplyParcelScope(db.Parcels.AsNoTracking(), scope)
            .Select(parcel => parcel.OwnerId)
            .ToListAsync();

    public Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null)
    {
        var normalizedLabel = label.Trim().ToUpper();
        var query = db.Parcels.IgnoreQueryFilters()
            .Where(parcel => parcel.Label.Trim().ToUpper() == normalizedLabel);
        if (exceptParcelId is { } parcelId)
            query = query.Where(parcel => parcel.Id != parcelId);
        return query.AnyAsync();
    }

    public Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId) =>
        db.Parcels.AnyAsync(parcel => parcel.OwnerId == ownerId);

    public void Add(Parcel parcel) => db.Parcels.Add(parcel);

    public void Touch(Parcel parcel) =>
        db.Entry(parcel).Property(p => p.Version).IsModified = true;

    internal static IQueryable<Parcel> ApplyParcelScope(IQueryable<Parcel> query, TenantDataScope scope) =>
        scope.Kind switch
        {
            TenantDataScopeKind.Agent when scope.StaffId is { } staffId =>
                query.Where(parcel => parcel.AssignedStaffId == staffId),
            TenantDataScopeKind.Branch when scope.BranchId is { } branchId =>
                query.Where(parcel => parcel.BranchId == branchId),
            _ => query
        };
}
