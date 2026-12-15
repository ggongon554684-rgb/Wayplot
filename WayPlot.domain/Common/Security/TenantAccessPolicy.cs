using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Master;

namespace WayPlot.domain.Common.Security;

/// <summary>Describes the SQL scope a tenant repository must apply before returning data.</summary>
public enum TenantDataScopeKind { Tenant, Agent, Branch }

public readonly record struct TenantDataScope(TenantDataScopeKind Kind, Guid? StaffId = null, Guid? BranchId = null);

/// <summary>
/// The single authorization policy for data collection. Services use it before reads and writes;
/// repositories receive its scope so records are never loaded and filtered in memory.
/// </summary>
public sealed class TenantAccessPolicy(ICurrentUser user)
{
    public const string ReadOnlyWorkspaceMessage =
        "This workspace is read-only because the subscription is not active. Contact your administrator.";

    public bool CanMutateData => (user.Role is Roles.Agent or Roles.TenantAdmin) && user.UserId is not null;

    /// <summary>
    /// Operational work is the Agent's half of every workflow. An Agent makes the record;
    /// a Tenant Admin reviews, confirms or approves it. The two roles never do the same write.
    /// </summary>
    public bool CanOperationalWork =>
        user.IsSystemOperation || (user.Role == Roles.Agent && user.UserId is not null);

    public bool CanReadParcels =>
        (user.Role is Roles.Agent or Roles.TenantAdmin)
        || user.Role == Roles.BranchManager && user.BranchId is not null;
    public bool CanShowDocuments => user.Role is Roles.Agent or Roles.TenantAdmin or Roles.BranchManager;
    public bool CanRemoveDocuments => user.Role == Roles.TenantAdmin && user.UserId is not null;
    public bool IsBranchManager => user.Role == Roles.BranchManager;
    public bool IsTenantAdmin => user.Role == Roles.TenantAdmin && user.UserId is not null;

    public string MutationUnavailableReason => user.Role switch
    {
        Roles.BranchManager => BranchManagerScopeMessage,
        Roles.SuperAdmin => "Super Admin cannot access tenant records.",
        _ when IsWorkspaceReadOnly => ReadOnlyWorkspaceMessage,
        _ => "Only Agents and Tenant Admins can make changes."
    };

    /// <summary>The reason an operational control is muted for the signed-in role.</summary>
    public string OperationalUnavailableReason => user.Role switch
    {
        Roles.TenantAdmin => "This is Agent work. Agents record it and you review and approve it.",
        Roles.BranchManager => BranchManagerScopeMessage,
        Roles.SuperAdmin => "Super Admin cannot access tenant records.",
        _ when IsWorkspaceReadOnly => ReadOnlyWorkspaceMessage,
        _ => "Only an Agent does this work."
    };

    public ServiceResult<TenantDataScope> GetDataReadScope(string resource)
    {
        if (user.Role == Roles.TenantAdmin)
            return ServiceResult<TenantDataScope>.Success(new TenantDataScope(TenantDataScopeKind.Tenant));

        if (user.Role == Roles.Agent)
        {
            if (user.UserId is not { } staffId)
                return ServiceResult<TenantDataScope>.Fail($"Cannot view {resource}: your staff account could not be identified. Sign in again.");
            return ServiceResult<TenantDataScope>.Success(new TenantDataScope(TenantDataScopeKind.Agent, StaffId: staffId));
        }

        if (user.Role == Roles.BranchManager)
        {
            if (user.BranchId is not { } branchId)
                return ServiceResult<TenantDataScope>.Fail($"Cannot view {resource}: your staff account has no assigned branch. Ask your Tenant Admin.");
            return ServiceResult<TenantDataScope>.Success(new TenantDataScope(TenantDataScopeKind.Branch, BranchId: branchId));
        }

        return ServiceResult<TenantDataScope>.Fail(user.Role == Roles.SuperAdmin
            ? $"Super Admin cannot access tenant {resource}."
            : $"Your role cannot access tenant {resource}.");
    }

    /// <summary>
    /// Operational writes belong to the Agent alone: plotting and editing parcels, contact capture and
    /// import, lead work, recording payments, requesting Closed, uploading documents and drafting
    /// campaigns. A Tenant Admin is refused here and approves the record instead.
    /// </summary>
    /// <summary>
    /// Tier C: a Branch Manager may assign work inside their own branch. Leads, contacts and
    /// parcels go to the branch's Agents; the Tenant Admin keeps every other oversight write.
    /// </summary>
    public bool CanAssignBranchWork =>
        user.Role == Roles.TenantAdmin
        || (user.Role == Roles.BranchManager && user.BranchId is not null);

    public const string BranchManagerScopeMessage =
        "Branch Managers can assign work inside their branch only.";

    /// <summary>Assigning work is Tenant Admin oversight, plus the Branch Manager's own branch.</summary>
    public RuleResult RequireBranchAssignment(string action)
    {
        if (user.IsSystemOperation)
            return RequireWritableWorkspace();

        if (user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action}: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        if (user.Role == Roles.BranchManager)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action}: your staff account could not be identified. Sign in again.");
            if (user.BranchId is null)
                return RuleResult.Fail(
                    $"Cannot {action}: your staff account has no assigned branch. Ask your Tenant Admin.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role == Roles.SuperAdmin
            ? $"Cannot {action}: Super Admin cannot access tenant records."
            : $"Cannot {action}: only a Tenant Admin or Branch Manager assigns work.");
    }

    public RuleResult RequireOperationalMutation(string action)
    {
        if (user.IsSystemOperation)
            return RequireWritableWorkspace();

        if (user.Role == Roles.Agent)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action}: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role switch
        {
            Roles.TenantAdmin => $"Cannot {action}: only an Agent does this work. Tenant Admins review and approve it.",
            Roles.BranchManager => $"Cannot {action}: {BranchManagerScopeMessage}",
            Roles.SuperAdmin => $"Cannot {action}: Super Admin cannot access tenant records.",
            _ => $"Cannot {action}: only an Agent does this work."
        });
    }

    public RuleResult RequireDataMutation(string action)
    {
        if (user.IsSystemOperation)
            return RequireWritableWorkspace();

        if (user.Role == Roles.Agent || user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action}: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role switch
        {
            Roles.BranchManager => $"Cannot {action}: {BranchManagerScopeMessage}",
            Roles.SuperAdmin => $"Cannot {action}: Super Admin cannot access tenant records.",
            _ => $"Cannot {action}: only Agents and Tenant Admins can make changes."
        });
    }

    /// <summary>Oversight writes belong to the Tenant Admin alone: confirm, approve, reassign, configure.</summary>
    public RuleResult RequireTenantAdmin(string action)
    {
        if (user.IsSystemOperation)
            return RequireWritableWorkspace();

        if (user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action}: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role == Roles.SuperAdmin
            ? $"Cannot {action}: Super Admin cannot access tenant records."
            : $"Cannot {action}: only a Tenant Admin can do this.");
    }

    public RuleResult RequireLandownerPayoutAccess(string action)
    {
        if (user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action} landowner payouts: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role switch
        {
            Roles.Agent => $"Agents cannot {action} landowner payouts; only a Tenant Admin can.",
            Roles.BranchManager => $"Branch Managers cannot {action} landowner payouts; only a Tenant Admin can.",
            Roles.SuperAdmin => $"Super Admin cannot {action} landowner payouts or access tenant records.",
            _ => $"Only a Tenant Admin can {action} landowner payouts."
        });
    }

    public RuleResult RequireLeadMutation(Lead lead, string action)
    {
        var mutation = RequireOperationalMutation(action);
        if (!mutation.Ok)
            return mutation;

        if (user.Role == Roles.Agent && lead.AssignedStaffId != user.UserId)
            return RuleResult.Fail($"Cannot {action}: Agents may only change leads assigned to them.");

        return RuleResult.Success();
    }

    public RuleResult RequireParcelRead()
    {
        if (CanReadParcels)
            return RuleResult.Success();

        if (user.Role == Roles.BranchManager)
            return RuleResult.Fail("Cannot view parcels: your staff account has no assigned branch. Ask your Tenant Admin.");

        return RuleResult.Fail(user.Role == Roles.SuperAdmin
            ? "Super Admin cannot access tenant parcels."
            : "Your role cannot access tenant parcels.");
    }

    public RuleResult CanReadParcelPhotos(Parcel parcel)
    {
        var permission = RequireParcelRead();
        if (!permission.Ok)
            return permission;

        if (user.Role == Roles.BranchManager)
        {
            if (user.BranchId is not { } branchId)
                return RuleResult.Fail(
                    "Cannot view parcel photos: your staff account has no assigned branch. Ask your Tenant Admin.");
            if (parcel.BranchId != branchId)
                return RuleResult.Fail("Cannot view parcel photos: this parcel is outside your branch.");
        }

        return RuleResult.Success();
    }

    public RuleResult CanReadDealDocuments(DealDocumentAccess deal, TenantDataScope scope)
    {
        if (scope.Kind == TenantDataScopeKind.Agent && deal.AgentStaffId != scope.StaffId)
            return RuleResult.Fail("Cannot view deal documents: the deal was not found.");
        if (scope.Kind == TenantDataScopeKind.Branch && deal.BranchId != scope.BranchId)
            return RuleResult.Fail("Cannot view deal documents: the deal was not found.");
        return RuleResult.Success();
    }

    public RuleResult CanPlotParcel() => RequireOperationalMutation("plot a parcel");

    public RuleResult CanEditParcel(Parcel parcel)
        => CanEditParcel(parcel.AssignedStaffId);

    public RuleResult CanEditParcel(Guid? assignedStaffId)
    {
        var permission = RequireOperationalMutation("edit this parcel");
        if (!permission.Ok)
            return permission;
        if (user.IsSystemOperation)
            return RuleResult.Success();

        return assignedStaffId == user.UserId
            ? RuleResult.Success()
            : RuleResult.Fail("Cannot edit this parcel: Agents may edit only parcels assigned to them.");
    }

    public RuleResult CanChangeParcelPrice() => RequireParcelAdminAction("change parcel prices");

    public RuleResult CanReassignParcel() => RequireBranchAssignment("reassign parcels");

    public RuleResult CanArchiveParcel() => RequireParcelAdminAction("archive parcels");

    public bool IsAgentAssignedToAnotherStaff(Guid? assignedStaffId) =>
        user.Role == Roles.Agent && assignedStaffId is { } staffId && staffId != user.UserId;

    public RuleResult CanEditContact(Guid? assignedStaffId)
    {
        var permission = RequireOperationalMutation("edit this contact");
        if (!permission.Ok)
            return permission;
        if (user.IsSystemOperation)
            return RuleResult.Success();

        return assignedStaffId == user.UserId
            ? RuleResult.Success()
            : RuleResult.Fail("Agents may edit only contacts assigned to them.");
    }

    public Guid? CurrentStaffId => user.UserId;
    public Guid? CurrentBranchId => user.BranchId;
    public bool IsAgent => user.Role == Roles.Agent;

    private RuleResult RequireParcelAdminAction(string action)
    {
        if (user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action}: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role switch
        {
            Roles.Agent => $"Cannot {action}: only the Tenant Admin can do this.",
            Roles.BranchManager => $"Cannot {action}: Branch Managers can only assign parcels inside their branch.",
            Roles.SuperAdmin => $"Cannot {action}: Super Admin cannot access tenant records.",
            _ => $"Cannot {action}: only the Tenant Admin can do this."
        });
    }

    private bool IsWorkspaceReadOnly => user.ReadOnly && !user.IsSystemOperation;

    private RuleResult RequireWritableWorkspace() =>
        IsWorkspaceReadOnly
            ? RuleResult.Fail(ReadOnlyWorkspaceMessage)
            : RuleResult.Success();
}
