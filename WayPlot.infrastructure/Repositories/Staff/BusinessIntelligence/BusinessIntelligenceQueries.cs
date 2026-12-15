using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.infrastructure.Repositories.Staff.MainTransaction;

namespace WayPlot.infrastructure.Repositories.Staff.BusinessIntelligence;

/// <summary>
/// Loads every deal, lead, commission and referral bonus the dashboard aggregates. It is the only
/// place in the app that reads these tables without a display cap, and it applies the caller's
/// TenantDataScope in SQL before any row is materialised.
/// </summary>
internal sealed class BusinessIntelligenceQueries(ITenantDbContextFactory factory, TenantSession session)
    : IBusinessIntelligenceQueries
{
    public Task<BiRecords> LoadAsync(
        TenantDataScope scope, Guid? caseAgentFilter = null, Guid? excludedCaseSubjectStaffId = null) =>
        LoadCoreAsync(factory, session.ConnectionString, scope, caseAgentFilter, excludedCaseSubjectStaffId);

    internal static async Task<BiRecords> LoadCoreAsync(
        ITenantDbContextFactory factory,
        string connectionString,
        TenantDataScope scope,
        Guid? caseAgentFilter = null,
        Guid? excludedCaseSubjectStaffId = null)
    {
        await using var db = factory.Create(connectionString);

        IQueryable<Deal> deals = db.Deals.AsNoTracking()
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(deal => deal.Lead).ThenInclude(lead => lead.Parcel)
            .Include(deal => deal.Contact)
            .Include(deal => deal.Parcel)
            .Include(deal => deal.Payments);
        if (scope.Kind == TenantDataScopeKind.Agent && scope.StaffId is { } dealStaffId)
            deals = deals.Where(deal => deal.AgentStaffId == dealStaffId);
        else if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } dealBranchId)
            deals = deals.Where(deal => deal.BranchId == dealBranchId);

        IQueryable<Lead> leads = db.Leads.AsNoTracking()
            .Include(lead => lead.Contact)
            .Include(lead => lead.Parcel);
        if (scope.Kind == TenantDataScopeKind.Agent && scope.StaffId is { } leadStaffId)
            leads = leads.Where(lead => lead.AssignedStaffId == leadStaffId);
        else if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } leadBranchId)
            leads = leads.Where(lead => lead.BranchId == leadBranchId);

        IQueryable<Commission> commissions = db.Commissions.AsNoTracking()
            .Include(commission => commission.RecipientStaff)
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Parcel);
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } commissionBranchId)
            commissions = commissions.Where(commission => commission.Deal.BranchId == commissionBranchId);

        IQueryable<ReferralBonus> bonuses = db.ReferralBonuses.AsNoTracking()
            .Include(bonus => bonus.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Contact);
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } bonusBranchId)
            bonuses = bonuses.Where(bonus => bonus.Deal.BranchId == bonusBranchId);

        IQueryable<global::WayPlot.domain.Entities.Staff> staff = db.Staffs.AsNoTracking();
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } staffBranchId)
            staff = staff.Where(member => member.BranchId == staffBranchId);

        // Archived cases are cleared from the workspace, so the dashboard counts what the screens show.
        IQueryable<ServiceCase> cases = db.ServiceCases.AsNoTracking()
            .Where(serviceCase => serviceCase.ArchivedAtUtc == null)
            .Include(serviceCase => serviceCase.Contact)
            .Include(serviceCase => serviceCase.Owner)
            .Include(serviceCase => serviceCase.Parcel)
            .Include(serviceCase => serviceCase.Lead)
            .Include(serviceCase => serviceCase.Deal);
        cases = ServiceCaseRepository.ApplyScope(db, cases, scope, excludedCaseSubjectStaffId);
        if (caseAgentFilter is { } agentId)
            cases = ServiceCaseRepository.ApplyScope(
                db, cases, new TenantDataScope(TenantDataScopeKind.Agent, StaffId: agentId), null);
        var serviceCases = await cases.ToListAsync();
        var caseContactIds = serviceCases
            .Where(serviceCase => serviceCase.ContactId is not null)
            .Select(serviceCase => serviceCase.ContactId!.Value)
            .Distinct()
            .ToList();
        var caseOwnerIds = serviceCases
            .Where(serviceCase => serviceCase.OwnerId is not null)
            .Select(serviceCase => serviceCase.OwnerId!.Value)
            .Distinct()
            .ToList();
        var leadAssignments = await db.Leads.AsNoTracking()
            .Where(lead => caseContactIds.Contains(lead.ContactId) && lead.AssignedStaffId != null)
            .Select(lead => new { lead.ContactId, lead.AssignedStaffId })
            .ToListAsync();
        var ownerAssignments = await db.Parcels.AsNoTracking()
            .Where(parcel => caseOwnerIds.Contains(parcel.OwnerId) && parcel.AssignedStaffId != null)
            .Select(parcel => new { parcel.OwnerId, parcel.AssignedStaffId })
            .ToListAsync();
        var leadAgents = leadAssignments
            .GroupBy(item => item.ContactId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.AssignedStaffId!.Value).ToHashSet());
        var ownerAgents = ownerAssignments
            .GroupBy(item => item.OwnerId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.AssignedStaffId!.Value).ToHashSet());

        var scopedServiceCases = serviceCases.Select(serviceCase =>
        {
            var assignedStaffIds = new HashSet<Guid>();
            if (serviceCase.Contact?.AssignedStaffId is { } contactStaffId)
                assignedStaffIds.Add(contactStaffId);
            if (serviceCase.Lead?.AssignedStaffId is { } leadStaffId)
                assignedStaffIds.Add(leadStaffId);
            if (serviceCase.Parcel?.AssignedStaffId is { } parcelStaffId)
                assignedStaffIds.Add(parcelStaffId);
            if (serviceCase.Deal?.AgentStaffId is { } dealStaffId)
                assignedStaffIds.Add(dealStaffId);
            if (serviceCase.ContactId is { } contactId && leadAgents.TryGetValue(contactId, out var agents))
                assignedStaffIds.UnionWith(agents);
            if (serviceCase.OwnerId is { } ownerId && ownerAgents.TryGetValue(ownerId, out var ownerStaff))
                assignedStaffIds.UnionWith(ownerStaff);
            return new BiServiceCase(serviceCase, assignedStaffIds);
        }).ToList();

        // A deleted campaign keeps Status = Deleted and stays inside the soft-delete filter on
        // purpose: the dashboard reports why a campaign was removed, so the row must still be read.
        // The old archived rows (IsDeleted) are included so nothing disappears from the report.
        IQueryable<Campaign> deletedCampaigns = db.Campaigns.IgnoreQueryFilters()
            .AsNoTracking()
            .Where(campaign => (campaign.Status == CampaignStatus.Deleted || campaign.IsDeleted)
                && campaign.DeletionReason != null);
        if (scope.Kind == TenantDataScopeKind.Agent && scope.StaffId is { } campaignStaffId)
            deletedCampaigns = deletedCampaigns.Where(campaign => campaign.CreatedByStaffId == campaignStaffId);
        else if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } campaignBranchId)
            deletedCampaigns = deletedCampaigns.Where(campaign => campaign.BranchId == campaignBranchId);

        // Campaigns with a goal, so the dashboard can show what each one achieved. A deleted campaign
        // keeps its row and its goal, so its result stays on the board after it is gone.
        IQueryable<Campaign> goalCampaigns = db.Campaigns
            .AsNoTracking()
            .Where(campaign => campaign.GoalMetric != null);
        if (scope.Kind == TenantDataScopeKind.Agent && scope.StaffId is { } goalStaffId)
            goalCampaigns = goalCampaigns.Where(campaign => campaign.CreatedByStaffId == goalStaffId);
        else if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } goalBranchId)
            goalCampaigns = goalCampaigns.Where(campaign => campaign.BranchId == goalBranchId);

        IQueryable<Branch> branches = db.Branches.AsNoTracking().OrderBy(branch => branch.Name);
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } singleBranchId)
            branches = branches.Where(branch => branch.Id == singleBranchId);

        return new BiRecords(
            await deals.ToListAsync(),
            await leads.ToListAsync(),
            await commissions.ToListAsync(),
            await bonuses.ToListAsync(),
            scope.Kind == TenantDataScopeKind.Agent ? [] : await staff.ToListAsync())
        {
            ServiceCases = scopedServiceCases,
            DeletedCampaigns = await deletedCampaigns.ToListAsync(),
            Campaigns = await goalCampaigns.ToListAsync(),
            Branches = scope.Kind == TenantDataScopeKind.Agent ? [] : await branches.ToListAsync()
        };
    }
}
