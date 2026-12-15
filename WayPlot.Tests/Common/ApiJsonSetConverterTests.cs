using System.Text.Json;
using WayPlot.domain.Common;
using Xunit;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;

namespace WayPlot.Tests.Common;

/// <summary>
/// The shared JSON dialect has to carry a set: <see cref="PeopleFilter.Kinds"/> is an
/// <see cref="IReadOnlySet{T}"/>, which System.Text.Json cannot build on its own. The converter reads
/// and writes a JSON array, leaves a null or absent member null, and touches no other collection type.
/// </summary>
public class ApiJsonSetConverterTests
{
    [Fact]
    public void The_set_converter_round_trips_values_empty_arrays_and_null()
    {
        // ---- Values, as enum names inside an array.
        var filter = new PeopleFilter(
            new HashSet<PersonKind> { PersonKind.Customer, PersonKind.Landowner },
            "ana");

        var json = JsonSerializer.Serialize(filter, ApiJson.Options);

        Assert.Contains("\"kinds\":[\"Customer\",\"Landowner\"]", json);
        Assert.DoesNotContain("\"kinds\":[0", json);

        var back = JsonSerializer.Deserialize<PeopleFilter>(json, ApiJson.Options)!;
        Assert.NotNull(back.Kinds);
        Assert.Equal(2, back.Kinds.Count);
        Assert.Contains(PersonKind.Customer, back.Kinds);
        Assert.Contains(PersonKind.Landowner, back.Kinds);
        Assert.Equal("ana", back.SearchText);

        // ---- An empty array is an empty set, not null and not a throw.
        var empty = JsonSerializer.Deserialize<PeopleFilter>(
            "{\"kinds\":[]}", ApiJson.Options)!;
        Assert.NotNull(empty.Kinds);
        Assert.Empty(empty.Kinds);

        var emptyJson = JsonSerializer.Serialize(new PeopleFilter(new HashSet<PersonKind>()), ApiJson.Options);
        Assert.Contains("\"kinds\":[]", emptyJson);

        // ---- A null member stays null, and so does an absent one.
        var withNull = JsonSerializer.Deserialize<NullableSetHolder>(
            "{\"kinds\":null}", ApiJson.Options)!;
        Assert.Null(withNull.Kinds);

        Assert.Null(JsonSerializer.Deserialize<NullableSetHolder>("{}", ApiJson.Options)!.Kinds);

        var nullJson = JsonSerializer.Serialize(new NullableSetHolder(null), ApiJson.Options);
        Assert.Contains("\"kinds\":null", nullJson);

        // ---- Other collection shapes are left to the converters that already handle them.
        var factory = new ReadOnlySetJsonConverterFactory();
        Assert.True(factory.CanConvert(typeof(IReadOnlySet<PersonKind>)));
        Assert.False(factory.CanConvert(typeof(HashSet<PersonKind>)));
        Assert.False(factory.CanConvert(typeof(IReadOnlyList<PersonKind>)));
        Assert.False(factory.CanConvert(typeof(List<PersonKind>)));
        Assert.False(factory.CanConvert(typeof(PersonKind[])));

        var list = JsonSerializer.Deserialize<List<PersonKind>>(
            "[\"Customer\",\"Client\"]", ApiJson.Options)!;
        Assert.Equal([PersonKind.Customer, PersonKind.Client], list);
    }

    private sealed record NullableSetHolder(IReadOnlySet<PersonKind>? Kinds);
}
