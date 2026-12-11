namespace WayPlot.domain.Common.Security;

public static class TenantReadOnlyPolicy
{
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
