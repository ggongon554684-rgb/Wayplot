using WayPlot.domain.Common;
using Xunit;
using WayPlot.domain.Common.Security;

namespace WayPlot.Tests.Common;

public sealed class TenantReadOnlyPolicyTests
{
    private static readonly DateTime Now = new(2026, 11, 19, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Active_tenant_without_a_subscription_is_not_read_only()
    {
        Assert.False(TenantReadOnlyPolicy.IsReadOnly(
            TenantStatus.Active, Now.AddDays(1), null, null, Now));
    }

    [Theory]
    [InlineData(TenantStatus.Provisioning, null)]
    [InlineData(TenantStatus.Failed, null)]
    [InlineData(TenantStatus.Suspended, null)]
    public void Non_active_tenant_is_read_only(TenantStatus status, DateTime? expiry)
    {
        Assert.True(TenantReadOnlyPolicy.IsReadOnly(status, expiry, null, null, Now));
    }

    [Fact]
    public void Expired_tenant_is_read_only()
    {
        Assert.True(TenantReadOnlyPolicy.IsReadOnly(
            TenantStatus.Active, Now.AddTicks(-1), SubscriptionStatus.Active, Now.AddDays(1), Now));
    }

    [Theory]
    [InlineData(SubscriptionStatus.Expired, 1)]
    [InlineData(SubscriptionStatus.Suspended, 1)]
    [InlineData(SubscriptionStatus.Active, -1)]
    public void Subscription_status_or_expiry_controls_read_only(
        SubscriptionStatus status,
        int expiryDays)
    {
        Assert.True(TenantReadOnlyPolicy.IsReadOnly(
            TenantStatus.Active,
            Now.AddDays(1),
            status,
            Now.AddDays(expiryDays),
            Now));
    }

    [Fact]
    public void Active_unexpired_subscription_is_not_read_only()
    {
        Assert.False(TenantReadOnlyPolicy.IsReadOnly(
            TenantStatus.Active,
            Now.AddDays(1),
            SubscriptionStatus.Active,
            Now.AddDays(1),
            Now));
    }
}
