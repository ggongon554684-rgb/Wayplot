using WayPlot.domain.Entities;

namespace WayPlot.domain.Common.Exceptions;

public sealed class ParcelLabelConflictException(Exception innerException)
    : Exception("The parcel label is already in use.", innerException);
