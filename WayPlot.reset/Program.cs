using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Master;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Data.Seed;
using WayPlot.infrastructure.Identity;
using WayPlot.infrastructure.Tenancy;

namespace WayPlot.reset;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (!TryParse(args, out var options, out var parseError))
        {
            Console.Error.WriteLine(parseError);
            Console.Error.WriteLine("Usage: WayPlot.reset --reset [--backup] [--server \"(localdb)\\MSSQLLocalDB\"] [--confirm \"RESET DB NOW\"]");
            return 2;
        }

        if (!string.Equals(options.Server, Db1SeedSpec.LocalDbServer, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Refusing to run: only (localdb)\\MSSQLLocalDB is allowed.");
            return 2;
        }

        if (string.IsNullOrWhiteSpace(options.Confirmation))
        {
            Console.Write("Type RESET DB NOW to continue: ");
            options = options with { Confirmation = Console.ReadLine() };
        }

        if (!string.Equals(options.Confirmation, "RESET DB NOW", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Confirmation did not match. Nothing was changed.");
            return 2;
        }

        var masterConnection = BuildMasterConnectionString();
        var backupRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "opencode", "wayplot-db-backups", Db1SeedSpec.SeedDateUtc.ToString("yyyyMMdd-HHmmss"));
        Console.WriteLine("DB1 reset started. Server: (localdb)\\MSSQLLocalDB (connection details hidden).");

        if (options.Backup)
        {
            Directory.CreateDirectory(backupRoot);
            foreach (var database in Db1SeedSpec.DatabaseNames)
            {
                var file = Path.Combine(backupRoot, database + ".bak").Replace("'", "''", StringComparison.Ordinal);
                await ExecuteSystemAsync($"BACKUP DATABASE [{database}] TO DISK = N'{file}' WITH INIT, COMPRESSION");
                Console.WriteLine("Backup written for " + database + ".");
            }
            Console.WriteLine("Backup folder: " + backupRoot);
        }

        foreach (var database in Db1SeedSpec.DatabaseNames)
        {
            await DropAndCreateDatabaseAsync(database);
            Console.WriteLine("Recreated " + database + ".");
        }

        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(masterConnection);
        services.AddSingleton((ILogger<TenantMigrator>)NullLogger<TenantMigrator>.Instance);

        await using var rootProvider = services.BuildServiceProvider();
        await MasterSeeder.SeedAsync(rootProvider, Db1SeedSpec.LocalDbServer);
        Console.WriteLine("Master migrated and seeded.");
        await PrintMasterRowCountsAsync();

        using (var scope = rootProvider.CreateScope())
            await scope.ServiceProvider.GetRequiredService<TenantMigrator>().MigrateAllAsync();
        Console.WriteLine("Tenant databases migrated and staff provisioned.");

        var tenants = new List<(ServiceProvider Provider, TenantSession Session, Db1TenantSeedSpec Spec)>();
        int result;
        try
        {
            using (var scope = rootProvider.CreateScope())
            {
                var master = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
                var records = await master.Tenants.Include(t => t.Plan).ToListAsync();
                var userIds = await master.Users.ToDictionaryAsync(u => u.UserName!, u => u.Id);

                foreach (var record in records.OrderBy(t => t.DatabaseName))
                {
                    var spec = Db1SeedSpec.ForDatabase(record.DatabaseName);
                    var adminUsername = spec.AdminUsernames[0];
                    if (!userIds.TryGetValue(adminUsername, out var adminId))
                        throw new InvalidOperationException("Missing master login " + adminUsername + ".");

                    var tenantServices = new ServiceCollection()
                        .AddWayPlotTenantClient(Db1SeedSpec.LocalDbServer)
                        .AddSingleton<IClock>(new FixedSeedClock(Db1SeedSpec.SeedDateUtc))
                        .AddSingleton<TimeProvider>(new FixedSeedTimeProvider(Db1SeedSpec.SeedDateUtc))
                        .AddSingleton<Db1SpecSeeder>()
                        .BuildServiceProvider();

                    var tenantSession = tenantServices.GetRequiredService<TenantSession>();
                    tenantSession.Start(record.DatabaseName);
                    var user = tenantServices.GetRequiredService<SessionContext>();
                    user.UserId = adminId;
                    user.UserName = adminUsername;
                    user.TenantId = record.Id;
                    user.Role = "TenantAdmin";
                    user.Tier = record.Plan!.Tier;
                    user.IsSystemOperation = true;

                    var seeded = await tenantServices.GetRequiredService<Db1SpecSeeder>().SeedAsync(spec);
                    if (seeded.Ok)
                    {
                        Console.WriteLine("Seeded " + record.DatabaseName + ".");
                        tenants.Add((tenantServices, tenantSession, spec));
                        continue;
                    }

                    Console.Error.WriteLine("SEED FAILED for " + record.DatabaseName + ": " + seeded.Message);
                    result = 1;
                    goto done;
                }
            }

            var failed = false;
            foreach (var (provider, session, spec) in tenants)
            {
                var factory = provider.GetRequiredService<ITenantDbContextFactory>();
                await using var db = factory.Create(session.ConnectionString);
                var snapshot = await Db1DatabaseInspector.ReadAsync(db, spec);
                PrintRowCounts(spec.DatabaseName, snapshot.RowCounts);

                var failures = Db1SeedInvariants.Check(snapshot);
                if (failures.Count == 0)
                {
                    Console.WriteLine("INVARIANTS PASSED for " + spec.DatabaseName + ".");
                    continue;
                }

                failed = true;
                Console.Error.WriteLine("INVARIANTS FAILED for " + spec.DatabaseName + ":");
                foreach (var failure in failures)
                    Console.Error.WriteLine("  - " + failure);
            }

            Console.WriteLine("Demo usernames:");
            foreach (var username in DemoUsernames())
                Console.WriteLine("  " + username);

            if (failed)
            {
                result = 1;
            }
            else
            {
                Console.WriteLine("DB1 reset complete. All tenant invariants passed.");
                result = 0;
            }
        }
        finally
        {
            foreach (var (provider, _, _) in tenants)
                await provider.DisposeAsync();
        }

        done:
        return result;
    }

    private static string BuildMasterConnectionString()
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = Db1SeedSpec.LocalDbServer,
            InitialCatalog = "WayPlot_Master",
            IntegratedSecurity = true,
            TrustServerCertificate = true
        };
        return builder.ConnectionString;
    }

    /// <summary>DDL runs on SQL Server's system master, not on WayPlot_Master, so the target can be dropped.</summary>
    private static string BuildSystemConnectionString()
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = Db1SeedSpec.LocalDbServer,
            InitialCatalog = "master",
            IntegratedSecurity = true,
            TrustServerCertificate = true
        };
        return builder.ConnectionString;
    }

    private static async Task ExecuteSystemAsync(string sql)
    {
        await using var connection = new SqlConnection(BuildSystemConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DropAndCreateDatabaseAsync(string database)
    {
        var literal = database.Replace("'", "''", StringComparison.Ordinal);
        var sql = $"IF DB_ID(N'{literal}') IS NOT NULL BEGIN ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]; END; CREATE DATABASE [{database}];";
        await ExecuteSystemAsync(sql);
    }

    private static async Task PrintMasterRowCountsAsync()
    {
        string[] tables =
        [
            "__EFMigrationsHistory", "AspNetRoles", "Plans", "AspNetRoleClaims", "Tenants", "AspNetUsers",
            "Subscriptions", "AspNetUserClaims", "AspNetUserLogins", "AspNetUserRoles", "AspNetUserTokens"
        ];

        await using var connection = new SqlConnection(BuildMasterConnectionString());
        await connection.OpenAsync();
        Console.WriteLine("Row counts - WayPlot_Master");
        foreach (var table in tables)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM [" + table + "]";
            Console.WriteLine($"  {table}: {await command.ExecuteScalarAsync()}");
        }
    }

    private static void PrintRowCounts(string databaseName, IReadOnlyDictionary<string, int> counts)
    {
        Console.WriteLine("Row counts - " + databaseName);
        foreach (var (table, count) in counts.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
            Console.WriteLine($"  {table}: {count}");
    }

    private static IReadOnlyList<string> DemoUsernames()
    {
        var usernames = new List<string> { "superadmin" };
        foreach (var tenant in Db1SeedSpec.Tenants)
        {
            usernames.AddRange(tenant.AdminUsernames);
            usernames.AddRange(tenant.AgentUsernames);
        }
        usernames.Add("mgr.mandaluyong.c");
        return usernames.Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(u => u, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool TryParse(string[] args, out ResetOptions options, out string error)
    {
        options = new ResetOptions(Reset: false, Backup: false, Db1SeedSpec.LocalDbServer, null);
        error = string.Empty;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--reset":
                    options = options with { Reset = true };
                    continue;
                case "--backup":
                    options = options with { Backup = true };
                    continue;
                case "--server":
                    if (i + 1 < args.Length)
                    {
                        options = options with { Server = args[++i] };
                        continue;
                    }
                    break;
                case "--confirm":
                    if (i + 1 < args.Length)
                    {
                        options = options with { Confirmation = args[++i] };
                        continue;
                    }
                    break;
            }

            error = "Unknown or incomplete argument: " + args[i];
            return false;
        }

        if (!options.Reset)
        {
            error = "Pass --reset to start. No database is touched without it.";
            return false;
        }

        return true;
    }
}

internal sealed record ResetOptions(bool Reset, bool Backup, string Server, string? Confirmation);

internal sealed class FixedSeedClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; } = utcNow;
}

internal sealed class FixedSeedTimeProvider(DateTime utcNow) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(utcNow);
}
