namespace WayPlot.domain.Common;

public sealed class CampaignConcurrencyConflictException(Exception innerException) : Exception(
    "The campaign changed concurrently.", innerException);
