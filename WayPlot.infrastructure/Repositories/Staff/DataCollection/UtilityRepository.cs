using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DataCollection;

internal sealed class UtilityRepository(TenantDbContext db) : IUtilityRepository
{
    public async Task<IReadOnlyList<Utility>> ListByNamesAsync(IReadOnlyCollection<string> names)
    {
        if (names.Count == 0)
            return [];
        var normalized = names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (normalized.Count == 0)
            return [];
        return await db.Utilities
            .Where(utility => normalized.Contains(utility.Name))
            .ToListAsync();
    }

    public void Add(Utility utility) => db.Utilities.Add(utility);

    public void AddParcelUtility(ParcelUtility link) => db.ParcelUtilities.Add(link);

    public void RemoveParcelUtility(ParcelUtility link) => db.ParcelUtilities.Remove(link);
}
