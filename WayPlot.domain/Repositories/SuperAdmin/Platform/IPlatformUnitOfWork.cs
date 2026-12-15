using WayPlot.domain.Common;
using WayPlot.domain.Master;

namespace WayPlot.domain.Repositories.SuperAdmin.Platform;

/// <summary>Plans the platform sells. A deactivated plan stays readable and keeps its tenants.</summary>
public interface IPlanRepository
{
    Task<IReadOnlyList<Plan>> ListAsync(bool includeInactive);
    Task<Plan?> GetAsync(Guid id);
    Task<bool> NameExistsAsync(string name, Guid? exceptId);
    void Add(Plan plan);
}

/// <summary>Tenants on the platform. Only Master columns are read.</summary>
public interface ITenantRepository
{
    Task<IReadOnlyList<Tenant>> ListAsync();
    Task<Tenant?> GetAsync(Guid id);
    Task<bool> DatabaseNameExistsAsync(string databaseName);
    void Add(Tenant tenant);
}

/// <summary>Subscription history. Rows are never deleted; a closed one becomes Replaced.</summary>
public interface ISubscriptionRepository
{
    Task<IReadOnlyList<Subscription>> ListAsync();
    Task<IReadOnlyList<Subscription>> ListForTenantAsync(Guid tenantId);
    Task<Subscription?> GetActiveAsync(Guid tenantId);
    void Add(Subscription subscription);
}

/// <summary>Public registration requests and their review state.</summary>
public interface ITenantRegistrationRepository
{
    Task<IReadOnlyList<TenantRegistration>> ListAsync(TenantRegistrationStatus? status);
    Task<TenantRegistration?> GetAsync(Guid id);
    Task<bool> HasPendingAsync(string email);
    void Add(TenantRegistration registration);
}

/// <summary>
/// One short-lived unit of work over the Master database. Dispose it when the operation ends.
/// Every write an operation makes is saved by one <see cref="SaveAsync"/> inside one transaction.
/// </summary>
public interface IPlatformUnitOfWork : IAsyncDisposable
{
    IPlanRepository Plans { get; }
    ITenantRepository Tenants { get; }
    ISubscriptionRepository Subscriptions { get; }
    ITenantRegistrationRepository Registrations { get; }

    Task<int> SaveAsync();
    Task ExecuteInTransactionAsync(Func<Task> operation);
}

public interface IPlatformUnitOfWorkFactory
{
    IPlatformUnitOfWork Create();
}
