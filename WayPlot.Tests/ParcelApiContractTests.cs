using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using Xunit;

namespace WayPlot.Tests;

/// <summary>Pass A contracts: the token becomes the right user, requests never share a user or a
/// connection, and ServiceResult survives the HTTP envelope unchanged.</summary>
public class ParcelApiContractTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    [Fact]
    public void ClaimsBuildTheExpectedRequestUser()
    {
        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        var identity = TenantRequestIdentity.FromClaims(
            Principal(userId, tenantId, Tier.C, Roles.BranchManager, "mgr.c"),
            branchId,
            readOnly: true);

        Assert.Equal(userId, identity.UserId);
        Assert.Equal(tenantId, identity.TenantId);
        Assert.Equal(branchId, identity.BranchId);
        Assert.Equal(Tier.C, identity.Tier);
        Assert.Equal(Roles.BranchManager, identity.Role);
        Assert.Equal("mgr.c", identity.UserName);
        Assert.True(identity.ReadOnly);
    }

    [Fact]
    public async Task ConcurrentRequestsNeverShareAUserOrAConnection()
    {
        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var connectionA = "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantA;Trusted_Connection=True";
        var connectionB = "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantB;Trusted_Connection=True";

        // Both requests are in flight at the same time; the delay forces them to interleave.
        async Task<(Guid? User, string Role, Tier? Tier, string? Connection, ITenantUnitOfWorkFactory Factory)>
            RunAsync(Guid user, Guid tenant, Tier tier, string role, string connection)
        {
            await using var scope = provider.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ApiCurrentUser>()
                .Apply(TenantRequestIdentity.FromClaims(
                    Principal(user, tenant, tier, role, role.ToLowerInvariant()), null, false));
            scope.ServiceProvider.GetRequiredService<TenantRequestState>().Start(connection);
            await Task.Delay(20);

            var current = scope.ServiceProvider.GetRequiredService<ICurrentUser>();
            var state = scope.ServiceProvider.GetRequiredService<TenantRequestState>();
            return (current.UserId, current.Role, current.Tier, state.ConnectionString,
                scope.ServiceProvider.GetRequiredService<ITenantUnitOfWorkFactory>());
        }

        var results = await Task.WhenAll(
            RunAsync(userA, tenantA, Tier.A, Roles.Agent, connectionA),
            RunAsync(userB, tenantB, Tier.C, Roles.TenantAdmin, connectionB));

        Assert.Equal(userA, results[0].User);
        Assert.Equal(userB, results[1].User);
        Assert.Equal(Roles.Agent, results[0].Role);
        Assert.Equal(Roles.TenantAdmin, results[1].Role);
        Assert.Equal(Tier.A, results[0].Tier);
        Assert.Equal(Tier.C, results[1].Tier);
        Assert.Equal(connectionA, results[0].Connection);
        Assert.Equal(connectionB, results[1].Connection);
        Assert.NotSame(results[0].Factory, results[1].Factory);

        // The identity is the request's own object, never the process-wide singleton session.
        using var scope = provider.CreateScope();
        Assert.IsType<ApiCurrentUser>(scope.ServiceProvider.GetRequiredService<ICurrentUser>());
    }

    [Fact]
    public void AFailingResultSurvivesTheEnvelopeUnchanged()
    {
        const string message =
            "A parcel labeled \"L-1\" already exists. Labels remain reserved after a parcel is archived.";
        var failed = ServiceResult<ParcelDto>.Fail(message);

        var json = JsonSerializer.Serialize(ServiceResultEnvelope<ParcelDto>.From(failed), ApiJson.Options);
        var envelope = JsonSerializer.Deserialize<ServiceResultEnvelope<ParcelDto>>(json, ApiJson.Options)!;
        var back = envelope.ToResult();

        Assert.False(envelope.Ok);
        Assert.False(back.Ok);
        Assert.Equal(message, envelope.Message);
        Assert.Equal(message, back.Message);
        Assert.Null(back.Value);
    }

    [Fact]
    public void EnumsTravelAsTextOnBothSides()
    {
        var parcel = new ParcelDto(
            Guid.NewGuid(), "L-1", string.Empty, 100m, "R-1", 1000m, 10m, 100m, 10m,
            ParcelStatus.Available, null, null, null, string.Empty, string.Empty, string.Empty,
            string.Empty, Guid.NewGuid(), "Owner");

        var json = JsonSerializer.Serialize(parcel, ApiJson.Options);

        Assert.Contains("\"Available\"", json);
        Assert.DoesNotContain("\"status\":0", json);
        Assert.Equal(ParcelStatus.Available, JsonSerializer.Deserialize<ParcelDto>(json, ApiJson.Options)!.Status);
    }

    private static ClaimsPrincipal Principal(Guid userId, Guid tenantId, Tier tier, string role, string name) =>
        new(new ClaimsIdentity(
        [
            new Claim(TenantRequestIdentity.SubjectClaim, userId.ToString()),
            new Claim(TenantRequestIdentity.NameClaim, name),
            new Claim(TenantRequestIdentity.TenantIdClaim, tenantId.ToString()),
            new Claim(TenantRequestIdentity.TierClaim, tier.ToString()),
            new Claim(TenantRequestIdentity.RoleClaim, role)
        ], "Bearer"));
}
