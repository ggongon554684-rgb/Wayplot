using WayPlot.UI;
using Xunit;

namespace WayPlot.Tests;

public sealed class StatusStyleRegistryTests
{
    [Fact]
    public void Known_stage_resolves_the_registered_colour()
    {
        Assert.Equal(Theme.Success, StatusStyleRegistry.Resolve("PipelineStage", "Closed"));
        Assert.Equal(Theme.Danger, StatusStyleRegistry.Resolve("PipelineStage", "Lost"));
    }

    [Fact]
    public void Unknown_value_falls_back_to_muted_text()
    {
        Assert.Equal(Theme.TextMuted, StatusStyleRegistry.Resolve("PipelineStage", "NotAStage"));
        Assert.Equal(Theme.TextMuted, StatusStyleRegistry.Resolve("NotACategory", "Closed"));
    }

    [Fact]
    public void Category_and_value_lookup_is_case_insensitive()
    {
        Assert.Equal(Theme.Info, StatusStyleRegistry.Resolve("pipelineSTAGE", "contacted"));
    }

    [Fact]
    public void Runtime_registration_adds_a_new_category()
    {
        const string category = "Phase1bRuntimeTest";
        StatusStyleRegistry.Register(category, "Hot", Theme.Caution);

        Assert.Equal(Theme.Caution, StatusStyleRegistry.Resolve(category, "hot"));
        Assert.Equal(Theme.Caution, StatusStyleRegistry.Resolve("PHASE1BRUNTIMETEST", "HOT"));
    }

    [Fact]
    public void Real_tier_a_status_enums_are_registered()
    {
        Assert.Equal(Theme.Positive, StatusStyleRegistry.Resolve("ParcelStatus", "Available"));
        Assert.Equal(Theme.Caution, StatusStyleRegistry.Resolve("ParcelStatus", "Reserved"));
        Assert.Equal(Theme.InfoColor, StatusStyleRegistry.Resolve("ParcelStatus", "Sold"));
        Assert.Equal(Theme.Viewing, StatusStyleRegistry.Resolve("ParcelStatus", "Leased"));

        Assert.Equal(Theme.Caution, StatusStyleRegistry.Resolve("PaymentStatus", "AwaitingAdmin"));
        Assert.Equal(Theme.Positive, StatusStyleRegistry.Resolve("PaymentStatus", "Confirmed"));
        Assert.Equal(Theme.Negative, StatusStyleRegistry.Resolve("PaymentStatus", "Returned"));
        Assert.Equal(Theme.TextMuted, StatusStyleRegistry.Resolve("PaymentStatus", "Current"));
        Assert.Equal(Theme.TextMuted, StatusStyleRegistry.Resolve("PaymentStatus", "Overdue"));

        Assert.Equal(Theme.Positive, StatusStyleRegistry.Resolve("DealStatus", "Current"));
        Assert.Equal(Theme.Negative, StatusStyleRegistry.Resolve("DealStatus", "Overdue"));
        Assert.Equal(Theme.Positive, StatusStyleRegistry.Resolve("DealStatus", "FullyPaid"));
        Assert.Equal(Theme.TextMuted, StatusStyleRegistry.Resolve("DealStatus", "Cancelled"));
        Assert.Equal(Theme.Negative, StatusStyleRegistry.Resolve("DealStatus", "Defaulted"));

        Assert.Equal(Theme.Caution, StatusStyleRegistry.Resolve("CommissionStatus", "Pending"));
        Assert.Equal(Theme.Positive, StatusStyleRegistry.Resolve("CommissionStatus", "Approved"));
        Assert.Equal(Theme.Positive, StatusStyleRegistry.Resolve("CommissionStatus", "Paid"));
        Assert.Equal(Theme.TextMuted, StatusStyleRegistry.Resolve("CommissionStatus", "Cancelled"));
        Assert.Equal(Theme.Caution, StatusStyleRegistry.Resolve("CommissionStatus", "PaidNeedsReview"));

        Assert.Equal(Theme.Accent, StatusStyleRegistry.Resolve("ContactTag", "Client"));
    }
}
