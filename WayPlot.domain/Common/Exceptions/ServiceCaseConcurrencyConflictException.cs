namespace WayPlot.domain.Common.Exceptions;

public sealed class ServiceCaseConcurrencyConflictException(Exception innerException) : Exception(
    "The service case changed concurrently.", innerException);
