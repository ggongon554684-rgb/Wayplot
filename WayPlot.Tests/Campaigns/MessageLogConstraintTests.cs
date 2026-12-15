using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.infrastructure.Data;
using Xunit;
using WayPlot.domain.Common.Security;

namespace WayPlot.Tests.Campaigns;

/// <summary>
/// N-14: one SQL CHECK binds <see cref="MessageKind"/> to the column it may use. A promo row can
/// never point at a deal, and a payment reminder row can never point at a campaign, so every query
/// can trust that the non-null target matches the kind.
/// </summary>
public sealed class MessageLogConstraintTests
{
    private const string Expected =
        "([Kind] = N'Promo' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL) OR " +
        "([Kind] = N'PaymentReminder' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL)";

    [Fact]
    public void MessageLogs_declare_the_kind_target_check()
    {
        using var db = ModelOnly();

        // EF Core 10 keeps a read-optimized model at runtime; the CHECK lives in the design model.
        var messageLog = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(MessageLog));
        Assert.NotNull(messageLog);

        var constraint = Assert.Single(messageLog!.GetCheckConstraints());
        Assert.Equal("CK_MessageLogs_KindTarget", constraint.Name);
        Assert.Equal(Expected, constraint.Sql);
    }

    [Fact]
    public void The_kind_target_check_is_the_newest_tenant_migration()
    {
        using var db = ModelOnly();

        var migrations = db.Database.GetMigrations().ToArray();
        Assert.Equal("20261211150109_AddBranchCommissionSplits", migrations.Last());
    }

    /// <summary>The model is built without a connection, so this test never touches a database.</summary>
    private static TenantDbContext ModelOnly()
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_ModelOnly;Trusted_Connection=True;")
            .Options;
        return new TenantDbContext(options, new NoUser(), new FixedClock());
    }

    private sealed class NoUser : ICurrentUser
    {
        public Guid? UserId => null;
        public string UserName => "model-test";
        public Guid? TenantId => null;
        public Guid? BranchId => null;
        public string Role => Roles.TenantAdmin;
        public Tier? Tier => WayPlot.domain.Common.Tier.C;
        public bool IsAuthenticated => false;
        public bool ReadOnly => false;
        public bool IsSystemOperation => true;
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    }
}
