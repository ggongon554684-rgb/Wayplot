using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;

namespace WayPlot.Tests.DataCollection;

/// <summary>
/// Confirms that approving a deal does not hide the customer from the Contacts tab.
/// A confirmed customer becomes a Client, but still matches the Customers filter.
/// </summary>
public sealed class ApprovedContactVisibilityTests
{
    [Fact]
    public void Customer_filter_keeps_an_approved_client_visible()
    {
        var kinds = new HashSet<PersonKind> { PersonKind.Customer };

        Assert.True(ContactService.MatchesKindFilter(PersonKind.Customer, kinds));
        Assert.True(ContactService.MatchesKindFilter(PersonKind.Client, kinds));
        Assert.False(ContactService.MatchesKindFilter(PersonKind.Landowner, kinds));
    }

    [Fact]
    public void Client_filter_still_shows_only_clients()
    {
        var kinds = new HashSet<PersonKind> { PersonKind.Client };

        Assert.True(ContactService.MatchesKindFilter(PersonKind.Client, kinds));
        Assert.False(ContactService.MatchesKindFilter(PersonKind.Customer, kinds));
        Assert.False(ContactService.MatchesKindFilter(PersonKind.Landowner, kinds));
    }

    [Fact]
    public void Landowner_filter_does_not_pull_in_approved_clients()
    {
        var kinds = new HashSet<PersonKind> { PersonKind.Landowner };

        Assert.True(ContactService.MatchesKindFilter(PersonKind.Landowner, kinds));
        Assert.False(ContactService.MatchesKindFilter(PersonKind.Client, kinds));
    }

    [Fact]
    public void No_filter_shows_every_kind()
    {
        var kinds = new HashSet<PersonKind>();

        Assert.True(ContactService.MatchesKindFilter(PersonKind.Customer, kinds));
        Assert.True(ContactService.MatchesKindFilter(PersonKind.Client, kinds));
        Assert.True(ContactService.MatchesKindFilter(PersonKind.Landowner, kinds));
    }
}
