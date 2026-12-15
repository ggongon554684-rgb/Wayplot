using WayPlot.UI;
using WayPlot.UI.Layout;
using Xunit;

namespace WayPlot.Tests.UI;

/// <summary>
/// LIVE-FIX L2. The sign-in card docks Fill, so the dialog is grown by the height the card body
/// needs. These are the pure arithmetic checks at the default 100 percent and at 125 percent DPI.
/// </summary>
public sealed class LoginLayoutTests
{
    // The card body (credentials section, message line, register link) is drawn at about 240
    // logical pixels; the device values below are 240 x DPI / 96.
    [Theory]
    [InlineData(96, 240)]
    [InlineData(120, 300)]
    [InlineData(144, 360)]
    public void Required_height_includes_the_padding_above_and_below_the_card_body(int dpi, int bodyHeight)
    {
        var padding = Scale(Theme.SpaceLg, dpi);
        var required = LoginCardLayout.RequiredHeight(padding, bodyHeight, padding);
        Assert.Equal(bodyHeight + padding * 2, required);
    }

    [Theory]
    [InlineData(96, 240, 260, 0)]
    [InlineData(96, 240, 200, 40)]
    [InlineData(120, 300, 260, 40)]
    [InlineData(144, 360, 300, 60)]
    public void The_dialog_grows_only_by_the_shortfall(
        int dpi, int required, int available, int expectedShortfall)
    {
        var shortfall = LoginCardLayout.Shortfall(required, available);
        Assert.Equal(expectedShortfall, shortfall);

        // Growing the client height by the shortfall makes the card body fit exactly.
        var grown = LoginCardLayout.GrownHeight(available, shortfall);
        Assert.True(grown >= required);
        Assert.Equal(grown, available + expectedShortfall);
        _ = dpi;
    }

    [Fact]
    public void A_negative_shortfall_never_shrinks_the_dialog()
    {
        Assert.Equal(0, LoginCardLayout.Shortfall(100, 400));
        Assert.Equal(400, LoginCardLayout.GrownHeight(400, -30));
        Assert.Equal(400, LoginCardLayout.GrownHeight(400, 0));
    }

    private static int Scale(int logical, int dpi) => (int)Math.Round(logical * dpi / 96.0);
}
