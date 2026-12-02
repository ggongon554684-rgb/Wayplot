namespace WayPlot.domain.Common;

public sealed class ServiceCaseConcurrencyConflictException(Exception innerException) : Exception(
    "The service case changed concurrently.", innerException);
