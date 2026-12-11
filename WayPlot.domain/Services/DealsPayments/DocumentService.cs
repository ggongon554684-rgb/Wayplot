using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.DealsPayments;
using WayPlot.domain.Master;

namespace WayPlot.domain.Services.DealsPayments;

public sealed class DocumentService(
    ITenantUnitOfWorkFactory uowFactory,
    TenantAccessPolicy access,
    ITenantFeatures features) : IDocumentService
{
    private const string DealNotFoundMessage = "Cannot view deal documents: the deal was not found.";
    private const string ParcelNotFoundMessage =
        "Cannot view parcel documents: the parcel was not found or has been archived.";

    public async Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForDealAsync(Guid dealId)
    {
        var scope = GetDealReadScope();
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var permission = await CheckDealReadAsync(uow, dealId, scope.Value);
        if (!permission.Ok)
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(permission.Message);

        return ServiceResult<IReadOnlyList<DocumentListItem>>.Success(
            await uow.Documents.ListForDealAsync(dealId));
    }

    public async Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForParcelAsync(Guid parcelId)
    {
        var scope = GetParcelReadScope();
        if (!scope.Ok)
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var parcel = await uow.Parcels.GetAsync(parcelId);
        if (parcel is null)
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(ParcelNotFoundMessage);

        var permission = CheckParcelRead(parcel, scope.Value);
        if (!permission.Ok)
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(permission.Message);

        return ServiceResult<IReadOnlyList<DocumentListItem>>.Success(
            await uow.Documents.ListForParcelAsync(parcelId));
    }

    public Task<ServiceResult<DocumentListItem>> AddForDealAsync(AddDealDocumentRequest request)
    {
        var permission = access.RequireDataMutation("add deal documents");
        if (!permission.Ok)
            return Task.FromResult(ServiceResult<DocumentListItem>.Fail(permission.Message));

        var scope = GetDealReadScope();
        if (!scope.Ok)
            return Task.FromResult(ServiceResult<DocumentListItem>.Fail(scope.Message));
        if (access.CurrentStaffId is not { } staffId)
            return Task.FromResult(ServiceResult<DocumentListItem>.Fail(
                "Cannot add deal documents: your staff account could not be identified. Sign in again."));

        return AddForDealAsync(request, scope.Value, staffId);
    }

    public Task<ServiceResult<DocumentListItem>> AddForParcelAsync(AddParcelDocumentRequest request)
    {
        var permission = access.RequireDataMutation("add parcel documents");
        if (!permission.Ok)
            return Task.FromResult(ServiceResult<DocumentListItem>.Fail(permission.Message));
        if (access.CurrentStaffId is not { } staffId)
            return Task.FromResult(ServiceResult<DocumentListItem>.Fail(
                "Cannot add parcel documents: your staff account could not be identified. Sign in again."));

        return AddForParcelAsync(request, staffId);
    }

    public async Task<ServiceResult<DocumentContent>> OpenAsync(Guid documentId)
    {
        var readScope = access.GetDataReadScope("documents");
        if (!readScope.Ok)
            return ServiceResult<DocumentContent>.Fail(readScope.Message);
        if (readScope.Value.Kind == TenantDataScopeKind.Branch && !features.Branching)
            return ServiceResult<DocumentContent>.Fail(
                "Branch Manager document access requires Tier C branch access.");

        await using var uow = uowFactory.Create();
        var document = await uow.Documents.GetAsync(documentId);
        if (document is null)
            return ServiceResult<DocumentContent>.Fail("Cannot open document: it was not found.");

        if (document.DealId is { } dealId && document.ParcelId is null)
        {
            var scope = GetDealReadScope();
            if (!scope.Ok)
                return ServiceResult<DocumentContent>.Fail(scope.Message);
            var permission = await CheckDealReadAsync(uow, dealId, scope.Value);
            if (!permission.Ok)
                return ServiceResult<DocumentContent>.Fail("Cannot open document: it was not found.");
        }
        else if (document.ParcelId is { } parcelId && document.DealId is null)
        {
            var parcel = await uow.Parcels.GetAsync(parcelId);
            if (parcel is null)
                return ServiceResult<DocumentContent>.Fail("Cannot open document: it was not found.");
            var permission = CheckParcelRead(parcel, readScope.Value);
            if (!permission.Ok)
                return ServiceResult<DocumentContent>.Fail("Cannot open document: it was not found.");
        }
        else
        {
            return ServiceResult<DocumentContent>.Fail("Cannot open document: it was not found.");
        }

        var data = await uow.Documents.GetDataAsync(documentId);
        return data is null
            ? ServiceResult<DocumentContent>.Fail("Cannot open document: its stored content was not found.")
            : ServiceResult<DocumentContent>.Success(
                new DocumentContent(document.FileName, data.ContentType, data.Content));
    }

    public async Task<ServiceResult<bool>> RemoveAsync(Guid documentId)
    {
        var permission = access.RequireTenantAdmin("remove documents");
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var removed = false;
        try
        {
            await uow.ExecuteInTransactionAsync(async () =>
            {
                var document = await uow.Documents.GetAsync(documentId);
                if (document is null)
                    return;

                uow.Documents.Remove(document);
                await uow.SaveAsync();
                removed = true;
            });
        }
        catch (DocumentConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail(
                "Cannot remove document: it changed while being saved. Reload and try again.");
        }

        return removed
            ? ServiceResult<bool>.Success(true, "Document removed.")
            : ServiceResult<bool>.Fail("Cannot remove document: it was not found.");
    }

    private async Task<ServiceResult<DocumentListItem>> AddForDealAsync(
        AddDealDocumentRequest request,
        TenantDataScope scope,
        Guid uploadedByStaffId)
    {
        await using var uow = uowFactory.Create();
        string? refusal = null;
        Document? savedDocument = null;
        ValidatedUpload? upload = null;
        try
        {
            try
            {
                await uow.ExecuteInTransactionAsync(async () =>
                {
                    var deal = await uow.Deals.GetForDocumentMutationAsync(request.DealId);
                    if (deal is null)
                    {
                        refusal = DealNotFoundMessage.Replace("view", "add", StringComparison.Ordinal);
                        return;
                    }

                    var dealPermission = access.CanReadDealDocuments(
                        new DealDocumentAccess(deal.AgentStaffId, deal.BranchId), scope);
                    if (!dealPermission.Ok)
                    {
                        refusal = dealPermission.Message.Replace("view", "add", StringComparison.Ordinal);
                        return;
                    }

                    var validation = ValidateUpload(
                        request.Type, request.FileName, request.Bytes, DocumentTargetKind.Deal);
                    if (!validation.Ok)
                    {
                        refusal = validation.Message;
                        return;
                    }
                    var validUpload = validation.Value!;
                    upload = validUpload;

                    var count = await uow.Documents.CountForDealAsync(deal.Id);
                    if (!DocumentFileRules.IsCountAllowed(count))
                    {
                        refusal = $"Cannot add deal document: a deal can have at most {DocumentFileRules.MaxDocumentsPerTarget} documents.";
                        return;
                    }

                    savedDocument = CreateDocument(
                        request.Type, validUpload.FileName, dealId: deal.Id, parcelId: null,
                        uploadedByStaffId);
                    uow.Documents.Add(savedDocument);
                    uow.Documents.AddData(CreateDocumentData(savedDocument, validUpload));
                    uow.Deals.Touch(deal);
                    await uow.SaveAsync();
                });
            }
            catch (DealLifecycleConcurrencyConflictException ex)
            {
                throw new DocumentConcurrencyConflictException(ex);
            }
        }
        catch (DocumentConcurrencyConflictException)
        {
            return ServiceResult<DocumentListItem>.Fail(
                "Cannot add deal document: the deal changed while the document was being saved. Reload and try again.");
        }

        if (refusal is not null)
            return ServiceResult<DocumentListItem>.Fail(refusal);
        return await AddedDocumentResultAsync(uow, savedDocument!, upload!.Bytes.Length);
    }

    private async Task<ServiceResult<DocumentListItem>> AddForParcelAsync(
        AddParcelDocumentRequest request,
        Guid uploadedByStaffId)
    {
        await using var uow = uowFactory.Create();
        string? refusal = null;
        Document? savedDocument = null;
        ValidatedUpload? upload = null;
        try
        {
            try
            {
                await uow.ExecuteInTransactionAsync(async () =>
                {
                    var parcel = await uow.Parcels.GetAsync(request.ParcelId);
                    if (parcel is null)
                    {
                        refusal = ParcelNotFoundMessage.Replace("view", "add", StringComparison.Ordinal);
                        return;
                    }

                    var parcelPermission = access.CanEditParcel(parcel);
                    if (!parcelPermission.Ok)
                    {
                        refusal = $"Cannot add parcel document: {parcelPermission.Message}";
                        return;
                    }

                    var validation = ValidateUpload(
                        request.Type, request.FileName, request.Bytes, DocumentTargetKind.Parcel);
                    if (!validation.Ok)
                    {
                        refusal = validation.Message;
                        return;
                    }
                    var validUpload = validation.Value!;
                    upload = validUpload;

                    var count = await uow.Documents.CountForParcelAsync(parcel.Id);
                    if (!DocumentFileRules.IsCountAllowed(count))
                    {
                        refusal = $"Cannot add parcel document: a parcel can have at most {DocumentFileRules.MaxDocumentsPerTarget} documents.";
                        return;
                    }

                    savedDocument = CreateDocument(
                        request.Type, validUpload.FileName, dealId: null, parcelId: parcel.Id,
                        uploadedByStaffId);
                    uow.Documents.Add(savedDocument);
                    uow.Documents.AddData(CreateDocumentData(savedDocument, validUpload));
                    uow.Parcels.Touch(parcel);
                    await uow.SaveAsync();
                });
            }
            catch (ParcelConcurrencyConflictException ex)
            {
                throw new DocumentConcurrencyConflictException(ex);
            }
        }
        catch (DocumentConcurrencyConflictException)
        {
            return ServiceResult<DocumentListItem>.Fail(
                "Cannot add parcel document: the parcel changed while the document was being saved. Reload and try again.");
        }

        if (refusal is not null)
            return ServiceResult<DocumentListItem>.Fail(refusal);
        return await AddedDocumentResultAsync(uow, savedDocument!, upload!.Bytes.Length);
    }

    private async Task<ServiceResult<DocumentListItem>> AddedDocumentResultAsync(
        ITenantUnitOfWork uow,
        Document document,
        int sizeBytes)
    {
        var uploader = access.CurrentStaffId is { } staffId
            ? await uow.Staff.GetAsync(staffId)
            : null;
        return ServiceResult<DocumentListItem>.Success(
            ToListItem(document, sizeBytes, uploader?.FullName));
    }

    private async Task<RuleResult> CheckDealReadAsync(
        ITenantUnitOfWork uow,
        Guid dealId,
        TenantDataScope scope)
    {
        var dealAccess = await uow.Deals.GetDocumentAccessAsync(dealId);
        if (dealAccess is null)
            return RuleResult.Fail(DealNotFoundMessage);
        return access.CanReadDealDocuments(dealAccess, scope);
    }

    private ServiceResult<TenantDataScope> GetDealReadScope()
    {
        var scope = access.GetDataReadScope("deal documents");
        if (!scope.Ok)
            return ServiceResult<TenantDataScope>.Fail(scope.Message);
        if (scope.Value.Kind == TenantDataScopeKind.Branch && !features.Branching)
            return ServiceResult<TenantDataScope>.Fail(
                "Branch Manager deal documents require Tier C branch access.");
        return scope;
    }

    private ServiceResult<TenantDataScope> GetParcelReadScope()
    {
        var parcelPermission = access.RequireParcelRead();
        if (!parcelPermission.Ok)
            return ServiceResult<TenantDataScope>.Fail(ParcelDocumentMessage(parcelPermission.Message));

        var scope = access.GetDataReadScope("parcel documents");
        if (!scope.Ok)
            return ServiceResult<TenantDataScope>.Fail(scope.Message);
        if (scope.Value.Kind == TenantDataScopeKind.Branch && !features.Branching)
            return ServiceResult<TenantDataScope>.Fail(
                "Branch Manager parcel documents require Tier C branch access.");
        return scope;
    }

    private RuleResult CheckParcelRead(Parcel parcel, TenantDataScope scope)
    {
        var permission = access.CanReadParcelPhotos(parcel);
        if (!permission.Ok)
        {
            if (scope.Kind == TenantDataScopeKind.Branch
                && permission.Message.Contains("outside your branch", StringComparison.Ordinal))
                return RuleResult.Fail(ParcelNotFoundMessage);
            return RuleResult.Fail(ParcelDocumentMessage(permission.Message));
        }
        return RuleResult.Success();
    }

    private static string ParcelDocumentMessage(string message) => message
        .Replace("parcel photos", "parcel documents", StringComparison.Ordinal)
        .Replace("tenant parcels", "tenant parcel documents", StringComparison.Ordinal)
        .Replace("view parcels", "view parcel documents", StringComparison.Ordinal);

    private static ServiceResult<ValidatedUpload> ValidateUpload(
        DocumentType type,
        string fileName,
        byte[] bytes,
        DocumentTargetKind target)
    {
        if (!DocumentFileRules.IsTypeAllowed(type, target))
            return ServiceResult<ValidatedUpload>.Fail(
                $"This document type cannot be attached to a {target.ToString().ToLowerInvariant()}.");
        if (bytes is null || !DocumentFileRules.IsSizeAllowed(bytes.Length))
            return ServiceResult<ValidatedUpload>.Fail(
                $"Choose a non-empty document no larger than {DocumentFileRules.MaxFileBytes / (1024 * 1024)} MB.");

        var cleanFileName = DocumentFileRules.CleanFileName(fileName);
        if (cleanFileName.Length == 0)
            return ServiceResult<ValidatedUpload>.Fail("Choose a document file with a valid name.");
        if (!DocumentFileRules.HasMatchingSignatureAndExtension(bytes, cleanFileName)
            || !DocumentFileRules.TryDetectFileKind(bytes, out var fileKind))
            return ServiceResult<ValidatedUpload>.Fail(
                "The document must be a PDF, JPG, or PNG with a matching file signature and extension.");
        return ServiceResult<ValidatedUpload>.Success(
            new ValidatedUpload(cleanFileName, fileKind, bytes));
    }

    private static Document CreateDocument(
        DocumentType type,
        string fileName,
        Guid? dealId,
        Guid? parcelId,
        Guid uploadedByStaffId)
    {
        var document = new Document
        {
            DealId = dealId,
            ParcelId = parcelId,
            Type = type,
            FileName = fileName,
            UploadedByStaffId = uploadedByStaffId
        };
        document.StoragePath = $"db:{document.Id}";
        return document;
    }

    private static DocumentData CreateDocumentData(Document document, ValidatedUpload upload) =>
        new()
        {
            DocumentId = document.Id,
            ContentType = DocumentFileRules.ContentType(upload.FileKind),
            SizeBytes = upload.Bytes.Length,
            Content = upload.Bytes
        };

    private static DocumentListItem ToListItem(
        Document document,
        int documentDataSize,
        string? uploadedByName) =>
        new(document.Id, document.Type, document.FileName, documentDataSize, uploadedByName,
            document.CreatedAtUtc.ToLocalTime());

    private sealed record ValidatedUpload(string FileName, DocumentFileKind FileKind, byte[] Bytes);
}
