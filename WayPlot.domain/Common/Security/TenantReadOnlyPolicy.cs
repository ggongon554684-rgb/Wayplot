namespace WayPlot.domain.Common.Security;

public static class TenantReadOnlyPolicy
{
    /// <summary>
    /// Evaluates read-only mode from the single normalized sources: workspace lifecycle on
    /// <see cref="TenantStatus"/> and billing status/expiry on the current <see cref="SubscriptionStatus"/>.
    /// </summary>
    public static bool IsReadOnly(
        TenantStatus tenantStatus,
        SubscriptionStatus? subscriptionStatus,
        DateTime? subscriptionExpiresAtUtc,
        DateTime nowUtc) =>
        IsReadOnly(tenantStatus, null, subscriptionStatus, subscriptionExpiresAtUtc, nowUtc);

    public static bool IsReadOnly(
        TenantStatus tenantStatus,
        DateTime? tenantExpiresAtUtc,
        SubscriptionStatus? subscriptionStatus,
        DateTime? subscriptionExpiresAtUtc,
        DateTime nowUtc)
    {
        if (tenantStatus != TenantStatus.Active)
            return true;
        if (tenantExpiresAtUtc is { } tenantExpiry && tenantExpiry < nowUtc)
            return true;
        if (subscriptionStatus is SubscriptionStatus.Expired or SubscriptionStatus.Suspended)
            return true;
        return subscriptionExpiresAtUtc is { } subscriptionExpiry && subscriptionExpiry < nowUtc;
    }
}
