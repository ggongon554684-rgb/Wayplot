using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.domain.Common.Exceptions;

public sealed class SettingConcurrencyConflictException(Exception innerException)
    : Exception("A tenant setting changed while it was being saved.", innerException);

public sealed class StaffConcurrencyConflictException(Exception innerException)
    : Exception("A staff account changed while it was being saved.", innerException);
