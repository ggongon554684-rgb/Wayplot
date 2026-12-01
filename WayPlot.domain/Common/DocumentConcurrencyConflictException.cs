namespace WayPlot.domain.Common;

public sealed class DocumentConcurrencyConflictException(Exception innerException)
    : Exception("The document or its target changed while the document was being saved.", innerException);
