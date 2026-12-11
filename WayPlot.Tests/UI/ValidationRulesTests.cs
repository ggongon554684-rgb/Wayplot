using WayPlot.UI;
using Xunit;
using WayPlot.UI.Forms;

namespace WayPlot.Tests.UI;

public sealed class ValidationRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Required_rule_rejects_missing_values(string? value)
    {
        Assert.False(ValidationRules.IsSatisfied(true, value));
    }

    [Fact]
    public void Required_rule_accepts_text()
    {
        Assert.True(ValidationRules.IsSatisfied(true, "checked"));
    }

    [Fact]
    public void Optional_rule_is_always_satisfied()
    {
        Assert.True(ValidationRules.IsSatisfied(false, null));
        Assert.True(ValidationRules.IsSatisfied(false, string.Empty));
    }
}
