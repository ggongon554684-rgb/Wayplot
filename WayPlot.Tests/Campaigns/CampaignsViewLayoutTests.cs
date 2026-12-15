using System.Reflection;
using System.Windows.Forms;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.Views.Shared.Campaigns;
using WayPlot.Views.Staff.Campaigns;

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

    [Fact]
    public void CampaignDialog_renders_streamlined_step1_with_goal_label_and_no_duplicate_audience_controls()
    {
        using var dialog = new CampaignDialog { Size = new Size(760, 680) };
        dialog.CreateControl();
        dialog.PerformLayout();

        var scrollHost = Field<Panel>(dialog, "_scrollHost");
        var layout = Field<TableLayoutPanel>(dialog, "_layout");
        var reasonLabel = Field<Label>(dialog, "_reasonLabel");
        var reasonBox = Field<TextBox>(dialog, "_reasonBox");
        var goalLabel = Field<Label>(dialog, "_goalLabel");
        var goalRow = Field<FlowLayoutPanel>(dialog, "_goalRow");
        var goalMetricCombo = Field<ComboBox>(dialog, "_goalMetricCombo");
        var goalTargetBox = Field<NumericUpDown>(dialog, "_goalTargetBox");
        var goalWindowBox = Field<NumericUpDown>(dialog, "_goalWindowBox");
        var goalHint = Field<Label>(dialog, "_goalHint");
        var okButton = Field<Button>(dialog, "_okButton");

        Assert.True(scrollHost.AutoScroll);
        Assert.Equal(DockStyle.Fill, scrollHost.Dock);
        Assert.Null(dialog.GetType().GetField("_audienceRow", BindingFlags.Instance | BindingFlags.NonPublic));
        Assert.Null(dialog.GetType().GetField("_previewButton", BindingFlags.Instance | BindingFlags.NonPublic));

        Assert.Equal(new TableLayoutPanelCellPosition(0, 8), layout.GetPositionFromControl(reasonLabel));
        Assert.Equal(new TableLayoutPanelCellPosition(1, 8), layout.GetPositionFromControl(reasonBox));
        Assert.Equal(new TableLayoutPanelCellPosition(0, 9), layout.GetPositionFromControl(goalLabel));
        Assert.Equal(new TableLayoutPanelCellPosition(1, 9), layout.GetPositionFromControl(goalRow));
        Assert.Equal(1, layout.GetColumnSpan(goalRow));
        Assert.True(goalRow.Bottom <= layout.Height + 2,
            $"_goalRow bottom ({goalRow.Bottom}) exceeds _layout height ({layout.Height}).");

        foreach (Control child in new Control[] { goalMetricCombo, goalTargetBox, goalWindowBox, goalHint })
        {
            Assert.True(child.Width > 0 && child.Height > 0);
            Assert.True(child.Right <= goalRow.Width + 2,
                $"{child.GetType().Name} right ({child.Right}) exceeds _goalRow width ({goalRow.Width}).");
            Assert.True(child.Bottom <= goalRow.Height + 2,
                $"{child.GetType().Name} bottom ({child.Bottom}) exceeds _goalRow height ({goalRow.Height}).");
        }

        dialog.LoadNew([]);
        Assert.Equal("Next: Choose audience", okButton.Text);

        var seed = new BiCampaignSeed(
            "lead-source",
            "lead-source:0:Signboard",
            "Leads by source",
            "Based on Business Intelligence — Leads by source (Signboard).",
            "Signboard leads campaign",
            LeadSource.Signboard);
        dialog.LoadFromSeed(seed, []);
        Assert.Equal("Signboard leads campaign", Field<TextBox>(dialog, "_nameBox").Text);
        Assert.Equal(seed.Note, reasonBox.Text);
        Assert.Equal("Next: Choose audience", okButton.Text);

        var detail = new CampaignDetail(
            Guid.NewGuid(), "Existing", null, "", DateTime.UtcNow, DateTime.UtcNow.AddDays(7),
            CampaignChannel.Sms, null, "Hello", CampaignAudienceFilter.Everyone,
            CampaignStatus.Draft, null, 0, 1, [], Reason: seed.Note, OriginKpiKey: seed.KpiKey,
            OriginRowKey: seed.RowKey, AudienceFilterSet: false);
        dialog.LoadDetail(detail, []);
        Assert.Equal("Save draft", okButton.Text);
    }

    [Fact]
    public void CampaignAudienceDialog_shows_all_temperatures_unclipped_and_applies_suggested_filter()
    {
        var parcelId = Guid.NewGuid();
        var detail = new CampaignDetail(
            Guid.NewGuid(), "Signboard leads campaign", null, "",
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30),
            CampaignChannel.Sms, null, "Hello", CampaignAudienceFilter.Everyone,
            CampaignStatus.Draft, null, 0, 1, [], Reason: "Reason", AudienceFilterSet: false);
        var parcels = new[]
        {
            new ParcelDto(parcelId, "Blk 1 Lot 1", "", 200m, "Residential", 1_000_000m, 5_000m,
                20_000m, 2m, ParcelStatus.Available, null, null, null, "TD-1", "T-1", "", "", Guid.Empty, "Owner")
        };

        using var dialog = new CampaignAudienceDialog();
        dialog.CreateControl();
        dialog.PerformLayout();
        dialog.Load(detail, parcels, new CampaignAudienceFilter([LeadTemperature.Warm], [parcelId], LeadSource.Signboard));

        var cold = Field<CheckBox>(dialog, "_cold");
        var warm = Field<CheckBox>(dialog, "_warm");
        var hot = Field<CheckBox>(dialog, "_hot");
        var source = Field<ComboBox>(dialog, "_source");
        var parcelList = Field<CheckedListBox>(dialog, "_parcels");
        var countLabel = Field<Label>(dialog, "_countLabel");

        foreach (var check in new[] { cold, warm, hot })
        {
            Assert.True(check.AutoSize);
            Assert.True(check.Width > 0 && check.Height > 0);
        }
        Assert.True(hot.Right <= source.Left + 2,
            $"_hot right ({hot.Right}) overlaps _source left ({source.Left}).");

        Assert.False(cold.Checked);
        Assert.True(warm.Checked);
        Assert.False(hot.Checked);
        Assert.Equal(LeadSource.Signboard, source.SelectedItem);
        Assert.Single(parcelList.CheckedItems);
        Assert.Contains("Suggested from Business Intelligence", countLabel.Text, StringComparison.Ordinal);
    }

    private static T Field<T>(object target, string name) =>
        (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;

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
