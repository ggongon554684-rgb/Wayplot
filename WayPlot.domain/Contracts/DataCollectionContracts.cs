using WayPlot.domain.Common;
using WayPlot.domain.Services.Intelligence;

namespace WayPlot.domain.Contracts;

// ---- Contacts ----
public sealed record CaptureContactRequest(
    string FullName,
    string? Phone,
    string? Email,
    LeadSource Source,
    ContactType Type,
    bool ConsentSms,
    bool ConsentEmail,
    string? InquiryNote = null,
    Guid? ParcelId = null,
    Guid? AssignedStaffId = null,
    Guid? ReferrerContactId = null,
    Guid? ReferrerStaffId = null,
    string? ReferrerName = null,
    string? ReferrerPhone = null);

public sealed record UpdateContactRequest(
    Guid ContactId,
    string FullName,
    string? Phone,
    string? Email,
    bool ConsentSms,
    bool ConsentEmail);

/// <summary>MatchedExisting: a contact with the same phone or email already existed, so no duplicate was created.
/// InquiryRecorded: the inquiry was written to that contact's history.</summary>
public sealed record CaptureContactResult(Guid ContactId, string FullName, bool MatchedExisting, bool InquiryRecorded);

public sealed record ImportCsvColumn(int Index, string Header);

public sealed record ContactImportMapping(
    int NameColumn,
    int? PhoneColumn,
    int? EmailColumn,
    int SourceColumn,
    int? ConsentColumn,
    int? ParcelColumn,
    int? AssignedAgentColumn);

public enum ContactImportRowStatus { Valid, Duplicate, Invalid }

public sealed record ContactImportRow(
    int RowNumber,
    ContactImportRowStatus Status,
    string Name,
    string? Phone,
    string? Email,
    string Source,
    string? Parcel,
    string? Reason,
    int? DuplicateOfRow,
    bool WillCreateLead,
    bool LeadCreated,
    string? Warning,
    IReadOnlyList<string> Fields);

public sealed record ContactImportPreview(
    IReadOnlyList<ImportCsvColumn> Columns,
    IReadOnlyList<ContactImportRow> Rows);

public sealed record ContactImportSummary(
    int ContactsCreated,
    int LeadsCreated,
    int Duplicates,
    int Rejected,
    int Warnings,
    IReadOnlyList<ImportCsvColumn> Columns,
    IReadOnlyList<ContactImportRow> Rows);

// ---- Owners and parcels ----
public sealed record CreateOwnerRequest(string Name, string? Phone, string? Email, bool ListingAgreementOnFile);
public sealed record UpdateOwnerRequest(Guid OwnerId, string Name, string? Phone, string? Email, bool ListingAgreementOnFile);

public sealed record OwnerDto(Guid Id, string Name, string Phone, string? Email, bool ListingAgreementOnFile);

public sealed record CreateParcelRequest(
    string Label,
    string Description,
    decimal AreaSqm,
    string Zoning,
    decimal Price,
    decimal ReservationFee,
    string? GeoJson,
    double? Latitude,
    double? Longitude,
    string TaxDeclarationNo,
    string TitleNo,
    string Utilities,
    string RoadAccess,
    Guid OwnerId,
    ParcelStatus Status = ParcelStatus.Available,
    Guid? AssignedStaffId = null);

public sealed record UpdateParcelRequest(
    Guid ParcelId,
    string Label,
    string Description,
    decimal AreaSqm,
    string Zoning,
    string? GeoJson,
    double? Latitude,
    double? Longitude,
    string TaxDeclarationNo,
    string TitleNo,
    string Utilities,
    string RoadAccess,
    Guid OwnerId);

public sealed record ChangeParcelPriceRequest(Guid ParcelId, decimal Price, decimal ReservationFee);

public sealed record ReassignParcelRequest(Guid ParcelId, Guid AssignedStaffId);

public sealed record ParcelAgentOption(Guid Id, string FullName)
{
    public override string ToString() => FullName;
}

/// <summary>PricePerSqm and ReservationPercent are computed by ParcelService, never by a screen.</summary>
public sealed record ParcelDto(
    Guid Id,
    string Label,
    string Description,
    decimal AreaSqm,
    string Zoning,
    decimal Price,
    decimal PricePerSqm,
    decimal ReservationFee,
    decimal ReservationPercent,
    ParcelStatus Status,
    string? GeoJson,
    double? Latitude,
    double? Longitude,
    string TaxDeclarationNo,
    string TitleNo,
    string Utilities,
    string RoadAccess,
    Guid OwnerId,
    string OwnerName,
    string OwnerPhone = "",
    string? OwnerEmail = null,
    bool OwnerListingAgreementOnFile = false,
    Guid? AssignedStaffId = null,
    string UpdatedBy = "",
    DateTime UpdatedAtUtc = default,
    bool IsArchived = false);

/// <summary>Minimal row used by filter combos; deliberately excludes GeoJson and owner fields.</summary>
public sealed record ParcelFilterOption(Guid Id, string Label);

/// <summary>Minimal row used for staff assignment counts.</summary>
public sealed record ParcelAssignmentInfo(Guid? AssignedStaffId, ParcelStatus Status);

public static class ParcelPhotoLimits
{
    public const int MaxPhotosPerParcel = 10;
    public const long MaxSourceFileBytes = 15L * 1024 * 1024;
    public const int MaxProcessedBytes = 2 * 1024 * 1024;
    public static IReadOnlyList<string> SupportedExtensions { get; } =
        Array.AsReadOnly(new[] { ".jpg", ".jpeg", ".png" });

    public static bool SupportsFileName(string fileName) =>
        SupportedExtensions.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase);
}

public sealed record ParcelPhotoThumbnailDto(Guid Id, string FileName, int SizeBytes, byte[] ThumbnailBytes);

public sealed record ParcelPhotoImageDto(string FileName, string ContentType, byte[] ImageBytes);

public enum DocumentTargetKind { Deal, Parcel }
public enum DocumentFileKind { Pdf, Jpeg, Png }

public sealed record AddDealDocumentRequest(Guid DealId, DocumentType Type, string FileName, byte[] Bytes);
public sealed record AddParcelDocumentRequest(Guid ParcelId, DocumentType Type, string FileName, byte[] Bytes);
public sealed record DocumentListItem(
    Guid Id,
    DocumentType Type,
    string FileName,
    int SizeBytes,
    string? UploadedByName,
    DateTime UploadedAtLocal);
public sealed record DocumentContent(string FileName, string ContentType, byte[] Bytes);
public sealed record DealDocumentAccess(Guid AgentStaffId, Guid? BranchId);

public static class DocumentFileRules
{
    public const long MaxFileBytes = 5L * 1024 * 1024;
    public const int MaxDocumentsPerTarget = 20;
    public const int MaxFileNameLength = 150;

    public static bool IsSizeAllowed(long sizeBytes) => sizeBytes > 0 && sizeBytes <= MaxFileBytes;

    public static bool IsCountAllowed(int existingCount) =>
        existingCount >= 0 && existingCount < MaxDocumentsPerTarget;

    public static bool IsTypeAllowed(DocumentType type, DocumentTargetKind target) =>
        target == DocumentTargetKind.Deal
            ? type is DocumentType.Contract or DocumentType.DeedOfSale or DocumentType.BuyerId or DocumentType.Receipt
            : target == DocumentTargetKind.Parcel
                && type is DocumentType.Title or DocumentType.TaxDeclaration;

    public static bool TryDetectFileKind(ReadOnlySpan<byte> bytes, out DocumentFileKind kind)
    {
        if (bytes.Length >= 5
            && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44
            && bytes[3] == 0x46 && bytes[4] == 0x2D)
        {
            kind = DocumentFileKind.Pdf;
            return true;
        }

        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            kind = DocumentFileKind.Jpeg;
            return true;
        }

        if (bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            kind = DocumentFileKind.Png;
            return true;
        }

        kind = default;
        return false;
    }

    public static bool HasMatchingSignatureAndExtension(ReadOnlySpan<byte> bytes, string fileName)
    {
        if (!TryDetectFileKind(bytes, out var kind))
            return false;

        var extension = Path.GetExtension(CleanFileName(fileName));
        return kind switch
        {
            DocumentFileKind.Pdf => extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase),
            DocumentFileKind.Jpeg => extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase),
            DocumentFileKind.Png => extension.Equals(".png", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    public static string CleanFileName(string? fileName)
    {
        var normalized = (fileName ?? string.Empty).Trim().Replace('\\', '/');
        var lastSeparator = normalized.LastIndexOf('/');
        var baseName = normalized[(lastSeparator + 1)..];
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var clean = new string(baseName
            .Where(character => !char.IsControl(character) && !invalidCharacters.Contains(character))
            .ToArray())
            .Trim();
        if (clean.Length <= MaxFileNameLength)
            return clean;

        var extension = Path.GetExtension(clean);
        if (extension.Length > 0 && extension.Length < MaxFileNameLength)
            return clean[..(MaxFileNameLength - extension.Length)] + extension;
        return clean[..MaxFileNameLength];
    }

    public static string ContentType(DocumentFileKind kind) => kind switch
    {
        DocumentFileKind.Pdf => "application/pdf",
        DocumentFileKind.Jpeg => "image/jpeg",
        DocumentFileKind.Png => "image/png",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

}

// ---- Leads ----
public sealed record AttachLeadRequest(Guid ContactId, Guid ParcelId, Guid? AssignedStaffId = null);

public sealed record MoveStageRequest(
    Guid LeadId,
    LeadStage ToStage,
    string? Note = null,
    string? LostReason = null,
    decimal? OfferAmount = null);

public sealed record LeadDto(
    Guid Id,
    Guid ContactId,
    string ContactName,
    string? ContactPhone,
    string? ContactEmail,
    LeadSource Source,
    bool ConsentSms,
    bool ConsentEmail,
    Guid ParcelId,
    string ParcelLabel,
    LeadStage Stage,
    string StageName,
    bool CloseRequested,
    decimal? OfferAmount,
    string? LostReason,
    DateTime LastActivityAtUtc);

public sealed record LeadListItem(
    Guid Id,
    string ContactName,
    string ParcelLabel,
    LeadStage Stage,
    string StageName,
    decimal? OfferAmount,
    DateTime LastActivityAtUtc);

public sealed record LeadFileDto(
    Guid Id,
    string ContactName,
    string? ContactPhone,
    string? ContactEmail,
    string ParcelLabel,
    LeadStage Stage,
    string StageName,
    decimal? OfferAmount,
    IReadOnlyList<PipelineStageInfo> Stages,
    IReadOnlyList<LeadStageHistoryRow> History,
    IReadOnlyList<LeadInteractionRow> Interactions,
    // Tier B only: null in a workspace without business intelligence, so the file shows no score.
    LeadScoreBreakdown? Score = null);

public sealed record LeadStageHistoryRow(
    LeadStage? FromStage,
    LeadStage ToStage,
    DateTime ChangedAtUtc,
    string? Note,
    string? FromStageName,
    string ToStageName);

public sealed record LeadInteractionRow(
    InteractionType Type,
    InteractionChannel Channel,
    DateTime OccurredAtUtc,
    string Note,
    InteractionDirection Direction = InteractionDirection.Unknown,
    int? Rating = null,
    ComplaintStatus? ComplaintStatus = null,
    DateTime? ResolvedAtUtc = null);

public sealed record LogInteractionRequest(
    Guid LeadId,
    string Kind,
    InteractionChannel Channel,
    DateTime OccurredAtUtc,
    string Note,
    int? Rating,
    InteractionDirection Direction = InteractionDirection.Unknown);

public sealed record InteractionListItem(
    Guid Id,
    Guid LeadId,
    DateTime OccurredAtUtc,
    string ContactName,
    string ParcelLabel,
    InteractionType Type,
    InteractionChannel Channel,
    string Note,
    int? Rating,
    ComplaintStatus? ComplaintStatus,
    InteractionDirection Direction = InteractionDirection.Unknown);

public static class InteractionLogKinds
{
    public const string Call = "Call";
    public const string Text = "Text";
    public const string Viewing = "Viewing";
    public const string Note = "Note";
    public const string Email = "Email";
    public const string Complaint = "Complaint";
    public const string Feedback = "Feedback";

    public static IReadOnlyList<string> All { get; } =
        [Call, Text, Viewing, Email, Note];
}