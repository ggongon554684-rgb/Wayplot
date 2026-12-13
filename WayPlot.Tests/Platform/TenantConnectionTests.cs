using Microsoft.Data.SqlClient;
using WayPlot.domain.Master;
using WayPlot.infrastructure.Tenancy;
using Xunit;

namespace WayPlot.Tests.Platform;

public sealed class TenantConnectionTests
{
    private static readonly Tenant SampleTenant = new()
    {
        Id = Guid.NewGuid(),
        Name = "Bayside Developers",
        ServerName = "sql5108.site4now.net",
        DatabaseName = "db_a1b2c3_bayside"
    };

    [Fact]
    public void For_defaults_to_windows_authentication_when_options_are_null_or_empty()
    {
        var fromNull = new SqlConnectionStringBuilder(TenantConnection.For(SampleTenant));
        Assert.Equal(SampleTenant.ServerName, fromNull.DataSource);
        Assert.Equal(SampleTenant.DatabaseName, fromNull.InitialCatalog);
        Assert.True(fromNull.IntegratedSecurity);
        Assert.True(fromNull.TrustServerCertificate);

        var fromEmpty = new SqlConnectionStringBuilder(TenantConnection.For(SampleTenant, new TenantConnectionOptions()));
        Assert.True(fromEmpty.IntegratedSecurity);
        Assert.True(fromEmpty.TrustServerCertificate);
    }

    [Fact]
    public void For_uses_sql_authentication_when_user_id_is_configured()
    {
        var options = new TenantConnectionOptions
        {
            UserId = "db_a1b2c3_admin",
            Password = "CloudPassword!1",
            Encrypt = true,
            TrustServerCertificate = true
        };

        var built = new SqlConnectionStringBuilder(TenantConnection.For(SampleTenant, options));
        Assert.Equal(SampleTenant.ServerName, built.DataSource);
        Assert.Equal(SampleTenant.DatabaseName, built.InitialCatalog);
        Assert.False(built.IntegratedSecurity);
        Assert.Equal("db_a1b2c3_admin", built.UserID);
        Assert.Equal("CloudPassword!1", built.Password);
        Assert.True(built.Encrypt);
        Assert.True(built.TrustServerCertificate);
    }

    [Fact]
    public void For_prefers_explicit_per_database_connection_case_insensitively()
    {
        const string explicitConnection =
            "Server=db12345.public.databaseasp.net;Database=db12345_bayside;User Id=db12345_bayside_user;Password=Secret!;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

        // Intentionally use default comparer to mirror ConfigurationBinder dictionary creation.
        var options = new TenantConnectionOptions
        {
            UserId = "fallback_user",
            Password = "fallback_password",
            DatabaseConnections = new Dictionary<string, string>
            {
                ["DB_A1B2C3_BAYSIDE"] = explicitConnection
            }
        };

        var result = TenantConnection.For(SampleTenant, options);
        Assert.Equal(explicitConnection, result);
    }
}
