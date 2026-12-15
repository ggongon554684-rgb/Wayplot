using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.Campaigns;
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

    [Fact]
    public void Lead_source_bi_seed_focuses_on_segment_instead_of_single_contact()
    {
        var drilldown = new BiDrilldown(
            "lead-source",
            "Leads by source",
            "Lead records grouped by source.",
            [
                new BiColumn("Lead", false),
                new BiColumn("Source", false),
                new BiColumn("Stage", false),
                new BiColumn("Agent", false)
            ],
            [new BiDrillRow(["Gina Delgado", "Signboard", "Contacted", "Unassigned"])]);

        var seed = BiCampaignSeedBuilder.FromRow(drilldown, 0);

        Assert.Equal("Signboard leads campaign", seed.SuggestedName);
        Assert.DoesNotContain("Gina Delgado", seed.SuggestedName, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Gina Delgado", seed.Note, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Gina Delgado", seed.RowKey, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(LeadSource.Signboard, seed.SuggestedSource);
        Assert.Equal("Signboard", CampaignOrigin.Describe(seed.KpiKey, seed.RowKey));
    }

    [Fact]
    public void Open_leads_bi_seed_extracts_stage_and_parcel_and_parses_spaced_sources()
    {
        var openLeads = new BiDrilldown(
            "open-leads",
            "Open leads",
            "Active leads.",
            [
                new BiColumn("Lead", false),
                new BiColumn("Parcel", false),
                new BiColumn("Agent", false),
                new BiColumn("Stage", false),
                new BiColumn("Last activity", false)
            ],
            [new BiDrillRow(["Carlos Reyes", "Blk 1 Lot 3", "Ana", "Viewing", "Dec 12, 2026"])]);

        var seed = BiCampaignSeedBuilder.FromRow(openLeads, 0);

        Assert.Equal("Viewing leads — Blk 1 Lot 3", seed.SuggestedName);
        Assert.Equal("Blk 1 Lot 3", seed.SuggestedParcelLabel);
        Assert.DoesNotContain("Carlos Reyes", seed.SuggestedName, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Viewing, Blk 1 Lot 3", CampaignOrigin.Describe(seed.KpiKey, seed.RowKey));

        var walkInSource = new BiDrilldown(
            "lead-source",
            "Leads by source",
            "Lead records grouped by source.",
            [new BiColumn("Lead", false), new BiColumn("Source", false)],
            [new BiDrillRow(["Maya Lim", "Walk in"])]);
        Assert.Equal(LeadSource.WalkIn, BiCampaignSeedBuilder.FromRow(walkInSource, 0).SuggestedSource);
    }
}
