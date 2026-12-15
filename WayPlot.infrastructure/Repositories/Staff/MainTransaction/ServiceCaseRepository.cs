using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.MainTransaction;
internal sealed class ServiceCaseRepository(TenantDbContext db) : IServiceCaseRepository
{
    public Task<ServiceCase?> GetAsync(
        Guid id, TenantDataScope scope, Guid? excludedSubjectStaffId = null) =>
        ApplyScope(db, db.ServiceCases
                .Include(serviceCase => serviceCase.Contact)
                .Include(serviceCase => serviceCase.Owner)
                .Include(serviceCase => serviceCase.Parcel)
                .Include(serviceCase => serviceCase.Lead)
                .Include(serviceCase => serviceCase.Deal), scope, excludedSubjectStaffId)
            .FirstOrDefaultAsync(serviceCase => serviceCase.Id == id && serviceCase.ArchivedAtUtc == null);

    public async Task<IReadOnlyList<ServiceCase>> ListByContactAsync(
        Guid contactId, TenantDataScope scope, Guid? excludedSubjectStaffId = null) =>
        await ApplyScope(db, db.ServiceCases.AsNoTracking()
                .Include(serviceCase => serviceCase.Contact)
                .Include(serviceCase => serviceCase.Owner)
                .Include(serviceCase => serviceCase.Parcel)
                .Include(serviceCase => serviceCase.Lead)
                .Include(serviceCase => serviceCase.Deal)
                .Where(serviceCase => serviceCase.ContactId == contactId && serviceCase.ArchivedAtUtc == null),
                scope, excludedSubjectStaffId)
            .OrderByDescending(serviceCase => serviceCase.OccurredAtUtc)
            .ThenByDescending(serviceCase => serviceCase.Id)
            .ToListAsync();

    public async Task<IReadOnlyList<ServiceCase>> ListByOwnerAsync(
        Guid ownerId, TenantDataScope scope, Guid? excludedSubjectStaffId = null) =>
        await ApplyScope(db, db.ServiceCases.AsNoTracking()
                .Include(serviceCase => serviceCase.Contact)
                .Include(serviceCase => serviceCase.Owner)
                .Include(serviceCase => serviceCase.Parcel)
                .Include(serviceCase => serviceCase.Lead)
                .Include(serviceCase => serviceCase.Deal)
                .Where(serviceCase => serviceCase.OwnerId == ownerId && serviceCase.ArchivedAtUtc == null),
                scope, excludedSubjectStaffId)
            .OrderByDescending(serviceCase => serviceCase.OccurredAtUtc)
            .ThenByDescending(serviceCase => serviceCase.Id)
            .ToListAsync();

    public async Task<IReadOnlyList<ServiceCase>> ListOpenComplaintsAsync(
        TenantDataScope scope, Guid? excludedSubjectStaffId = null) =>
        await ApplyScope(db, db.ServiceCases.AsNoTracking()
                .Include(serviceCase => serviceCase.Contact)
                .Include(serviceCase => serviceCase.Owner)
                .Include(serviceCase => serviceCase.Parcel)
                .Where(serviceCase => serviceCase.Kind == ServiceCaseKind.Complaint
                    && serviceCase.Status != ServiceCaseStatus.Resolved
                    && serviceCase.ArchivedAtUtc == null),
                scope, excludedSubjectStaffId)
            .OrderBy(serviceCase => serviceCase.OccurredAtUtc)
            .ThenBy(serviceCase => serviceCase.Id)
            .ToListAsync();

    public async Task<IReadOnlyList<ServiceCase>> ListArchivedAsync(
        TenantDataScope scope, Guid? excludedSubjectStaffId = null) =>
        await ApplyScope(db, db.ServiceCases.AsNoTracking()
                .Include(serviceCase => serviceCase.Contact)
                .Include(serviceCase => serviceCase.Owner)
                .Include(serviceCase => serviceCase.Parcel)
                .Where(serviceCase => serviceCase.ArchivedAtUtc != null),
                scope, excludedSubjectStaffId)
            .OrderByDescending(serviceCase => serviceCase.ArchivedAtUtc)
            .Take(200)
            .ToListAsync();

    public void Add(ServiceCase serviceCase) => db.ServiceCases.Add(serviceCase);

    internal static IQueryable<ServiceCase> ApplyScope(
        TenantDbContext db,
        IQueryable<ServiceCase> query,
        TenantDataScope scope,
        Guid? excludedSubjectStaffId)
    {
        if (excludedSubjectStaffId is { } excludedId)
            query = query.Where(serviceCase => serviceCase.SubjectStaffId != excludedId);

        return scope.Kind switch
        {
            TenantDataScopeKind.Agent when scope.StaffId is { } staffId =>
                query.Where(serviceCase =>
                    (serviceCase.ContactId != null && db.Contacts.Any(contact =>
                        contact.Id == serviceCase.ContactId
                        && (contact.AssignedStaffId == staffId
                            || db.Leads.Any(lead => lead.ContactId == contact.Id
                                && lead.AssignedStaffId == staffId))))
                    || (serviceCase.OwnerId != null && db.Parcels.Any(parcel =>
                        parcel.OwnerId == serviceCase.OwnerId && parcel.AssignedStaffId == staffId))),
            TenantDataScopeKind.Branch when scope.BranchId is { } branchId =>
                query.Where(serviceCase =>
                    (serviceCase.ContactId != null && db.Contacts.Any(contact =>
                        contact.Id == serviceCase.ContactId
                        && (contact.BranchId == branchId
                            || db.Leads.Any(lead => lead.ContactId == contact.Id && lead.BranchId == branchId))))
                    || (serviceCase.OwnerId != null && db.Parcels.Any(parcel =>
                        parcel.OwnerId == serviceCase.OwnerId && parcel.BranchId == branchId))),
            _ => query
        };
    }
}
