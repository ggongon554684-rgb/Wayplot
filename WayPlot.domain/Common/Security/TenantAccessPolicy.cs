using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Contracts.DealsPayments;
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
    public bool CanReadParcels =>
        (user.Role is Roles.Agent or Roles.TenantAdmin)
        || user.Role == Roles.BranchManager && user.BranchId is not null;
    public bool CanShowDocuments => user.Role is Roles.Agent or Roles.TenantAdmin or Roles.BranchManager;
    public bool CanRemoveDocuments => user.Role == Roles.TenantAdmin && user.UserId is not null;
    public bool IsBranchManager => user.Role == Roles.BranchManager;
    public bool IsTenantAdmin => user.Role == Roles.TenantAdmin && user.UserId is not null;

    public string MutationUnavailableReason => user.Role switch
    {
        Roles.BranchManager => "Branch Managers have read-only access.",
        Roles.SuperAdmin => "Super Admin cannot access tenant records.",
        _ when IsWorkspaceReadOnly => ReadOnlyWorkspaceMessage,
        _ => "Only Agents and Tenant Admins can make changes."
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

    public RuleResult RequireDataMutation(string action)
    {
        if (user.Role == Roles.Agent || user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail($"Cannot {action}: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role switch
        {
            Roles.BranchManager => $"Cannot {action}: Branch Managers have read-only access.",
            Roles.SuperAdmin => $"Cannot {action}: Super Admin cannot access tenant records.",
            _ => $"Cannot {action}: only Agents and Tenant Admins can make changes."
        });
    }

    public RuleResult RequireTenantAdmin(string action)
    {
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
        var mutation = RequireDataMutation(action);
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

    public RuleResult CanPlotParcel()
    {
        if (user.Role is Roles.Agent or Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail("Cannot plot a parcel: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        return ParcelMutationRefusal("plot parcels");
    }

    public RuleResult CanEditParcel(Parcel parcel)
        => CanEditParcel(parcel.AssignedStaffId);

    public RuleResult CanEditParcel(Guid? assignedStaffId)
    {
        if (user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail("Cannot edit this parcel: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        if (user.Role == Roles.Agent)
        {
            if (user.UserId is not { } staffId)
                return RuleResult.Fail("Cannot edit this parcel: your staff account could not be identified. Sign in again.");
            if (assignedStaffId != staffId)
                return RuleResult.Fail("Cannot edit this parcel: Agents may edit only parcels assigned to them.");
            return RequireWritableWorkspace();
        }

        return ParcelMutationRefusal("edit parcels");
    }

    public RuleResult CanChangeParcelPrice() => RequireParcelAdminAction("change parcel prices");

    public RuleResult CanReassignParcel() => RequireParcelAdminAction("reassign parcels");

    public RuleResult CanArchiveParcel() => RequireParcelAdminAction("archive parcels");

    public bool IsAgentAssignedToAnotherStaff(Guid? assignedStaffId) =>
        user.Role == Roles.Agent && assignedStaffId is { } staffId && staffId != user.UserId;

    public RuleResult CanEditContact(Guid? assignedStaffId)
    {
        if (user.Role == Roles.TenantAdmin)
        {
            if (user.UserId is null)
                return RuleResult.Fail("Cannot edit this contact: your staff account could not be identified. Sign in again.");
            return RequireWritableWorkspace();
        }

        if (user.Role == Roles.Agent)
        {
            if (user.UserId is not { } staffId)
                return RuleResult.Fail("Cannot edit this contact: your staff account could not be identified. Sign in again.");
            if (assignedStaffId != staffId)
                return RuleResult.Fail("Agents may edit only contacts assigned to them.");
            return RequireWritableWorkspace();
        }

        return RuleResult.Fail(user.Role switch
        {
            Roles.BranchManager => "Branch Managers cannot edit contacts.",
            Roles.SuperAdmin => "Super Admin cannot access tenant records.",
            _ => "Only Agents and Tenant Admins can edit contacts."
        });
    }

    public Guid? CurrentStaffId => user.UserId;
    public Guid? CurrentBranchId => user.BranchId;
    public bool IsAgent => user.Role == Roles.Agent;

    private RuleResult ParcelMutationRefusal(string action) =>
        RuleResult.Fail(user.Role switch
        {
            Roles.BranchManager => $"Cannot {action}: Branch Managers have read-only access.",
            Roles.SuperAdmin => $"Cannot {action}: Super Admin cannot access tenant records.",
            _ => $"Cannot {action}: only Agents and Tenant Admins can make changes."
        });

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
            Roles.BranchManager => $"Cannot {action}: Branch Managers have read-only access.",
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
