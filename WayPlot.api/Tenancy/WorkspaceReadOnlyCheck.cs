using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Master;
using WayPlot.infrastructure.Data;
using WayPlot.domain.Common.Security;

namespace WayPlot.api.Tenancy;

/// <summary>
/// The one read-only computation, shared by login and the per-request tenant resolution so the two
/// can never disagree. Mirrors what AuthController did inline before the session became a token.
/// </summary>
public static class WorkspaceReadOnlyCheck
{
    public static async Task<bool> EvaluateAsync(
        MasterDbContext master,
        Tenant tenant,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(master);
        ArgumentNullException.ThrowIfNull(tenant);

        var latestSubscription = await master.Subscriptions.AsNoTracking()
            .Where(subscription => subscription.TenantId == tenant.Id)
            .OrderBy(subscription => subscription.Status == SubscriptionStatus.Replaced ? 1 : 0)
            .ThenByDescending(subscription => subscription.StartsAtUtc)
            .ThenByDescending(subscription => subscription.Id)
            .Select(subscription => new { subscription.Status, subscription.ExpiresAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        return TenantReadOnlyPolicy.IsReadOnly(
            tenant.Status,
            tenant.ExpiresAtUtc,
            latestSubscription?.Status,
            latestSubscription?.ExpiresAtUtc,
            nowUtc);
    }
}
