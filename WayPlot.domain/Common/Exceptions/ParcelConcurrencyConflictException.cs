using WayPlot.domain.Entities;

namespace WayPlot.domain.Common.Exceptions;

public sealed class ParcelConcurrencyConflictException(Exception innerException)
    : Exception("The parcel changed while it was being saved.", innerException);
