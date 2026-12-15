using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Contracts.Staff.DealsPayments;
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
