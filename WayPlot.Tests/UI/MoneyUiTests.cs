using System.Reflection;
using System.Windows.Forms;
using WayPlot.UI.Controls;
using WayPlot.Views.Admin.DealsPayments;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using Xunit;

namespace WayPlot.Tests.UI;

/// <summary>
/// Headless checks of the two money screens added in the money-fixes run: the reversal asks for a
/// reason, and the deal card shows the penalty in pesos once the percent is above zero.
/// </summary>
public sealed class MoneyUiTests
{
    private static T Field<T>(object instance, string name) where T : class =>
        (T)(instance.GetType()
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(instance)
            ?? throw new InvalidOperationException($"{name} was not found."));

    private static string LabelText(Control parent, string search)
    {
        foreach (Control child in parent.Controls)
        {
            if (child.Text.Contains(search, StringComparison.Ordinal))
                return child.Text;
            var nested = LabelText(child, search);
            if (nested.Length > 0) return nested;
        }
        return string.Empty;
    }

    [Fact]
    public void Reversal_dialog_asks_for_a_required_reason()
    {
        using var dialog = new ReturnPaymentDialog(isReversal: true);

        Assert.Equal("Reverse payment", dialog.Heading);
        Assert.Contains("This reverses a confirmed payment", LabelText(dialog, "This reverses"));
        Assert.Contains("Reason (required)", LabelText(dialog, "Reason (required)"));
        Assert.True(LabelText(dialog, "Reverse payment").Length > 0);
    }

    [Fact]
    public void Pending_return_dialog_keeps_the_optional_note()
    {
        using var dialog = new ReturnPaymentDialog(isReversal: false);

        Assert.Equal("Return payment", dialog.Heading);
        Assert.Contains("Review note (optional)", LabelText(dialog, "Review note (optional)"));
        Assert.Contains("does not issue a refund", LabelText(dialog, "does not issue"));
    }

    [Fact]
    public void Deal_card_shows_the_penalty_amount_once_the_percent_is_set()
    {
        using var card = new DealCardControl();
        card.Deal = new DealSummaryDto(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Test parcel",
            DealType.Sale, DealStatus.Overdue, 100_000m, 20_000m, 0m, 80_000m, 20m,
            new DateTime(2026, 1, 31), 10_000m, 20_000m, 291, 0, 10, 2m,
            false, "Ana", null, null, null, null);

        var label = Field<Label>(card, "lblPenalty");

        Assert.True(label.Visible);
        Assert.Contains("2% per month", label.Text);
        Assert.Contains("about", label.Text);
        Assert.Contains("3,880", label.Text);
    }

    [Fact]
    public void Deal_card_hides_the_penalty_when_the_percent_is_zero()
    {
        using var card = new DealCardControl();
        card.Deal = new DealSummaryDto(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Test parcel",
            DealType.Sale, DealStatus.Overdue, 100_000m, 20_000m, 0m, 80_000m, 20m,
            new DateTime(2026, 1, 31), 10_000m, 20_000m, 291, 0, 10, 0m,
            false, "Ana", null, null, null, null);

        Assert.False(Field<Label>(card, "lblPenalty").Visible);
    }
}
