namespace WayPlot.infrastructure.Data.Seed;

/// <summary>
/// When the demo dataset may be prepared. Only the three tenants in the DB1 workspace spec carry
/// demo records. A tenant created by registration approval has a Tenant Admin and no Agent, so the
/// demo set can never be written there and the sign-in must not report a seed that stopped.
/// </summary>
public static class DemoSeedPolicy
{
    public const string StateKey = "demo.seed-state";
    public const string ExpansionStateKey = "demo.expansion-40-state";
    public const string InProgress = "InProgress";
    public const string Complete = "Complete";

    public const string NotADemoTenantMessage =
        "This workspace has no demo data. It starts empty.";

    /// <summary>True only for the tenants the seed spec creates (Tenant A, B and C).</summary>
    public static bool IsDemoTenant(string? databaseName) =>
        !string.IsNullOrWhiteSpace(databaseName)
        && Db1SeedSpec.DatabaseNames.Any(name =>
            string.Equals(name, databaseName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The sign-in decision: only a demo tenant prepares demo data. Everything else opens an empty,
    /// usable workspace.
    /// </summary>
    public static bool ShouldSeed(string? databaseName) => IsDemoTenant(databaseName);

    /// <summary>
    /// A seed that stopped partway (a failure or a crash) leaves <see cref="InProgress"/> behind.
    /// The next sign-in reads that mark as a seed that never finished, so the tenant tries again
    /// instead of being refused the demo set for ever.
    /// </summary>
    public static string? UsableState(string? storedState) =>
        storedState == InProgress ? null : storedState;
}
