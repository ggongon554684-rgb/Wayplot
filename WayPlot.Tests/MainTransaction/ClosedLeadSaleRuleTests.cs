using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;
using Xunit;

namespace WayPlot.Tests.MainTransaction;

public sealed class ClosedLeadSaleRuleTests
{
    [Theory]
    [InlineData(LeadStage.Closed)]
    [InlineData(LeadStage.Lost)]
    public void RequestClosed_refuses_a_finished_customer(LeadStage stage)
    {
        var lead = new Lead { Id = Guid.NewGuid(), Stage = stage };

        var result = PipelineRules.CanRequestClosed(lead, LeadStage.Negotiation);

        Assert.False(result.Ok);
        Assert.Equal("This customer is already finished; a sale cannot be requested again.", result.Message);
    }

    [Fact]
    public void RequestClosed_allows_the_configured_closing_stage()
    {
        var lead = new Lead { Id = Guid.NewGuid(), Stage = LeadStage.Negotiation };

        var result = PipelineRules.CanRequestClosed(lead, LeadStage.Negotiation);

        Assert.True(result.Ok);
    }
}
