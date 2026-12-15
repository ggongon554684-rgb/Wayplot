using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using WayPlot.domain.Common;
using WayPlot.domain.Master;
using WayPlot.domain.Services.SuperAdmin;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Data.Seed;
using WayPlot.domain.Entities;

namespace WayPlot.infrastructure.Tenancy;

/// <summary>
/// Applies the tenant schema to every tenant database listed in Master. MigrateAsync also creates a
/// missing database, so this doubles as the development provisioner. One failure never stops the others.
/// </summary>
public sealed class TenantMigrator(
    MasterDbContext master,
    ITenantDbContextFactory factory,
    ILogger<TenantMigrator> log,
    TenantConnectionOptions? connectionOptions = null)
{
    private const string StaffProvisioningBoundary = "20261117123239_RunA_StaffBranchesAndIntegrity";
    // Bumped with every tenant migration. It is a discovery check, not a target: a mismatch means the
    // running assembly and the migration folder disagree, which is what this guard exists to catch.
    private const string ExpectedLastMigration = "20261211150109_AddBranchCommissionSplits";

    /// <summary>
    /// Number of compiled tenant migrations in this assembly, read without opening a database.
    /// Matches the SchemaVersion value <see cref="MigrateTenantAsync"/> writes after migrating.
    /// </summary>
    public static int LatestSchemaVersion { get; } = typeof(TenantMigrator).Assembly
        .GetTypes()
        .Count(type => !type.IsAbstract
            && typeof(Migration).IsAssignableFrom(type)
            && type.GetCustomAttribute<DbContextAttribute>()?.ContextType == typeof(TenantDbContext)
            && type.GetCustomAttribute<MigrationAttribute>() is not null);

    public async Task MigrateAllAsync(CancellationToken ct = default)
    {
        var tenants = await master.Tenants
            .Where(t => t.Status != TenantStatus.Suspended)
            .ToListAsync(ct);
        var subscriptions = await master.Subscriptions
            .Include(s => s.Plan)
            .AsNoTracking()
            .ToListAsync(ct);

        foreach (var tenant in tenants)
        {
            var currentSub = SelectCurrentSubscription(subscriptions.Where(s => s.TenantId == tenant.Id));
            if (currentSub?.Status == SubscriptionStatus.Suspended)
                continue;

            var tier = currentSub?.Plan?.Tier
                ?? await ResolveRegistrationTierAsync(tenant.Id, ct);

            var progress = new MigrationProgress();
            try
            {
                await MigrateTenantAsync(tenant, tier, progress, activateOnSuccess: true, ct);
            }
            catch (Exception ex)
            {
                tenant.Status = TenantStatus.Failed;
                log.LogError(ex, "Tenant {Tenant} failed during step {Step}", tenant.Name, progress.Step);
            }
        }

        await master.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Brings exactly one tenant up to the current schema, for a tenant the Admin Panel just
    /// approved. It reuses the same step logic and the same expected-last-migration check as
    /// <see cref="MigrateAllAsync"/>, and it seeds no demo data.
    /// </summary>
    public async Task<ServiceResult<bool>> ProvisionAsync(Guid tenantId, CancellationToken ct = default)
    {
        var tenant = await master.Tenants
            .FirstOrDefaultAsync(candidate => candidate.Id == tenantId, ct);
        if (tenant is null)
            return ServiceResult<bool>.Fail("That tenant was not found in the Master database.");

        var tenantSubs = await master.Subscriptions
            .Include(s => s.Plan)
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToListAsync(ct);
        var tier = SelectCurrentSubscription(tenantSubs)?.Plan?.Tier
            ?? await ResolveRegistrationTierAsync(tenantId, ct);

        var progress = new MigrationProgress();
        try
        {
            // Keep TenantStatus.Provisioning until subscription and Tenant Admin login succeed in
            // the final approval transaction; only then does the tenant become Active.
            await MigrateTenantAsync(tenant, tier, progress, activateOnSuccess: false, ct);
            await master.SaveChangesAsync(ct);
            return ServiceResult<bool>.Success(true,
                $"Tenant {tenant.Name} is on schema version {tenant.SchemaVersion}.");
        }
        catch (Exception ex)
        {
            tenant.Status = TenantStatus.Failed;
            await master.SaveChangesAsync(ct);
            log.LogError(ex, "Tenant {Tenant} failed during step {Step}", tenant.Name, progress.Step);
            return ServiceResult<bool>.Fail(
                $"The tenant database could not be prepared during step \"{progress.Step}\".");
        }
    }

    private async Task<Tier?> ResolveRegistrationTierAsync(Guid tenantId, CancellationToken ct) =>
        await master.TenantRegistrations
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .Select(r => (Tier?)r.Plan!.Tier)
            .FirstOrDefaultAsync(ct);

    private static Subscription? SelectCurrentSubscription(IEnumerable<Subscription> subscriptions) =>
        subscriptions
            .OrderBy(s => s.Status == SubscriptionStatus.Replaced ? 1 : 0)
            .ThenByDescending(s => s.StartsAtUtc)
            .ThenByDescending(s => s.Id)
            .FirstOrDefault();

    private async Task MigrateTenantAsync(
        Tenant tenant, Tier? tier, MigrationProgress progress, bool activateOnSuccess, CancellationToken ct)
    {
        progress.Step = "inspect migration state";
        await using var db = factory.Create(TenantConnection.For(tenant, connectionOptions));

        var discovered = db.Database.GetMigrations().ToArray();
        var lastMigration = discovered.LastOrDefault();
        log.LogInformation(
            "Tenant {Tenant}: discovered migration IDs [{DiscoveredMigrations}]",
            tenant.Name,
            string.Join(", ", discovered));
        if (!string.Equals(lastMigration, ExpectedLastMigration, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Tenant migration discovery mismatch: expected last migration {ExpectedLastMigration}, found {lastMigration ?? "none"}. " +
                $"Discovered migration IDs: [{string.Join(", ", discovered)}].");

        var appliedBefore = 0;
        var pending = Array.Empty<string>();
        var boundaryAppliedCount = (int?)null;
        if (await db.Database.CanConnectAsync(ct))
        {
            appliedBefore = (await db.Database.GetAppliedMigrationsAsync(ct)).Count();
            pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToArray();
        }
        else
        {
            // A missing database has no applied migration table yet; all
            // code-discovered migrations are pending and MigrateAsync will create it.
            pending = discovered;
        }

        log.LogInformation(
            "Tenant {Tenant}: discovered {Discovered} migrations, applied {Applied}, pending {Pending}",
            tenant.Name, discovered.Length, appliedBefore, pending.Length);

        if (pending.Length == 0 && discovered.Length > appliedBefore)
            throw new InvalidOperationException(
                $"EF reported no pending migrations although {discovered.Length} were discovered and only {appliedBefore} are applied.");

        if (pending.Length > 0)
        {
            log.LogInformation(
                "Tenant {Tenant} has {PendingCount} pending migration(s): {PendingMigrations}",
                tenant.Name,
                pending.Length,
                string.Join(", ", pending));

            // Part B adds Staff FKs, so existing databases must reach the
            // provisioning boundary before the Staff rows are reconciled.
            if (pending.Contains(StaffProvisioningBoundary, StringComparer.Ordinal))
            {
                progress.Step = "migrate to staff-provisioning boundary";
                await db.Database.MigrateAsync(StaffProvisioningBoundary, ct);
                var appliedAtBoundary = (await db.Database.GetAppliedMigrationsAsync(ct)).Count();
                log.LogInformation(
                    "Tenant {Tenant}: migrated from {From} to {To}",
                    tenant.Name, appliedBefore, appliedAtBoundary);
                boundaryAppliedCount = appliedAtBoundary;
            }
        }

        progress.Step = "provision staff";
        var staffProvisioned = await TenantStaffProvisioner.ProvisionAsync(master, db, tenant.Id, ct);
        log.LogInformation("Tenant {Tenant}: {Count} staff provisioned", tenant.Name, staffProvisioned);

        if (pending.Length > 0)
        {
            progress.Step = "migrate remaining pending migrations";
            await db.Database.MigrateAsync(ct);
        }

        var appliedAfter = (await db.Database.GetAppliedMigrationsAsync(ct)).Count();
        var pendingAfter = (await db.Database.GetPendingMigrationsAsync(ct)).ToArray();
        var appliedMigrationIds = (await db.Database.GetAppliedMigrationsAsync(ct)).ToHashSet(StringComparer.Ordinal);
        if (pendingAfter.Length > 0)
            throw new InvalidOperationException(
                $"Tenant still has {pendingAfter.Length} pending migration(s) after migration attempt: {string.Join(", ", pendingAfter)}.");
        if (!appliedMigrationIds.Contains(lastMigration!))
            throw new InvalidOperationException(
                $"Tenant migration completed without applying the last migration {lastMigration}.");
        if (discovered.Length > appliedAfter)
            throw new InvalidOperationException(
                $"Tenant reports {appliedAfter} applied migrations but {discovered.Length} were discovered.");

        progress.Step = "ensure branches";
        // Tier C branch provisioning assigns legacy rows across tables, including columns from
        // migrations after the staff boundary. Run it after the full schema is applied. It still
        // runs in the same pass, also when the caller is the approval (activateOnSuccess = false):
        // the approval makes the tenant Active straight after this call, so waiting for the next
        // startup migration would leave a new Tier C business with an empty Branches screen.
        // Provisioning is idempotent, so a retry or the next startup migration only tops the
        // branches up.
        if (tier == Tier.C)
        {
            var branches = await TenantBranchProvisioner.EnsureTierCAsync(db, ct);
            log.LogInformation(
                "Tenant {Tenant}: branches ensured ({BranchCount}), assignments set ({AssignmentCount})",
                tenant.Name, branches.BranchesEnsured, branches.AssignmentsSet);
        }
        else
        {
            log.LogInformation("Tenant {Tenant}: branches ensured (skipped)", tenant.Name);
        }

        if (pending.Length > 0)
        {
            var from = boundaryAppliedCount ?? appliedBefore;
            log.LogInformation(
                "Tenant {Tenant}: migrated from {From} to {To}",
                tenant.Name, from, appliedAfter);
        }
        else if (boundaryAppliedCount is null)
        {
            log.LogInformation(
                "Tenant {Tenant}: migrated from {From} to {To}",
                tenant.Name, appliedBefore, appliedAfter);
        }

        tenant.SchemaVersion = appliedAfter;
        if (activateOnSuccess)
            tenant.Status = TenantStatus.Active;
        log.LogInformation("Tenant {Tenant} is on schema version {Version}", tenant.Name, tenant.SchemaVersion);
    }

    /// <summary>Reports the step in progress, so a failure names the step that broke.</summary>
    private sealed class MigrationProgress
    {
        public string Step { get; set; } = "inspect migration state";
    }
}

/// <summary>Adapts <see cref="TenantMigrator"/> to the domain's single-tenant provisioner.</summary>
public sealed class TenantProvisioner(TenantMigrator migrator) : ITenantProvisioner
{
    public Task<ServiceResult<bool>> ProvisionAsync(Guid tenantId, CancellationToken ct = default) =>
        migrator.ProvisionAsync(tenantId, ct);
}
