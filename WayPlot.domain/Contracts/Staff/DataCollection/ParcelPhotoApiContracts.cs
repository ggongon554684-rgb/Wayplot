namespace WayPlot.domain.Contracts.Staff.DataCollection;

/// <summary>Request body shared by ParcelPhotosController and ApiParcelPhotoService.</summary>
public sealed record AddParcelPhotoRequest(
    string FileName,
    byte[] ProcessedBytes,
    byte[] ThumbnailBytes);
