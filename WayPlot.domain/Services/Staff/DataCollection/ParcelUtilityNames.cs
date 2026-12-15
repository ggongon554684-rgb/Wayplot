using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.Staff.DataCollection;

/// <summary>
/// Parses free-text utility lists ("Water, Electricity; Fiber") into normalized catalog names and
/// formats normalized <see cref="ParcelUtility"/> links back into display text for contracts and UI.
/// </summary>
public static class ParcelUtilityNames
{
    public const int MaxNameLength = 60;
    private static readonly char[] Separators = [',', ';', '/'];

    public static IReadOnlyList<string> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var segment in raw.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            var cleaned = CollapseSpaces(segment);
            if (cleaned.Length == 0)
                continue;
            if (cleaned.Length > MaxNameLength)
                cleaned = cleaned[..MaxNameLength].TrimEnd();
            if (cleaned.Length > 0 && seen.Add(cleaned))
                result.Add(cleaned);
        }

        return result;
    }

    public static string Format(IEnumerable<ParcelUtility>? links)
    {
        if (links is null)
            return string.Empty;

        var names = links
            .Where(link => !link.IsDeleted && link.Utility is { IsDeleted: false } && !string.IsNullOrWhiteSpace(link.Utility.Name))
            .Select(link => link.Utility!.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return string.Join(", ", names);
    }

    private static string CollapseSpaces(string value)
    {
        var parts = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts);
    }
}
