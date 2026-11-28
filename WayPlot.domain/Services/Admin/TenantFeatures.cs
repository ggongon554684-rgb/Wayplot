using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;

namespace WayPlot.domain.Services.Admin;

/// <summary>
/// Plan tiers switch features on. They never change the database schema. The tier is read on every
/// access: a long-lived service such as LeadService is constructed once, and a tier captured at that
/// moment would stay at Tier A for the life of the process when it was built before sign-in.
/// </summary>
public sealed class TenantFeatures : ITenantFeatures
{
    private readonly Tier _fixedTier;
    private readonly ICurrentUser? _session;

    /// <summary>A fixed tier, for tests and for a caller that already resolved one.</summary>
    public TenantFeatures(Tier tier) => _fixedTier = tier;

    /// <summary>The signed-in session's tier, read fresh on every access.</summary>
    public TenantFeatures(ICurrentUser session) => _session = session;

    private Tier CurrentTier => _session?.Tier ?? _fixedTier;

    public bool DataCollection => true;
    public bool MainTransaction => true;
    public bool DealsPayments => true;
    public bool BusinessIntelligence => CurrentTier >= Tier.B;
    public bool Actions => CurrentTier >= Tier.B;
    public bool Branching => CurrentTier >= Tier.C;
}
