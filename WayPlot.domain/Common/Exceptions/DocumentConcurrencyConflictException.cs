using WayPlot.domain.Entities;

namespace WayPlot.domain.Common.Exceptions;

public sealed class DocumentConcurrencyConflictException(Exception innerException)
    : Exception("The document or its target changed while the document was being saved.", innerException);
