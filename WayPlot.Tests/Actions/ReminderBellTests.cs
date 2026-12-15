using WayPlot.UI;
using Xunit;
using WayPlot.UI.Controls;

namespace WayPlot.Tests.Actions;

/// <summary>
/// The header bell's text rules. The count is also spoken, so the badge never relies on colour.
/// </summary>
public sealed class ReminderBellTests
{
    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "1")]
    [InlineData(22, "22")]
    [InlineData(99, "99")]
    [InlineData(100, "99+")]
    [InlineData(1234, "99+")]
    public void The_badge_never_outgrows_its_room(int count, string expected) =>
        Assert.Equal(expected, ReminderBell.BadgeText(count));

    [Fact]
    public void The_bell_says_its_count_out_loud()
    {
        using var bell = new ReminderBell();

        Assert.Equal("Reminders, none", bell.AccessibleName);
        Assert.True(bell.TabStop, "The bell must be reachable from the keyboard.");

        bell.Count = 7;
        Assert.Equal("Reminders, 7", bell.AccessibleName);

        bell.Count = -3;
        Assert.Equal(0, bell.Count);
        Assert.Equal("Reminders, none", bell.AccessibleName);
    }
}
