using WayPlot.domain.Common;

namespace WayPlot.domain.Services.Staff.DataCollection;

/// <summary>
/// A lot leaves the parcel map once its sale is finished: the parcel is Sold and the deal that sold
/// it is FullyPaid. The transaction itself stays on the Deals screen, which is the archive.
/// </summary>
public static class ParcelArchiveRules
{
    public static bool IsArchived(ParcelStatus status, bool fullyPaid) =>
        status == ParcelStatus.Sold && fullyPaid;
}
