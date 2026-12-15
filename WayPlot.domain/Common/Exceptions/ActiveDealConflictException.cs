using WayPlot.domain.Entities;

namespace WayPlot.domain.Common.Exceptions;

public sealed class ActiveDealConflictException(Exception innerException)
    : Exception("Another active deal already holds this parcel.", innerException);
