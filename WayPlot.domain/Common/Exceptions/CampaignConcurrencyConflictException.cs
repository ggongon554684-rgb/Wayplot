using WayPlot.domain.Entities;

namespace WayPlot.domain.Common.Exceptions;

public sealed class CampaignConcurrencyConflictException(Exception innerException) : Exception(
    "The campaign changed concurrently.", innerException);
