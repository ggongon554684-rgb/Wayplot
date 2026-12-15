using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories;
using WayPlot.infrastructure.Data;
using WayPlot.domain.Repositories.SuperAdmin.Platform;

namespace WayPlot.infrastructure.Repositories;

/// <summary>
/// One unit of work over the Master database. It wraps the request-scoped context, so the
/// Identity stores and these repositories share one change set and one transaction.
/// </summary>
public sealed class MasterPlatformUnitOfWork(MasterDbContext db) : IPlatformUnitOfWork
{
    public IPlanRepository Plans { get; } = new PlanRepository(db);
    public ITenantRepository Tenants { get; } = new TenantRepository(db);
    public ISubscriptionRepository Subscriptions { get; } = new SubscriptionRepository(db);
    public ITenantRegistrationRepository Registrations { get; } = new TenantRegistrationRepository(db);

    public Task<int> SaveAsync() => db.SaveChangesAsync();

    public async Task ExecuteInTransactionAsync(Func<Task> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await operation();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        // The context belongs to the request, so this unit of work never disposes it.
        await Task.CompletedTask;
    }

    private sealed class PlanRepository(MasterDbContext db) : IPlanRepository
    {
        public async Task<IReadOnlyList<Plan>> ListAsync(bool includeInactive) =>
            await db.Plans
                .Where(plan => includeInactive || plan.IsActive)
                .OrderBy(plan => plan.Tier)
                .ThenBy(plan => plan.Name)
                .ToListAsync();

        public Task<Plan?> GetAsync(Guid id) =>
            db.Plans.FirstOrDefaultAsync(plan => plan.Id == id);

        public Task<bool> NameExistsAsync(string name, Guid? exceptId) =>
            db.Plans.AnyAsync(plan =>
                plan.Name == name && (exceptId == null || plan.Id != exceptId));

        public void Add(Plan plan) => db.Plans.Add(plan);
    }

    private sealed class TenantRepository(MasterDbContext db) : ITenantRepository
    {
        public async Task<IReadOnlyList<Tenant>> ListAsync() =>
            await db.Tenants.OrderBy(tenant => tenant.Name).ToListAsync();

        public Task<Tenant?> GetAsync(Guid id) =>
            db.Tenants.FirstOrDefaultAsync(tenant => tenant.Id == id);

        public Task<bool> DatabaseNameExistsAsync(string databaseName) =>
            db.Tenants.AnyAsync(tenant => tenant.DatabaseName == databaseName);

        public void Add(Tenant tenant) => db.Tenants.Add(tenant);
    }

    private sealed class SubscriptionRepository(MasterDbContext db) : ISubscriptionRepository
    {
        public async Task<IReadOnlyList<Subscription>> ListAsync() =>
            await db.Subscriptions.ToListAsync();

        public async Task<IReadOnlyList<Subscription>> ListForTenantAsync(Guid tenantId) =>
            await db.Subscriptions
                .Where(subscription => subscription.TenantId == tenantId)
                .OrderByDescending(subscription => subscription.StartsAtUtc)
                .ToListAsync();

        public Task<Subscription?> GetActiveAsync(Guid tenantId) =>
            db.Subscriptions.FirstOrDefaultAsync(subscription =>
                subscription.TenantId == tenantId
                && subscription.Status == SubscriptionStatus.Active);

        public void Add(Subscription subscription) => db.Subscriptions.Add(subscription);
    }

    private sealed class TenantRegistrationRepository(MasterDbContext db) : ITenantRegistrationRepository
    {
        public async Task<IReadOnlyList<TenantRegistration>> ListAsync(TenantRegistrationStatus? status) =>
            await db.TenantRegistrations
                .Where(registration => status == null || registration.Status == status)
                .ToListAsync();

        public Task<TenantRegistration?> GetAsync(Guid id) =>
            db.TenantRegistrations.FirstOrDefaultAsync(registration => registration.Id == id);

        public Task<bool> HasPendingAsync(string email)
        {
            var normalized = email.Trim().ToLowerInvariant();
            return db.TenantRegistrations.AnyAsync(registration =>
                registration.Email == normalized && registration.Status == TenantRegistrationStatus.Pending);
        }

        public void Add(TenantRegistration registration) => db.TenantRegistrations.Add(registration);
    }
}

/// <summary>Creates the unit of work on the request-scoped Master context.</summary>
public sealed class MasterPlatformUnitOfWorkFactory(MasterDbContext db) : IPlatformUnitOfWorkFactory
{
    public IPlatformUnitOfWork Create() => new MasterPlatformUnitOfWork(db);
}
