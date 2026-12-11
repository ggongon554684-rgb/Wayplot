using System.Windows.Forms;
using WayPlot.UI;
using Xunit;
using WayPlot.UI.Controls;
using WayPlot.Views.Shared.Campaigns;

namespace WayPlot.Tests.Campaigns;

/// <summary>
/// The Campaigns screen puts its toolbar and list inside the cards' content panels. A Card draws its
/// own fill panel over anything added to the card itself, so a control added one level too high is
/// present in the tree but never seen. This test fails on that mistake instead of on a screenshot.
/// </summary>
public sealed class CampaignsViewLayoutTests
{
    [Fact]
    public void The_toolbar_and_the_list_live_inside_their_cards_content_panels()
    {
        using var view = new CampaignsView();

        // The toolbar, the list and the campaign detail pane; with nothing selected the pane holds
        // no DetailSection yet, so these are the only cards on the screen.
        var cards = Descendants(view).OfType<Card>().ToList();
        Assert.Equal(3, cards.Count);

        Assert.Contains(cards, card => Descendants(card.Content).OfType<ListView>().Any());
        Assert.Contains(cards, card => Descendants(card.Content).OfType<Button>().Count() >= 5);

        // A Card owns exactly its fill panel and its heading label; anything else would be hidden.
        Assert.All(cards, card => Assert.Equal(2, card.Controls.Count));
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }
}
