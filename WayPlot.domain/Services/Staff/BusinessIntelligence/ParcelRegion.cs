namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// The area a parcel sits in. Tenant parcels carry no region column, so the district is read from
/// the parcel's own wording: "in Agdao, Davao City" in the description, otherwise the part of the
/// label before "Lot" ("Agdao Lot 5" -&gt; "Agdao"). Demand is counted per area, so the dashboard
/// answers "which district is hot" instead of pinning every individual lot.
/// </summary>
public static class ParcelRegion
{
    public const string Unspecified = "Unspecified area";

    private const string DescriptionMarker = " lot in ";

    public static string For(string? label, string? description) =>
        FromDescription(description) ?? FromLabel(label) ?? Unspecified;

    private static string? FromDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var index = description.IndexOf(DescriptionMarker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return null;

        var rest = description[(index + DescriptionMarker.Length)..];
        var end = rest.IndexOfAny([',', '.', ';']);
        var region = (end < 0 ? rest : rest[..end]).Trim();
        return region.Length == 0 ? null : region;
    }

    private static string? FromLabel(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return null;

        var index = label.IndexOf(" Lot ", StringComparison.OrdinalIgnoreCase);
        if (index <= 0)
            return null;

        var region = label[..index].Trim();
        return region.Length == 0 ? null : region;
    }
}
