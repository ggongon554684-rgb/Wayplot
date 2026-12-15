namespace WayPlot.domain.Common.Exceptions;

public sealed class BranchNameConflictException(Exception innerException)
    : Exception("A branch with that name already exists.", innerException);
