using WayPlot.UI;
using WayPlot.domain.Common;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.MainTransaction;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;

namespace WayPlot.Tests.MainTransaction;

/// <summary>Headless pipeline-summary rules. No form, service or database is used.</summary>
public sealed class PipelineSummaryTests
{
    [Fact]
    public void Failed_board_load_ends_in_error()
    {
        Assert.Equal(ViewState.Error, PipelineSummaryState.ForBoard(false, 3));
    }

    [Fact]
    public void Empty_board_ends_in_empty()
    {
        Assert.Equal(ViewState.Empty, PipelineSummaryState.ForBoard(true, 0));
    }

    [Fact]
    public void Board_with_leads_ends_in_content()
    {
        Assert.Equal(ViewState.Content, PipelineSummaryState.ForBoard(true, 1));
    }

    [Fact]
    public void Empty_message_depends_on_the_stage_selection()
    {
        Assert.Equal("No leads yet", PipelineSummaryState.EmptyMessage(false));
        Assert.Equal("No leads in this stage", PipelineSummaryState.EmptyMessage(true));
    }

    [Fact]
    public void Agent_filter_uses_the_presenter_permission_flag()
    {
        Assert.True(PipelineSummaryPresenter.IsAgentFilterableRole(Roles.Agent));
        Assert.False(PipelineSummaryPresenter.IsAgentFilterableRole(Roles.TenantAdmin));
    }

    [Fact]
    public void Known_stage_name_maps_to_its_pipeline_stage_colour()
    {
        var style = StatusStyleRegistry.Resolve("PipelineStage", "Viewing");
        Assert.Equal(Theme.PillPurpleBack, style.Back);
        Assert.Equal(Theme.PillPurpleText, style.Text);
    }

    [Fact]
    public void Unknown_stage_name_falls_back_to_muted_text()
    {
        var style = StatusStyleRegistry.Resolve("PipelineStage", "Unmapped stage");
        Assert.Equal(Theme.PillNeutralBack, style.Back);
        Assert.Equal(Theme.PillNeutralText, style.Text);
    }

    [Fact]
    public void Clicking_a_stage_selects_it_and_clicking_again_clears_it()
    {
        Assert.Equal("viewing", PipelineChipSelection.Select(null, "viewing"));
        Assert.Null(PipelineChipSelection.Select("viewing", "viewing"));
    }

    [Fact]
    public void Selected_chip_keeps_count_text_and_adds_a_non_colour_marker()
    {
        var plain = PipelineChipSelection.DisplayText("Viewing", 4, false);
        var selected = PipelineChipSelection.DisplayText("Viewing", 4, true);

        Assert.Equal("Viewing: 4", plain);
        Assert.StartsWith("Viewing: 4", selected, StringComparison.Ordinal);
        Assert.Contains("✓", selected, StringComparison.Ordinal);
    }

    [Fact]
    public void Grouping_keeps_provider_column_order_and_puts_unknown_stages_last()
    {
        var known = Lead(LeadStage.New, "New");
        var unknown = Lead(LeadStage.Custom4, "Provider did not supply this key");
        var board = new PipelineBoardDto([
            Column(LeadStage.New, "New", known),
            Column(LeadStage.Contacted, "First conversation", Lead(LeadStage.Contacted, "First conversation")),
            new PipelineColumnDto("legacy-key", "Legacy", 1, [unknown])
        ]);

        var groups = PipelineSummaryPresentation.GroupByStage(board);

        Assert.Equal(
            [PipelineStageDefinition.Key(LeadStage.New), PipelineStageDefinition.Key(LeadStage.Contacted), "legacy-key", PipelineSummaryPresentation.OtherStageKey],
            groups.Select(group => group.StageKey));
        Assert.Equal(["New", "First conversation", "Legacy", "Other"], groups.Select(group => group.StageName));
        Assert.Same(unknown, Assert.Single(groups[3].Leads));
    }

    [Fact]
    public void Empty_provider_board_has_no_groups_and_no_other_card()
    {
        var groups = PipelineSummaryPresentation.GroupByStage(new PipelineBoardDto([]));
        Assert.Empty(groups);
    }

    [Fact]
    public void Only_the_first_six_leads_show_until_the_card_is_expanded()
    {
        var group = new PipelineStageGroup("New", "New", Enumerable.Range(0, 9).Select(_ => Lead(LeadStage.New, "New")).ToList());

        var collapsed = PipelineSummaryPresentation.VisibleLeads(group, expanded: false);
        var expanded = PipelineSummaryPresentation.VisibleLeads(group, expanded: true);

        Assert.Equal(6, collapsed.Count);
        Assert.Equal(3, PipelineSummaryPresentation.HiddenLeadCount(group, expanded: false));
        Assert.Equal(9, expanded.Count);
        Assert.Equal(0, PipelineSummaryPresentation.HiddenLeadCount(group, expanded: true));
        Assert.Equal("Show 3 more", $"Show {PipelineSummaryPresentation.HiddenLeadCount(group, false)} more");
    }

    [Fact]
    public void Closed_and_lost_cards_are_a_layout_only_hide()
    {
        var groups = new[]
        {
            new PipelineStageGroup("New", "New", [Lead(LeadStage.New, "New")]),
            new PipelineStageGroup("Closed", "Closed", [Lead(LeadStage.Closed, "Closed")]),
            new PipelineStageGroup("Lost", "Lost", [])
        };

        var visible = PipelineSummaryPresentation.ForDisplay(groups, includeClosedAndLost: false);

        Assert.Equal(["New"], visible.Select(group => group.StageKey));
        Assert.Equal(3, groups.Length);
        Assert.Equal(3, PipelineSummaryPresentation.ForDisplay(groups, true).Count);
    }

    [Fact]
    public void Summary_counts_come_only_from_the_loaded_board()
    {
        var groups = new[]
        {
            new PipelineStageGroup("New", "New", [Lead(LeadStage.New, "New"), Lead(LeadStage.New, "New")]),
            new PipelineStageGroup("Closed", "Closed", [Lead(LeadStage.Closed, "Closed")]),
            new PipelineStageGroup("Lost", "Lost", [])
        };

        var counts = PipelineSummaryPresentation.Counts(groups);

        Assert.Equal(3, counts.Total);
        Assert.Equal(2, counts.Open);
        Assert.Equal(1, counts.Closed);
        Assert.Equal(0, counts.Lost);
    }

    [Theory]
    [InlineData(1000, 174, 8, true)]
    [InlineData(700, 174, 8, false)]
    [InlineData(1920, 174, 8, true)]
    public void Four_tiles_share_one_row_only_when_they_fit(
        int width, int tileWidth, int gap, bool expected)
    {
        Assert.Equal(expected,
            PipelineSummaryPresentation.UseSingleTileRow(width, tileWidth, gap));
    }

    private static PipelineColumnDto Column(LeadStage stage, string name, params LeadCardDto[] cards) =>
        new(PipelineStageDefinition.Key(stage), name, cards.Length, cards);

    private static LeadCardDto Lead(LeadStage stage, string stageName) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Contact with a long name for card wrapping",
            Guid.NewGuid(), "Parcel with a long label for card wrapping", "Agent Name",
            stage, stageName, 3, DateTime.UtcNow, true, DealStatus.Current);
}
