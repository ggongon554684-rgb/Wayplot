using WayPlot.domain.Services.Campaigns;
using Xunit;

namespace WayPlot.Tests;

/// <summary>
/// The detail pane shows the dashboard card and row a campaign was started from. The keys are the
/// only record of that, so this checks they turn back into the words the Tenant Admin recognises.
/// </summary>
public sealed class CampaignOriginTests
{
    [Fact]
    public void A_card_and_its_row_cells_are_named_in_one_sentence()
    {
        var text = CampaignOrigin.Describe("open-leads", "open-leads:0:Ana Cruz, Antipolo Lot 3");

        Assert.Equal("Open leads — Ana Cruz, Antipolo Lot 3", text);
    }

    [Fact]
    public void A_campaign_started_on_the_campaigns_screen_has_no_origin()
    {
        Assert.Null(CampaignOrigin.Describe(null, null));
        Assert.Null(CampaignOrigin.Describe("  ", "open-leads:0:Ana Cruz"));
    }

    [Fact]
    public void A_row_with_no_cells_shows_the_card_only()
    {
        Assert.Equal("Lead conversion", CampaignOrigin.Describe("conversion", "conversion:2:"));
        Assert.Equal("Lead conversion", CampaignOrigin.Describe("conversion", null));
    }

    [Fact]
    public void A_colon_inside_a_cell_stays_in_the_note()
    {
        Assert.Equal("Ana Cruz, 10:30", CampaignOrigin.Note("agents:1:Ana Cruz, 10:30"));
    }

    [Fact]
    public void An_unknown_card_key_is_still_readable()
    {
        Assert.Equal("New card — One row", CampaignOrigin.Describe("new-card", "new-card:0:One row"));
        Assert.Equal("Brand new", CampaignOrigin.Title("brand_new"));
    }
}
