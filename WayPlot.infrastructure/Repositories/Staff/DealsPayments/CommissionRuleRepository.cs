using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DealsPayments;

internal sealed class CommissionRuleRepository(TenantDbContext db) : ICommissionRuleRepository
{
    public async Task<IReadOnlyList<CommissionRuleVersionRecord>> ListVersionsAsync() =>
        await db.CommissionRuleVersions.AsNoTracking()
            .Include(version => version.AgentOverrides)
            .Include(version => version.ParcelOverrides)
            .OrderBy(version => version.RuleVersion)
            .ThenBy(version => version.Id)
            .ToListAsync();

    public void AddVersion(CommissionRuleVersionRecord version) => db.CommissionRuleVersions.Add(version);
}
