using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Services.Intelligence;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Tenancy;

namespace WayPlot.infrastructure.Repositories;

/// <summary>
/// Loads every deal, lead, commission and referral bonus the dashboard aggregates. It is the only
/// place in the app that reads these tables without a display cap, and it applies the caller's
/// TenantDataScope in SQL before any row is materialised.
/// </summary>
internal sealed class BusinessIntelligenceQueries(ITenantDbContextFactory factory, TenantSession session)
    : IBusinessIntelligenceQueries
{
    public async Task<BiRecords> LoadAsync(TenantDataScope scope)
    {
        await using var db = factory.Create(session.ConnectionString);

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
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Contact)
            .Include(commission => commission.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Parcel);
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } commissionBranchId)
            commissions = commissions.Where(commission => commission.BranchId == commissionBranchId);

        IQueryable<ReferralBonus> bonuses = db.ReferralBonuses.AsNoTracking()
            .Include(bonus => bonus.Deal).ThenInclude(deal => deal.Lead).ThenInclude(lead => lead.Contact);
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } bonusBranchId)
            bonuses = bonuses.Where(bonus => bonus.BranchId == bonusBranchId);

        IQueryable<Staff> staff = db.Staffs.AsNoTracking();
        if (scope.Kind == TenantDataScopeKind.Branch && scope.BranchId is { } staffBranchId)
            staff = staff.Where(member => member.BranchId == staffBranchId);

        return new BiRecords(
            await deals.ToListAsync(),
            await leads.ToListAsync(),
            await commissions.ToListAsync(),
            await bonuses.ToListAsync(),
            scope.Kind == TenantDataScopeKind.Agent ? [] : await staff.ToListAsync());
    }
}
