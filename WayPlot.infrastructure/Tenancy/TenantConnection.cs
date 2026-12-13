using Microsoft.Data.SqlClient;
using WayPlot.domain.Master;

namespace WayPlot.infrastructure.Tenancy;

/// <summary>
/// Optional SQL authentication and per-database connection overrides under the <c>Tenancy</c>
/// configuration section. When unset, <see cref="TenantConnection"/> uses Windows authentication
/// for LocalDB development. Cloud hosts (such as MonsterASP.NET) supply SQL credentials or
/// per-database connection strings via environment variables or User Secrets.
/// </summary>
public sealed class TenantConnectionOptions
{
    public string? UserId { get; set; }
    public string? Password { get; set; }
    public bool Encrypt { get; set; } = true;
    public bool TrustServerCertificate { get; set; } = true;
    public Dictionary<string, string> DatabaseConnections { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetDatabaseConnection(string databaseName, out string connectionString)
    {
        connectionString = string.Empty;
        if (string.IsNullOrWhiteSpace(databaseName) || DatabaseConnections.Count == 0)
            return false;

        if (DatabaseConnections.TryGetValue(databaseName, out var exact) && !string.IsNullOrWhiteSpace(exact))
        {
            connectionString = exact;
            return true;
        }

        // ConfigurationBinder may assign a Dictionary<string, string> with default equality comparer.
        foreach (var entry in DatabaseConnections)
        {
            if (string.Equals(entry.Key, databaseName, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(entry.Value))
            {
                connectionString = entry.Value;
                return true;
            }
        }

        return false;
    }
}

public static class TenantConnection
{
    /// <summary>Local development connection (Windows authentication). A cloud host uses SQL authentication.</summary>
    public static string For(Tenant tenant) => For(tenant, options: null);

    public static string For(Tenant tenant, TenantConnectionOptions? options)
    {
        if (options is not null && options.TryGetDatabaseConnection(tenant.DatabaseName, out var explicitConnection))
            return explicitConnection;

        if (!string.IsNullOrWhiteSpace(options?.UserId))
        {
            return new SqlConnectionStringBuilder
            {
                DataSource = tenant.ServerName,
                InitialCatalog = tenant.DatabaseName,
                UserID = options.UserId,
                Password = options.Password ?? string.Empty,
                IntegratedSecurity = false,
                Encrypt = options.Encrypt,
                TrustServerCertificate = options.TrustServerCertificate
            }.ConnectionString;
        }

        return new SqlConnectionStringBuilder
        {
            DataSource = tenant.ServerName,
            InitialCatalog = tenant.DatabaseName,
            IntegratedSecurity = true,
            TrustServerCertificate = true
        }.ConnectionString;
    }
}
