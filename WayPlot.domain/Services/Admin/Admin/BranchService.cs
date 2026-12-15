using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;

namespace WayPlot.domain.Services.Admin.Admin;

/// <summary>
/// Tier C Branching service: branch lifecycle (create, rename, deactivate), per-branch commission
/// splits, and branch agent/parcel roster views. Tenant Admins manage all branches and splits;
/// Branch Managers view their own branch read-only; Agents and Super Admin are refused.
/// </summary>
public sealed class BranchService(
    ITenantUnitOfWorkFactory uowFactory,
    ICurrentUser user,
    TenantAccessPolicy access,
    ITenantFeatures features,
    IClock clock,
    IDomainEventDispatcher events) : IBranchService
{
    public const int NameMaxLength = 80;
    public const string TierCOnlyMessage = "Branches and commission splits are available only in Tier C.";
    public const string OwnerOnlyMessage = "Only the Tenant Admin can manage branches and commission splits.";

    public bool CanManageBranches => features.Branching && access.IsTenantAdmin && access.CanMutateData && !user.ReadOnly;

    public string? ManageUnavailableReason =>
        !features.Branching ? TierCOnlyMessage
        : user.Role == Roles.BranchManager ? OwnerOnlyMessage
        : user.Role != Roles.TenantAdmin ? OwnerOnlyMessage
        : user.ReadOnly && !user.IsSystemOperation ? TenantAccessPolicy.ReadOnlyWorkspaceMessage
        : null;

    public async Task<ServiceResult<IReadOnlyList<BranchSummaryItem>>> ListAsync()
    {
        var readGate = RequireBranchRead();
        if (!readGate.Ok)
            return ServiceResult<IReadOnlyList<BranchSummaryItem>>.Fail(readGate.Message);

        var scope = readGate.Value;
        await using var uow = uowFactory.Create();
        var branches = await uow.Branches.ListAsync();
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } ownBranchId)
            branches = branches.Where(branch => branch.Id == ownBranchId).ToList();

        var splits = (await uow.Branches.ListSplitsAsync()).ToDictionary(split => split.BranchId);
        var staff = await uow.Staff.ListAsync(scope);
        var parcels = await uow.Parcels.ListVisibleToAsync(scope);
        var leads = await uow.Leads.ListAsync(null, null, scope: scope);

        var items = branches
            .Select(branch => BuildSummary(branch, splits.GetValueOrDefault(branch.Id), staff, parcels, leads))
            .ToList();
        return ServiceResult<IReadOnlyList<BranchSummaryItem>>.Success(items);
    }

    public async Task<ServiceResult<BranchDetailDto>> GetDetailAsync(Guid branchId)
    {
        var readGate = RequireBranchRead();
        if (!readGate.Ok)
            return ServiceResult<BranchDetailDto>.Fail(readGate.Message);

        var scope = readGate.Value;
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId != branchId)
            return ServiceResult<BranchDetailDto>.Fail(
                "That branch was not found or is outside your access scope.");

        await using var uow = uowFactory.Create();
        var branch = await uow.Branches.GetAsync(branchId);
        if (branch is null)
            return ServiceResult<BranchDetailDto>.Fail("That branch was not found.");

        var split = await uow.Branches.GetSplitAsync(branchId);
        var branchScope = new TenantDataScope(TenantDataScopeKind.Branch, BranchId: branchId);
        var staff = await uow.Staff.ListAsync(branchScope);
        var parcels = await uow.Parcels.ListVisibleToAsync(branchScope);
        var leads = await uow.Leads.ListAsync(null, null, scope: branchScope);

        var summary = BuildSummary(branch, split, staff, parcels, leads);
        var staffNames = staff.ToDictionary(member => member.Id, member => member.FullName);

        var agents = staff
            .OrderByDescending(member => member.Role == Roles.BranchManager)
            .ThenBy(member => member.FullName, StringComparer.OrdinalIgnoreCase)
            .Select(member => new BranchAgentItem(
                member.Id,
                member.FullName,
                member.Username,
                member.Role,
                member.IsActive,
                leads.Count(lead => lead.AssignedStaffId == member.Id
                    && lead.Stage is not (LeadStage.Closed or LeadStage.Lost)),
                parcels.Count(parcel => parcel.AssignedStaffId == member.Id)))
            .ToList();

        var branchParcels = parcels
            .OrderBy(parcel => parcel.Label, StringComparer.OrdinalIgnoreCase)
            .Select(parcel => new BranchParcelItem(
                parcel.Id,
                parcel.Label,
                parcel.Status,
                parcel.AssignedStaffId is { } assignedId && staffNames.TryGetValue(assignedId, out var name)
                    ? name : null,
                parcel.Price))
            .ToList();

        return ServiceResult<BranchDetailDto>.Success(new BranchDetailDto(summary, agents, branchParcels));
    }

    public async Task<ServiceResult<BranchSummaryItem>> CreateAsync(CreateBranchRequest request)
    {
        var permission = RequireBranchManage("create a branch");
        if (!permission.Ok)
            return ServiceResult<BranchSummaryItem>.Fail(permission.Message);

        var cleanName = ValidateName(request.Name);
        if (!cleanName.Ok || cleanName.Value is null)
            return ServiceResult<BranchSummaryItem>.Fail(cleanName.Message);

        await using var uow = uowFactory.Create();
        if (await uow.Branches.NameExistsAsync(cleanName.Value))
            return ServiceResult<BranchSummaryItem>.Fail("A branch with that name already exists.");

        var branch = new Branch { Name = cleanName.Value };
        try
        {
            await uow.ExecuteInTransactionAsync(async () =>
            {
                uow.Branches.Add(branch);
                await uow.SaveAsync();
            });
        }
        catch (BranchNameConflictException)
        {
            return ServiceResult<BranchSummaryItem>.Fail("A branch with that name already exists.");
        }

        await events.DispatchAsync(new BranchChanged(branch.Id, clock.UtcNow));
        var summary = new BranchSummaryItem(
            branch.Id, branch.Name, null, 0, 0, 0, null, null, null, branch.Version, null);
        return ServiceResult<BranchSummaryItem>.Success(summary, "Branch created.");
    }

    public async Task<ServiceResult<BranchSummaryItem>> RenameAsync(Guid branchId, RenameBranchRequest request)
    {
        var permission = RequireBranchManage("rename a branch");
        if (!permission.Ok)
            return ServiceResult<BranchSummaryItem>.Fail(permission.Message);

        var cleanName = ValidateName(request.Name);
        if (!cleanName.Ok || cleanName.Value is null)
            return ServiceResult<BranchSummaryItem>.Fail(cleanName.Message);

        await using var uow = uowFactory.Create();
        var branch = await uow.Branches.GetAsync(branchId);
        if (branch is null)
            return ServiceResult<BranchSummaryItem>.Fail("That branch was not found.");
        if (branch.Version != request.ExpectedVersion)
            return ServiceResult<BranchSummaryItem>.Fail("The branch changed concurrently. Reload and try again.");
        if (await uow.Branches.NameExistsAsync(cleanName.Value, exceptBranchId: branchId))
            return ServiceResult<BranchSummaryItem>.Fail("A branch with that name already exists.");

        if (!string.Equals(branch.Name, cleanName.Value, StringComparison.Ordinal))
        {
            branch.Name = cleanName.Value;
            try
            {
                await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
            }
            catch (BranchConcurrencyConflictException)
            {
                return ServiceResult<BranchSummaryItem>.Fail("The branch changed concurrently. Reload and try again.");
            }
            catch (BranchNameConflictException)
            {
                return ServiceResult<BranchSummaryItem>.Fail("A branch with that name already exists.");
            }

            await events.DispatchAsync(new BranchChanged(branch.Id, clock.UtcNow));
        }

        var summary = await LoadSummaryAsync(uow, branch);
        return ServiceResult<BranchSummaryItem>.Success(summary, "Branch renamed.");
    }

    public async Task<ServiceResult<bool>> DeactivateAsync(Guid branchId, DeactivateBranchRequest request)
    {
        var permission = RequireBranchManage("deactivate a branch");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var branch = await uow.Branches.GetAsync(branchId);
        if (branch is null)
            return ServiceResult<bool>.Fail("That branch was not found.");
        if (branch.Version != request.ExpectedVersion)
            return ServiceResult<bool>.Fail("The branch changed concurrently. Reload and try again.");

        var branchScope = new TenantDataScope(TenantDataScopeKind.Branch, BranchId: branchId);
        var activeStaff = (await uow.Staff.ListAsync(branchScope)).Count(member => member.IsActive);
        var liveParcels = (await uow.Parcels.ListVisibleToAsync(branchScope)).Count;
        var openLeads = (await uow.Leads.ListAsync(null, null, scope: branchScope))
            .Count(lead => lead.Stage is not (LeadStage.Closed or LeadStage.Lost));
        var activeDeals = (await uow.Deals.ListAsync(null, branchId))
            .Count(deal => deal.IsActive);

        if (activeStaff > 0 || liveParcels > 0 || openLeads > 0 || activeDeals > 0)
        {
            var blockers = new List<string>();
            if (activeStaff > 0) blockers.Add($"{activeStaff} active staff member(s)");
            if (liveParcels > 0) blockers.Add($"{liveParcels} parcel(s)");
            if (openLeads > 0) blockers.Add($"{openLeads} open lead(s)");
            if (activeDeals > 0) blockers.Add($"{activeDeals} active deal(s)");
            return ServiceResult<bool>.Fail(
                $"Move this branch's records first: {string.Join(", ", blockers)} still point to {branch.Name}.");
        }

        var split = await uow.Branches.GetSplitAsync(branchId);
        branch.IsDeleted = true;
        if (split is not null)
            split.IsDeleted = true;

        try
        {
            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
        }
        catch (BranchConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("The branch changed concurrently. Reload and try again.");
        }

        await events.DispatchAsync(new BranchChanged(branch.Id, clock.UtcNow));
        return ServiceResult<bool>.Success(true, "Branch deactivated.");
    }

    public async Task<ServiceResult<BranchSummaryItem>> SaveSplitAsync(
        Guid branchId, SaveBranchSplitRequest request)
    {
        var permission = RequireBranchManage("save a branch commission split");
        if (!permission.Ok)
            return ServiceResult<BranchSummaryItem>.Fail(permission.Message);

        var splitCheck = ValidateSplit(request.CompanyPercent, request.BranchPercent, request.AgentPercent);
        if (!splitCheck.Ok)
            return ServiceResult<BranchSummaryItem>.Fail(splitCheck.Message);

        await using var uow = uowFactory.Create();
        var branch = await uow.Branches.GetAsync(branchId);
        if (branch is null)
            return ServiceResult<BranchSummaryItem>.Fail("That branch was not found.");

        var existing = await uow.Branches.GetSplitAsync(branchId);
        if (existing is null)
        {
            if (request.ExpectedVersion is > 0)
                return ServiceResult<BranchSummaryItem>.Fail("The branch split changed concurrently. Reload and try again.");
            uow.Branches.AddSplit(new BranchCommissionSplit
            {
                BranchId = branchId,
                CompanyPercent = request.CompanyPercent,
                BranchPercent = request.BranchPercent,
                AgentPercent = request.AgentPercent
            });
        }
        else
        {
            if (request.ExpectedVersion is { } expected && existing.Version != expected)
                return ServiceResult<BranchSummaryItem>.Fail("The branch split changed concurrently. Reload and try again.");
            existing.CompanyPercent = request.CompanyPercent;
            existing.BranchPercent = request.BranchPercent;
            existing.AgentPercent = request.AgentPercent;
        }

        try
        {
            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
        }
        catch (BranchConcurrencyConflictException)
        {
            return ServiceResult<BranchSummaryItem>.Fail("The branch split changed concurrently. Reload and try again.");
        }

        await events.DispatchAsync(new BranchChanged(branch.Id, clock.UtcNow));
        var summary = await LoadSummaryAsync(uow, branch);
        return ServiceResult<BranchSummaryItem>.Success(summary, "Branch commission split saved.");
    }

    public async Task<ServiceResult<bool>> TransferParcelBranchAsync(
        Guid sourceBranchId, TransferParcelBranchRequest request)
    {
        var permission = RequireBranchManage("transfer a parcel to another branch");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        if (sourceBranchId == request.TargetBranchId)
            return ServiceResult<bool>.Fail("Choose a different target branch.");

        await using var uow = uowFactory.Create();
        var targetBranch = await uow.Branches.GetAsync(request.TargetBranchId);
        if (targetBranch is null)
            return ServiceResult<bool>.Fail("The target branch was not found.");

        var parcel = await uow.Parcels.GetAsync(request.ParcelId);
        if (parcel is null)
            return ServiceResult<bool>.Fail("That parcel was not found.");
        if (parcel.BranchId != sourceBranchId)
            return ServiceResult<bool>.Fail("That parcel does not belong to the selected branch.");

        if (await uow.Deals.ActiveForParcelExistsAsync(parcel.Id))
            return ServiceResult<bool>.Fail(
                "Cannot transfer a parcel while it has an active or pending deal.");

        if (request.TargetAgentStaffId is { } targetAgentId)
        {
            var agent = await uow.Staff.GetAsync(targetAgentId);
            if (agent is null || !agent.IsActive || agent.Role != Roles.Agent
                || agent.BranchId != request.TargetBranchId)
                return ServiceResult<bool>.Fail("Choose an active Agent assigned to the target branch.");
        }

        var leads = await uow.Leads.ListByParcelAsync(parcel.Id);
        var openLeads = leads
            .Where(lead => lead.Stage is not (LeadStage.Closed or LeadStage.Lost))
            .ToList();

        try
        {
            await uow.ExecuteInTransactionAsync(async () =>
            {
                parcel.BranchId = request.TargetBranchId;
                parcel.AssignedStaffId = request.TargetAgentStaffId;
                uow.Parcels.Touch(parcel);
                foreach (var lead in openLeads)
                {
                    lead.BranchId = request.TargetBranchId;
                    lead.AssignedStaffId = request.TargetAgentStaffId;
                }
                await uow.SaveAsync();
            });
        }
        catch (ParcelConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("The parcel changed concurrently. Reload and try again.");
        }
        catch (BranchConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("The branch changed concurrently. Reload and try again.");
        }

        var now = clock.UtcNow;
        await events.DispatchAsync(new ParcelChanged(parcel.Id, now));
        await events.DispatchAsync(new BranchChanged(request.TargetBranchId, now));
        var leadSuffix = openLeads.Count == 0
            ? string.Empty
            : $" ({openLeads.Count} open lead(s) moved with it)";
        return ServiceResult<bool>.Success(true, $"Transferred {parcel.Label} to {targetBranch.Name}{leadSuffix}.");
    }

    public static RuleResult ValidateSplit(decimal companyPercent, decimal branchPercent, decimal agentPercent)
    {
        if (!ValidPercent(companyPercent) || !ValidPercent(branchPercent) || !ValidPercent(agentPercent))
            return RuleResult.Fail("Each split percentage must be between 0% and 100% with at most 2 decimal places.");

        var total = companyPercent + branchPercent + agentPercent;
        if (total != 100m)
        {
            var diff = Math.Abs(100m - total);
            var totalText = total.ToString("0.##", CultureInfo.InvariantCulture);
            var diffText = diff.ToString("0.##", CultureInfo.InvariantCulture);
            var direction = total < 100m ? $"Add {diffText}%" : $"Remove {diffText}%";
            return RuleResult.Fail($"The split adds up to {totalText}%. {direction} so it totals 100%.");
        }

        return RuleResult.Success();
    }

    private ServiceResult<TenantDataScope> RequireBranchRead()
    {
        if (user.Role == Roles.SuperAdmin)
            return ServiceResult<TenantDataScope>.Fail("Super Admin cannot access tenant branches.");
        if (user.Role is not (Roles.TenantAdmin or Roles.BranchManager))
            return ServiceResult<TenantDataScope>.Fail("Only Tenant Admins and Branch Managers can view branches.");
        if (!features.Branching)
            return ServiceResult<TenantDataScope>.Fail(TierCOnlyMessage);
        return access.GetDataReadScope("branches");
    }

    private RuleResult RequireBranchManage(string action)
    {
        var permission = access.RequireTenantAdmin(action);
        if (!permission.Ok)
            return permission;
        if (!features.Branching)
            return RuleResult.Fail(TierCOnlyMessage);
        return RuleResult.Success();
    }

    private static ServiceResult<string> ValidateName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            return ServiceResult<string>.Fail("Enter a branch name.");
        if (trimmed.Length > NameMaxLength)
            return ServiceResult<string>.Fail($"Branch name must be {NameMaxLength} characters or fewer.");
        return ServiceResult<string>.Success(trimmed);
    }

    private static bool ValidPercent(decimal value) =>
        value >= 0m && value <= 100m && decimal.Round(value, 2) == value;

    private static async Task<BranchSummaryItem> LoadSummaryAsync(ITenantUnitOfWork uow, Branch branch)
    {
        var split = await uow.Branches.GetSplitAsync(branch.Id);
        var scope = new TenantDataScope(TenantDataScopeKind.Branch, BranchId: branch.Id);
        var staff = await uow.Staff.ListAsync(scope);
        var parcels = await uow.Parcels.ListVisibleToAsync(scope);
        var leads = await uow.Leads.ListAsync(null, null, scope: scope);
        return BuildSummary(branch, split, staff, parcels, leads);
    }

    private static BranchSummaryItem BuildSummary(
        Branch branch,
        BranchCommissionSplit? split,
        IReadOnlyList<global::WayPlot.domain.Entities.Staff> staff,
        IReadOnlyList<Parcel> parcels,
        IReadOnlyList<Lead> leads)
    {
        var branchStaff = staff.Where(member => member.BranchId == branch.Id && member.IsActive).ToList();
        var managerName = branchStaff
            .Where(member => member.Role == Roles.BranchManager)
            .OrderBy(member => member.FullName, StringComparer.OrdinalIgnoreCase)
            .Select(member => member.FullName)
            .FirstOrDefault();
        var activeAgents = branchStaff.Count(member => member.Role == Roles.Agent);
        var parcelCount = parcels.Count(parcel => parcel.BranchId == branch.Id);
        var openLeads = leads.Count(lead => lead.BranchId == branch.Id
            && lead.Stage is not (LeadStage.Closed or LeadStage.Lost));

        return new BranchSummaryItem(
            branch.Id,
            branch.Name,
            managerName,
            activeAgents,
            parcelCount,
            openLeads,
            split?.CompanyPercent,
            split?.BranchPercent,
            split?.AgentPercent,
            branch.Version,
            split?.Version);
    }
}
