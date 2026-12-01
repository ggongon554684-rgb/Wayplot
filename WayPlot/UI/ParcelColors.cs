using WayPlot.domain.Common;

namespace WayPlot.UI;

public static class ParcelColors
{
    public static Color For(ParcelStatus status) => status switch
    {
        ParcelStatus.Available => Theme.Success,
        ParcelStatus.Reserved => Theme.Warning,
        ParcelStatus.Sold => Theme.Danger,
        ParcelStatus.Leased => Theme.Viewing,
        _ => Theme.TextMuted
    };
}
