using WayPlot.domain.Services.Staff.Actions;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
using WayPlot.UI.Presentation;

namespace WayPlot.Tests.Actions;

/// <summary>
/// The bell's panel is a glance, not a second inbox: it shows the top of the urgent-first list and
/// says each row out loud, because an owner-drawn row is invisible to a screen reader.
/// </summary>
public sealed class ReminderPopupTests
{
    [Fact]
    public void The_panel_shows_the_top_of_the_urgent_first_list()
    {
        var items = Enumerable.Range(0, 9)
            .Select(index => Item($"Contact {index}", ActionKind.LeadWentQuiet, index))
            .ToList();

        var shown = ReminderPopup.Recent(items, ReminderPopup.MaxRows);

        Assert.Equal(ReminderPopup.MaxRows, shown.Count);
        Assert.Equal(items.Take(ReminderPopup.MaxRows).Select(item => item.Signature),
            shown.Select(item => item.Signature));
    }

    [Fact]
    public void A_short_inbox_is_shown_whole()
    {
        var items = new[]
        {
            Item("Victor Reyes", ActionKind.PaymentOverdue, 93),
            Item("Ursula Lim", ActionKind.PaymentOverdue, 3)
        };

        Assert.Equal(items, ReminderPopup.Recent(items, ReminderPopup.MaxRows));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void The_panel_can_be_asked_for_no_rows(int max) =>
        Assert.Empty(ReminderPopup.Recent([Item("Ana", ActionKind.ViewingSoon, 1)], max));

    [Fact]
    public void A_payment_row_is_spoken_with_its_age_and_contact()
    {
        var item = Item("Victor Reyes", ActionKind.PaymentOverdue, 93);

        Assert.Equal("Payment overdue: Victor Reyes, 93 days late", ReminderText.Spoken(item));
        Assert.Equal("93 days late", ReminderText.When(item));
    }

    [Fact]
    public void A_single_day_is_spoken_in_the_singular()
    {
        Assert.Equal("1 day late", ReminderText.When(Item("Ana", ActionKind.PaymentOverdue, 1)));
        Assert.Equal("1 day quiet", ReminderText.When(Item("Ben", ActionKind.LeadWentQuiet, 1)));
        Assert.Equal("today", ReminderText.When(Item("Cara", ActionKind.ViewingSoon, 0)));
        Assert.Equal("in 2 days", ReminderText.When(Item("Dan", ActionKind.ViewingSoon, 2)));
        Assert.Equal("passed 4 days ago", ReminderText.When(Item("Eve", ActionKind.ViewingOutcomeMissing, 4)));
    }

    private static ActionItem Item(string contact, ActionKind kind, int days) =>
        new(kind, Guid.NewGuid(), null, contact, "Blk 1 Lot 1", "Ana (Tenant B)", "detail",
            null, null, days, $"{kind}|{contact}|{days}");
}
