using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Actions;

namespace WayPlot.domain.Interfaces;

public interface IClock
{
    DateTime UtcNow { get; }
}

/// <summary>The signed-in session. Services read tenant, branch and role from here, never from a screen.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string UserName { get; }
    Guid? TenantId { get; }
    Guid? BranchId { get; }
    string Role { get; }
    Tier? Tier { get; }
    bool IsAuthenticated { get; }
    bool ReadOnly { get; }
    bool IsSystemOperation { get; }
}

/// <summary>One place that says which modules the tenant's plan includes.</summary>
public interface ITenantFeatures
{
    bool DataCollection { get; }
    bool MainTransaction { get; }
    bool DealsPayments { get; }
    bool BusinessIntelligence { get; }
    bool Actions { get; }
    bool Branching { get; }

    /// <summary>Per-module switches, read by AppModules next to the plan flags above.</summary>
    bool Parcels { get; }
    bool Contacts { get; }
    bool Leads { get; }
    bool Pipeline { get; }
    bool Deals { get; }
    bool Commissions { get; }
    bool Campaigns { get; }
    bool ActionInbox { get; }
    bool AdminReview { get; }
    bool Team { get; }
    bool ServiceCases { get; }
}
