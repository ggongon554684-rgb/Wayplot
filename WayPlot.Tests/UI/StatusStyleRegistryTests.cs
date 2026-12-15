using System.Drawing;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common;

namespace WayPlot.Tests.UI;

public sealed class StatusStyleRegistryTests
{
    [Fact]
    public void Known_stage_resolves_the_registered_colour()
    {
        AssertPair("PipelineStage", "Closed", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("PipelineStage", "Lost", Theme.PillRedBack, Theme.PillRedText);
    }

    [Fact]
    public void Unknown_value_falls_back_to_muted_text()
    {
        AssertPair("PipelineStage", "NotAStage", Theme.PillNeutralBack, Theme.PillNeutralText);
        AssertPair("NotACategory", "Closed", Theme.PillNeutralBack, Theme.PillNeutralText);
    }

    [Fact]
    public void Category_and_value_lookup_is_case_insensitive()
    {
        AssertPair("pipelineSTAGE", "contacted", Theme.PillBlueBack, Theme.PillBlueText);
    }

    [Fact]
    public void Runtime_registration_adds_a_new_category()
    {
        const string category = "Phase1bRuntimeTest";
        StatusStyleRegistry.Register(category, "Hot", Theme.Caution);

        AssertPair(category, "hot", Theme.PillNeutralBack, Theme.Caution);
        AssertPair("PHASE1BRUNTIMETEST", "HOT", Theme.PillNeutralBack, Theme.Caution);
    }

    [Fact]
    public void Runtime_registration_adds_an_explicit_pair()
    {
        const string category = "P1RuntimePairTest";
        StatusStyleRegistry.Register(category, "Fresh", Theme.PillPurpleBack, Theme.PillPurpleText);

        AssertPair(category, "FRESH", Theme.PillPurpleBack, Theme.PillPurpleText);
    }

    [Fact]
    public void Real_tier_a_status_enums_are_registered()
    {
        AssertPair("PipelineStage", "New", Theme.PillNeutralBack, Theme.PillNeutralText);
        AssertPair("PipelineStage", "Contacted", Theme.PillBlueBack, Theme.PillBlueText);
        AssertPair("PipelineStage", "Viewing", Theme.PillPurpleBack, Theme.PillPurpleText);
        AssertPair("PipelineStage", "Negotiation", Theme.PillAmberBack, Theme.PillAmberText);
        AssertPair("PipelineStage", "Closed", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("PipelineStage", "Lost", Theme.PillRedBack, Theme.PillRedText);

        AssertPair("ParcelStatus", "Available", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("ParcelStatus", "Reserved", Theme.PillAmberBack, Theme.PillAmberText);
        AssertPair("ParcelStatus", "Sold", Theme.PillBlueBack, Theme.PillBlueText);
        AssertPair("ParcelStatus", "Leased", Theme.PillPurpleBack, Theme.PillPurpleText);

        AssertPair("PaymentStatus", "AwaitingAdmin", Theme.PillAmberBack, Theme.PillAmberText);
        AssertPair("PaymentStatus", "Confirmed", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("PaymentStatus", "Returned", Theme.PillRedBack, Theme.PillRedText);
        AssertPair("PaymentStatus", "Current", Theme.PillNeutralBack, Theme.PillNeutralText);
        AssertPair("PaymentStatus", "Overdue", Theme.PillNeutralBack, Theme.PillNeutralText);

        AssertPair("DealStatus", "Current", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("DealStatus", "Overdue", Theme.PillRedBack, Theme.PillRedText);
        AssertPair("DealStatus", "FullyPaid", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("DealStatus", "Cancelled", Theme.PillNeutralBack, Theme.PillNeutralText);
        AssertPair("DealStatus", "Defaulted", Theme.PillRedBack, Theme.PillRedText);

        AssertPair("CommissionStatus", "Pending", Theme.PillAmberBack, Theme.PillAmberText);
        AssertPair("CommissionStatus", "Approved", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("CommissionStatus", "Paid", Theme.PillGreenBack, Theme.PillGreenText);
        AssertPair("CommissionStatus", "Cancelled", Theme.PillNeutralBack, Theme.PillNeutralText);
        AssertPair("CommissionStatus", "PaidNeedsReview", Theme.PillAmberBack, Theme.PillAmberText);

        AssertPair("ContactTag", "Client", Theme.PillNavyBack, Theme.PillNavyText);
    }

    private static void AssertPair(string category, string value, Color back, Color text)
    {
        var style = StatusStyleRegistry.Resolve(category, value);
        Assert.Equal(back, style.Back);
        Assert.Equal(text, style.Text);
        Assert.Equal(text, StatusStyleRegistry.ResolveTextColor(category, value));
    }
}
