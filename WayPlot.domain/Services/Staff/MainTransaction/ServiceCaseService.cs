using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Master;

namespace WayPlot.domain.Services.Staff.MainTransaction;

public sealed class ServiceCaseService(
    ITenantUnitOfWorkFactory uowFactory,
    IDomainEventDispatcher events,
    ICurrentUser user,
    IClock clock,
    TenantAccessPolicy access,
    LeadService leads) : IServiceCaseService
{
    public async Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListForPartyAsync(
        Guid? contactId, Guid? ownerId)
    {
        if (contactId is null && ownerId is null)
            return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Fail("Choose a contact or landowner.");
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var hiddenSubject = access.IsAgent ? access.CurrentStaffId : null;
        var found = new List<ServiceCase>();
        if (contactId is { } selectedContactId)
            found.AddRange(await uow.ServiceCases.ListByContactAsync(selectedContactId, scope.Value, hiddenSubject));
        if (ownerId is { } selectedOwnerId)
            found.AddRange(await uow.ServiceCases.ListByOwnerAsync(selectedOwnerId, scope.Value, hiddenSubject));

        var items = found.DistinctBy(serviceCase => serviceCase.Id)
            .OrderByDescending(serviceCase => serviceCase.OccurredAtUtc)
            .ThenByDescending(serviceCase => serviceCase.Id)
            .Select(serviceCase => ToListItem(serviceCase, access.IsBranchManager))
            .ToArray();
        return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Success(items);
    }

    public async Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListOpenComplaintsAsync()
    {
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var found = await uow.ServiceCases.ListOpenComplaintsAsync(
            scope.Value, access.IsAgent ? access.CurrentStaffId : null);
        return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Success(
            found.Select(serviceCase => ToListItem(serviceCase, access.IsBranchManager)).ToArray());
    }

    /// <summary>
    /// The archived feedback and complaints a Tenant Admin can audit, with the reason each was
    /// cleared for. Archived rows are hidden from every working list, so this is the only read that
    /// brings the stored reason back. Tenant Admin only.
    /// </summary>
    public async Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListArchivedCasesAsync()
    {
        var permission = access.RequireTenantAdmin("see archived cases");
        if (!permission.Ok)
            return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Fail(permission.Message);
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Fail(scope.Message);

        try
        {
            await using var uow = uowFactory.Create();
            var rows = await uow.ServiceCases.ListArchivedAsync(scope.Value);
            var archivedByIds = rows
                .Where(row => row.ArchivedByStaffId is not null)
                .Select(row => row.ArchivedByStaffId!.Value)
                .Distinct()
                .ToArray();
            var names = archivedByIds.Length == 0
                ? []
                : (await uow.Staff.ListByIdsAsync(archivedByIds))
                    .GroupBy(staff => staff.Id)
                    .ToDictionary(group => group.Key, group => group.First().FullName);
            return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Success(
                rows.Select(row => ToListItem(row, access.IsBranchManager, names)).ToArray());
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Fail(
                "The archived cases could not be loaded. Check the database connection and try again.");
        }
    }

    public async Task<ServiceResult<ServiceCaseListItem>> RecordAsync(RecordServiceCaseRequest request)
    {
        var permission = access.RequireDataMutation("record a service case");
        if (!permission.Ok)
            return ServiceResult<ServiceCaseListItem>.Fail(permission.Message);
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<ServiceCaseListItem>.Fail(scope.Message);

        if (!Enum.IsDefined(request.Kind) || !Enum.IsDefined(request.Channel))
            return ServiceResult<ServiceCaseListItem>.Fail("Choose a valid case kind and channel.");
        if (request.ContactId is null && request.OwnerId is null)
            return ServiceResult<ServiceCaseListItem>.Fail("Choose a contact or landowner.");

        var summary = request.Summary?.Trim() ?? string.Empty;
        if (summary.Length == 0)
            return ServiceResult<ServiceCaseListItem>.Fail("Enter a case summary.");
        if (summary.Length > 200)
            return ServiceResult<ServiceCaseListItem>.Fail("The summary must be 200 characters or fewer.");
        var details = Clean(request.Details);
        if (details?.Length > 2000)
            return ServiceResult<ServiceCaseListItem>.Fail("Details must be 2000 characters or fewer.");
        if (request.Kind == ServiceCaseKind.Feedback)
        {
            if (request.Rating is null or < 1 or > 5)
                return ServiceResult<ServiceCaseListItem>.Fail("Feedback needs a rating from 1 to 5.");
        }
        else if (request.Rating is not null)
        {
            return ServiceResult<ServiceCaseListItem>.Fail("Only feedback can have a rating.");
        }
        if (request.Kind != ServiceCaseKind.Complaint && request.SubjectStaffId is not null)
            return ServiceResult<ServiceCaseListItem>.Fail("Only a complaint can name a staff member.");

        var occurredAtUtc = request.OccurredAtUtc.Kind == DateTimeKind.Utc
            ? request.OccurredAtUtc
            : request.OccurredAtUtc.ToUniversalTime();
        if (occurredAtUtc == default || occurredAtUtc > clock.UtcNow)
            return ServiceResult<ServiceCaseListItem>.Fail("The case time must be set and cannot be in the future.");

        await using var uow = uowFactory.Create();
        var contact = request.ContactId is { } selectedContactId
            ? await uow.Contacts.GetAsync(selectedContactId, scope.Value)
            : null;
        if (request.ContactId is not null && contact is null)
            return ServiceResult<ServiceCaseListItem>.Fail(
                "That contact was not found or is outside your access scope.");

        Owner? owner = null;
        if (request.OwnerId is { } selectedOwnerId)
        {
            owner = await uow.Owners.GetAsync(selectedOwnerId);
            var visibleOwners = await uow.Owners.ListForVisibleParcelsAsync(scope.Value);
            if (owner is null || visibleOwners.All(item => item.Id != selectedOwnerId))
                return ServiceResult<ServiceCaseListItem>.Fail(
                    "That landowner was not found or is outside your access scope.");
        }

        Lead? lead = null;
        if (request.LeadId is { } leadId)
        {
            if (request.ContactId is null)
                return ServiceResult<ServiceCaseListItem>.Fail("A lead must be linked to its contact.");
            lead = await uow.Leads.GetAsync(leadId, scope.Value);
            if (lead is null)
                return ServiceResult<ServiceCaseListItem>.Fail("That lead was not found or is outside your access scope.");
            if (lead.ContactId != request.ContactId)
                return ServiceResult<ServiceCaseListItem>.Fail("The lead does not belong to this contact.");
        }

        Parcel? parcel = null;
        if (request.ParcelId is { } parcelId)
        {
            parcel = await uow.Parcels.GetAsync(parcelId);
            if (parcel is null)
                return ServiceResult<ServiceCaseListItem>.Fail("That parcel was not found.");
            if (request.OwnerId is { } ownerId && parcel.OwnerId != ownerId)
                return ServiceResult<ServiceCaseListItem>.Fail("The parcel does not belong to this landowner.");
            if (lead is not null && lead.ParcelId != parcelId)
                return ServiceResult<ServiceCaseListItem>.Fail("The parcel does not match the selected lead.");
        }

        Deal? deal = null;
        if (request.DealId is { } dealId)
        {
            if (request.ContactId is null)
                return ServiceResult<ServiceCaseListItem>.Fail("A deal must be linked to its contact.");
            deal = await uow.Deals.GetAsync(dealId);
            if (deal is null || await uow.Leads.GetAsync(deal.LeadId, scope.Value) is null)
                return ServiceResult<ServiceCaseListItem>.Fail("That deal was not found or is outside your access scope.");
            if (deal.ContactId != request.ContactId)
                return ServiceResult<ServiceCaseListItem>.Fail("The deal does not belong to this contact.");
            if (request.LeadId is { } selectedLeadId && deal.LeadId != selectedLeadId)
                return ServiceResult<ServiceCaseListItem>.Fail("The deal does not match the selected lead.");
            if (request.ParcelId is { } selectedParcelId && deal.ParcelId != selectedParcelId)
                return ServiceResult<ServiceCaseListItem>.Fail("The deal does not match the selected parcel.");
        }

        if (request.SubjectStaffId is { } subjectStaffId
            && await uow.Staff.GetAsync(subjectStaffId) is null)
            return ServiceResult<ServiceCaseListItem>.Fail("The staff member was not found.");

        var serviceCase = new ServiceCase
        {
            Kind = request.Kind,
            Status = request.Kind == ServiceCaseKind.Feedback
                ? ServiceCaseStatus.Resolved
                : ServiceCaseStatus.Open,
            ContactId = contact?.Id,
            Contact = contact,
            OwnerId = owner?.Id,
            Owner = owner,
            LeadId = lead?.Id,
            Lead = lead,
            ParcelId = parcel?.Id,
            Parcel = parcel,
            DealId = deal?.Id,
            Deal = deal,
            Channel = request.Channel,
            OccurredAtUtc = occurredAtUtc,
            Summary = summary,
            Details = details,
            Rating = request.Rating,
            RecordedByStaffId = user.UserId!.Value,
            SubjectStaffId = request.SubjectStaffId
        };
        uow.ServiceCases.Add(serviceCase);
        try
        {
            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
        }
        catch (ServiceCaseConcurrencyConflictException)
        {
            return ServiceResult<ServiceCaseListItem>.Fail("The case changed concurrently. Reload and try again.");
        }

        await events.DispatchAsync(new ServiceCaseChanged(
            serviceCase.Id, serviceCase.Kind, serviceCase.Status, clock.UtcNow));
        return ServiceResult<ServiceCaseListItem>.Success(
            ToListItem(serviceCase,
                branchManager: access.IsBranchManager
                    || access.IsAgent && serviceCase.SubjectStaffId == user.UserId),
            "Case recorded.");
    }

    public Task<ServiceResult<bool>> StartReviewAsync(Guid caseId) =>
        ChangeAsync(caseId, access.RequireTenantAdmin("start complaint review"), serviceCase =>
        {
            if (serviceCase.Kind != ServiceCaseKind.Complaint
                || serviceCase.Status != ServiceCaseStatus.Open)
                return "Only an open complaint can start review.";
            serviceCase.Status = ServiceCaseStatus.InReview;
            return null;
        });

    public Task<ServiceResult<bool>> AssignAsync(Guid caseId, Guid staffId) =>
        AssignCoreAsync(caseId, staffId);

    public Task<ServiceResult<bool>> ResolveAsync(Guid caseId, string? note) =>
        ResolveCoreAsync(caseId, note);

    public Task<ServiceResult<bool>> ReopenAsync(Guid caseId) =>
        ChangeAsync(caseId, access.RequireTenantAdmin("reopen a service case"), serviceCase =>
        {
            if (serviceCase.Kind == ServiceCaseKind.Feedback
                || serviceCase.Status != ServiceCaseStatus.Resolved)
                return "Only a resolved inquiry or complaint can be reopened.";
            serviceCase.Status = ServiceCaseStatus.Open;
            serviceCase.ResolvedAtUtc = null;
            serviceCase.ResolvedByStaffId = null;
            return null;
        });

    /// <summary>
    /// Archives one feedback entry or complaint, keeping the row and the reason it was cleared for.
    /// The rule lives in <see cref="ServiceCaseArchiveRules"/> so the card and the server agree.
    /// Tenant Admin only.
    /// </summary>
    public async Task<ServiceResult<bool>> ArchiveCaseAsync(Guid caseId, string reason)
    {
        var permission = access.RequireTenantAdmin("archive a case");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        var note = reason?.Trim() ?? string.Empty;
        if (note.Length < 3)
            return ServiceResult<bool>.Fail("Give a short reason for archiving this case.");
        if (note.Length > 500)
            return ServiceResult<bool>.Fail("The reason must be 500 characters or fewer.");

        await using var uow = uowFactory.Create();
        var serviceCase = await uow.ServiceCases.GetAsync(caseId, scope.Value);
        if (serviceCase is null)
            return ServiceResult<bool>.Fail("That case was not found or is outside your access scope.");
        if (!ServiceCaseArchiveRules.CanArchive(
                serviceCase.Kind, serviceCase.Status, serviceCase.Deal?.Status))
            return ServiceResult<bool>.Fail(ServiceCaseArchiveRules.Refusal(serviceCase.Kind));

        serviceCase.ArchivedAtUtc = clock.UtcNow;
        serviceCase.ArchivedByStaffId = user.UserId;
        serviceCase.ArchiveReason = note;
        return await SaveChangedAsync(uow, serviceCase, "Case archived.");
    }

    public async Task<ServiceResult<Guid>> ConvertInquiryToLeadAsync(
        Guid caseId, Guid parcelId, string? note = null)
    {
        var permission = access.RequireOperationalMutation("convert an inquiry to a lead");
        if (!permission.Ok)
            return ServiceResult<Guid>.Fail(permission.Message);
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<Guid>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var serviceCase = await uow.ServiceCases.GetAsync(
            caseId, scope.Value, access.IsAgent ? access.CurrentStaffId : null);
        if (serviceCase is null)
            return ServiceResult<Guid>.Fail("That case was not found or is outside your access scope.");
        if (serviceCase.Kind != ServiceCaseKind.Inquiry || serviceCase.Status != ServiceCaseStatus.Open)
            return ServiceResult<Guid>.Fail("Only an open inquiry can be converted to a lead.");
        if (serviceCase.ContactId is not { } contactId)
            return ServiceResult<Guid>.Fail("Only a contact inquiry can be converted to a lead.");
        if (access.IsAgent && serviceCase.RecordedByStaffId != user.UserId)
            return ServiceResult<Guid>.Fail("Agents may convert only inquiries they recorded.");

        var resolutionNote = Clean(note) ?? "Converted to a lead.";
        if (resolutionNote.Length > 1000)
            return ServiceResult<Guid>.Fail("The resolution note must be 1000 characters or fewer.");
        var leadResult = await leads.AddLeadForContactAsync(
            uow, contactId, parcelId, resolutionNote, serviceCase.AssignedToStaffId);
        if (!leadResult.Ok)
            return ServiceResult<Guid>.Fail(leadResult.Message);
        var leadId = leadResult.Value;

        serviceCase.LeadId = leadId;
        serviceCase.Status = ServiceCaseStatus.Resolved;
        serviceCase.ResolutionNote = resolutionNote;
        serviceCase.ResolvedAtUtc = clock.UtcNow;
        serviceCase.ResolvedByStaffId = user.UserId;
        try
        {
            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
        }
        catch (ServiceCaseConcurrencyConflictException)
        {
            return ServiceResult<Guid>.Fail("The case changed concurrently. Reload and try again.");
        }
        catch (DealLifecycleConcurrencyConflictException)
        {
            return ServiceResult<Guid>.Fail("The lead changed concurrently. Reload and try again.");
        }

        await events.DispatchAsync(new LeadCaptured(leadId, clock.UtcNow));
        await events.DispatchAsync(new ServiceCaseChanged(
            serviceCase.Id, serviceCase.Kind, serviceCase.Status, clock.UtcNow));
        return ServiceResult<Guid>.Success(leadId, "Inquiry converted to a lead.");
    }

    private async Task<ServiceResult<bool>> AssignCoreAsync(Guid caseId, Guid staffId)
    {
        var permission = access.RequireTenantAdmin("assign a complaint");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var serviceCase = await uow.ServiceCases.GetAsync(caseId, scope.Value);
        if (serviceCase is null)
            return ServiceResult<bool>.Fail("That case was not found or is outside your access scope.");
        if (serviceCase.Kind != ServiceCaseKind.Complaint
            || serviceCase.Status == ServiceCaseStatus.Resolved)
            return ServiceResult<bool>.Fail("Only an open complaint can be assigned.");
        if (serviceCase.SubjectStaffId == staffId)
            return ServiceResult<bool>.Fail("A complaint cannot be assigned to the staff member it concerns.");
        var assignee = await uow.Staff.GetAsync(staffId);
        if (assignee is null || !assignee.IsActive
            || assignee.Role is not (Roles.TenantAdmin or Roles.Agent))
            return ServiceResult<bool>.Fail("Choose an active Tenant Admin or Agent who is not the subject.");

        serviceCase.AssignedToStaffId = staffId;
        return await SaveChangedAsync(uow, serviceCase);
    }

    private async Task<ServiceResult<bool>> ResolveCoreAsync(Guid caseId, string? note)
    {
        var serviceCasePermission = access.RequireDataMutation("resolve a service case");
        if (!serviceCasePermission.Ok)
            return ServiceResult<bool>.Fail(serviceCasePermission.Message);
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);

        var resolutionNote = Clean(note);
        if (resolutionNote is null)
            return ServiceResult<bool>.Fail("Enter a resolution note.");
        if (resolutionNote.Length > 1000)
            return ServiceResult<bool>.Fail("The resolution note must be 1000 characters or fewer.");

        await using var uow = uowFactory.Create();
        var serviceCase = await uow.ServiceCases.GetAsync(
            caseId, scope.Value, access.IsAgent ? access.CurrentStaffId : null);
        if (serviceCase is null)
            return ServiceResult<bool>.Fail("That case was not found or is outside your access scope.");

        if (serviceCase.Kind == ServiceCaseKind.Inquiry)
        {
            if (serviceCase.Status != ServiceCaseStatus.Open)
                return ServiceResult<bool>.Fail("Only an open inquiry can be resolved.");
            if (access.IsAgent && serviceCase.RecordedByStaffId != user.UserId)
                return ServiceResult<bool>.Fail("Agents may resolve only inquiries they recorded.");
        }
        else if (serviceCase.Kind == ServiceCaseKind.Complaint)
        {
            var adminPermission = access.RequireTenantAdmin("resolve a complaint");
            if (!adminPermission.Ok)
                return ServiceResult<bool>.Fail(adminPermission.Message);
            if (serviceCase.Status != ServiceCaseStatus.InReview)
                return ServiceResult<bool>.Fail("Start review before resolving this complaint.");
            if (serviceCase.SubjectStaffId is { } subjectId)
            {
                var allStaff = await uow.Staff.ListAsync();
                var subjectIsTenantAdmin = allStaff.Any(
                    staff => staff.Id == subjectId && staff.Role == Roles.TenantAdmin);
                if (subjectIsTenantAdmin)
                {
                    var activeAdmins = allStaff
                        .Where(staff => staff.IsActive && staff.Role == Roles.TenantAdmin)
                        .ToArray();
                    if (!activeAdmins.Any(staff => staff.Id != subjectId))
                        return ServiceResult<bool>.Fail(
                            "Needs another Tenant Admin to resolve this complaint.");
                    if (!activeAdmins.Any(staff => staff.Id == user.UserId))
                        return ServiceResult<bool>.Fail("Only an active Tenant Admin can resolve this complaint.");
                    if (subjectId == user.UserId)
                        return ServiceResult<bool>.Fail("Another Tenant Admin must resolve this complaint.");
                }
            }
        }
        else
        {
            return ServiceResult<bool>.Fail("Feedback is already resolved.");
        }

        serviceCase.Status = ServiceCaseStatus.Resolved;
        serviceCase.ResolutionNote = resolutionNote;
        serviceCase.ResolvedAtUtc = clock.UtcNow;
        serviceCase.ResolvedByStaffId = user.UserId;
        return await SaveChangedAsync(uow, serviceCase);
    }

    private async Task<ServiceResult<bool>> ChangeAsync(
        Guid caseId, RuleResult permission, Func<ServiceCase, string?> change)
    {
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        var scope = access.GetDataReadScope("service cases");
        if (!scope.Ok)
            return ServiceResult<bool>.Fail(scope.Message);
        await using var uow = uowFactory.Create();
        var serviceCase = await uow.ServiceCases.GetAsync(caseId, scope.Value);
        if (serviceCase is null)
            return ServiceResult<bool>.Fail("That case was not found or is outside your access scope.");
        var error = change(serviceCase);
        if (error is not null)
            return ServiceResult<bool>.Fail(error);
        return await SaveChangedAsync(uow, serviceCase);
    }

    private async Task<ServiceResult<bool>> SaveChangedAsync(
        ITenantUnitOfWork uow, ServiceCase serviceCase, string message = "Case updated.")
    {
        try
        {
            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
        }
        catch (ServiceCaseConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("The case changed concurrently. Reload and try again.");
        }
        await events.DispatchAsync(new ServiceCaseChanged(
            serviceCase.Id, serviceCase.Kind, serviceCase.Status, clock.UtcNow));
        return ServiceResult<bool>.Success(true, message);
    }

    private ServiceCaseListItem ToListItem(
        ServiceCase serviceCase, bool branchManager, IReadOnlyDictionary<Guid, string>? archivedByNames = null)
    {
        var detailsVisible = !branchManager;
        return new ServiceCaseListItem(
            serviceCase.Id,
            serviceCase.Kind,
            serviceCase.Status,
            serviceCase.ContactId,
            serviceCase.Contact?.FullName,
            serviceCase.OwnerId,
            serviceCase.Owner?.Name,
            serviceCase.LeadId,
            serviceCase.ParcelId,
            serviceCase.Parcel?.Label,
            serviceCase.DealId,
            serviceCase.Channel,
            serviceCase.OccurredAtUtc,
            Math.Max(0, (clock.UtcNow.Date - serviceCase.OccurredAtUtc.Date).Days),
            serviceCase.Summary,
            detailsVisible ? serviceCase.Details : null,
            serviceCase.Rating,
            serviceCase.RecordedByStaffId,
            serviceCase.AssignedToStaffId,
            serviceCase.SubjectStaffId,
            detailsVisible ? serviceCase.ResolutionNote : null,
            serviceCase.ResolvedAtUtc,
            serviceCase.ResolvedByStaffId,
            serviceCase.Version,
            ServiceCaseArchiveRules.CanArchive(
                serviceCase.Kind, serviceCase.Status, serviceCase.Deal?.Status),
            serviceCase.ArchivedAtUtc,
            serviceCase.ArchiveReason,
            serviceCase.ArchivedByStaffId is { } archivedBy && archivedByNames is not null
                && archivedByNames.TryGetValue(archivedBy, out var archivedByName)
                ? archivedByName
                : null);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
