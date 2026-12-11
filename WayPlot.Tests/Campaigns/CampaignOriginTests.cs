using WayPlot.domain.Services.Campaigns;
using Xunit;
using WayPlot.domain.Entities;

namespace WayPlot.Tests.Campaigns;

/// <summary>
/// The detail pane shows the dashboard row a campaign was started from. The keys are the only record
/// of that, so this checks they turn back into the row's own cells.
/// </summary>
public sealed class CampaignOriginTests
{
    [Fact]
    public void A_row_is_named_by_its_own_cells()
    {
        var text = CampaignOrigin.Describe("open-leads", "open-leads:0:Ana Cruz, Antipolo Lot 3");

        Assert.Equal("Ana Cruz, Antipolo Lot 3", text);
    }

    [Fact]
    public void A_campaign_started_on_the_campaigns_screen_has_no_origin()
    {
        Assert.Null(CampaignOrigin.Describe(null, null));
        Assert.Null(CampaignOrigin.Describe("  ", "open-leads:0:Ana Cruz"));
    }

    [Fact]
    public void A_row_with_no_cells_is_still_named()
    {
        Assert.Equal("A dashboard row", CampaignOrigin.Describe("conversion", "conversion:2:"));
        Assert.Equal("A dashboard row", CampaignOrigin.Describe("conversion", null));
    }

    [Fact]
    public void A_colon_inside_a_cell_stays_in_the_note()
    {
        Assert.Equal("Ana Cruz, 10:30", CampaignOrigin.Note("agents:1:Ana Cruz, 10:30"));
    }

    [Fact]
    public void The_card_title_is_not_repeated_in_the_label()
    {
        var text = CampaignOrigin.Describe("lead-source", "lead-source:3:Paolo Garcia, Walk in, Lost, Ana Reyes");

        Assert.DoesNotContain("Where leads come from", text);
        Assert.Equal("Paolo Garcia, Walk in, Lost, Ana Reyes", text);
    }
}
