using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.infrastructure.Data;
using WayPlot.domain.Master;

namespace WayPlot.infrastructure.Repositories.Staff.DataCollection;
internal sealed class OwnerRepository(TenantDbContext db) : IOwnerRepository
{
    public Task<Owner?> GetAsync(Guid id) =>
        db.Owners.FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IReadOnlyList<Owner>> ListAsync() =>
        await db.Owners.AsNoTracking().OrderBy(o => o.Name).ToListAsync();

    public async Task<IReadOnlyList<Owner>> ListForVisibleParcelsAsync(TenantDataScope scope)
    {
        if (scope.Kind == TenantDataScopeKind.Tenant)
            return await db.Owners.AsNoTracking().OrderBy(owner => owner.Name).ToListAsync();

        var parcels = ParcelRepository.ApplyParcelScope(db.Parcels.AsNoTracking(), scope);
        return await db.Owners.AsNoTracking()
            .Where(owner => parcels.Any(parcel => parcel.OwnerId == owner.Id))
            .OrderBy(owner => owner.Name)
            .ToListAsync();
    }

    public void Add(Owner owner) => db.Owners.Add(owner);
}
