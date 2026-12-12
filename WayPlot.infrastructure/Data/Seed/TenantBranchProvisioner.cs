using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Common;
using WayPlot.domain.Master;

namespace WayPlot.infrastructure.Data.Seed;

public sealed record BranchProvisionResult(int BranchesEnsured, int AssignmentsSet);

/// <summary>Idempotently ensures the Tier C demo branches without overwriting staff assignments.</summary>
public static class TenantBranchProvisioner
{
    public static async Task<BranchProvisionResult> EnsureTierCAsync(
        TenantDbContext db,
        CancellationToken ct = default)
    {
        var manager = await FindStaffAsync(db, "mgr.mandaluyong.c", ct);
        var ana = await FindStaffAsync(db, "ana.c", ct);
        var ben = await FindStaffAsync(db, "ben.c", ct);

        // Non-demo Tier C workspaces (such as newly approved registrations) have no demo logins
        // and create their own branches via Branches & splits; never inject demo branches or fail.
        if (manager is null && ana is null)
            return new BranchProvisionResult(0, 0);

        if (manager is null || ana is null)
            throw new InvalidOperationException(
                "Tier C demo branch provisioning requires Staff rows for both mgr.mandaluyong.c and ana.c.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var branches = await db.Branches.IgnoreQueryFilters().ToListAsync(ct);
        var mandaluyong = FindSingle(branches, "Mandaluyong");
        var antipolo = FindSingle(branches, "Antipolo");
        var ensured = 0;

        if (mandaluyong is null)
        {
            mandaluyong = new Branch { Name = "Mandaluyong" };
            db.Branches.Add(mandaluyong);
            ensured++;
        }
        else if (mandaluyong.IsDeleted)
        {
            mandaluyong.IsDeleted = false;
            ensured++;
        }

        if (antipolo is null)
        {
            antipolo = new Branch { Name = "Antipolo" };
            db.Branches.Add(antipolo);
            ensured++;
        }
        else if (antipolo.IsDeleted)
        {
            antipolo.IsDeleted = false;
            ensured++;
        }

        if (ensured > 0)
            await db.SaveChangesAsync(ct);

        var assignmentsSet = 0;
        foreach (var staff in new[] { manager, ana })
        {
            if (staff.BranchId is null)
            {
                staff.BranchId = mandaluyong.Id;
                assignmentsSet++;
            }
            else if (staff.BranchId != mandaluyong.Id)
            {
                throw new InvalidOperationException(
                    $"Tier C branch provisioning will not overwrite {staff.Username}'s existing BranchId {staff.BranchId}. Assign the staff member to Mandaluyong explicitly.");
            }
        }

        if (ben is not null && ben.BranchId is null)
        {
            ben.BranchId = antipolo.Id;
            assignmentsSet++;
        }

        if (assignmentsSet > 0)
            await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return new BranchProvisionResult(ensured, assignmentsSet);
    }

    private static Branch? FindSingle(IEnumerable<Branch> branches, string name)
    {
        var matches = branches.Where(branch =>
            string.Equals(branch.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count > 1)
            throw new InvalidOperationException($"Multiple tenant Branches rows exist for {name}.");
        return matches.SingleOrDefault();
    }

    private static Task<Staff?> FindStaffAsync(
        TenantDbContext db,
        string username,
        CancellationToken ct) =>
        db.Staffs.IgnoreQueryFilters().SingleOrDefaultAsync(
            staff => staff.Username == username && !staff.IsDeleted,
            ct);
}
