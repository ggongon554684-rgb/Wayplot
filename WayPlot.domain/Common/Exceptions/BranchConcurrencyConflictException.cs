namespace WayPlot.domain.Common.Exceptions;

public sealed class BranchConcurrencyConflictException(Exception innerException)
    : Exception("The branch changed concurrently.", innerException);
