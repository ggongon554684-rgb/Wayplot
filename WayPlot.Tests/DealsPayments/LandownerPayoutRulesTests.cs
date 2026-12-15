using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;
using Xunit;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Tests.DealsPayments;

public sealed class LandownerPayoutRulesTests
{
    [Fact]
    public void Amount_must_be_positive_with_at_most_two_decimal_places()
    {
        Assert.NotNull(LandownerPayoutRules.ValidateAmount(0m));
        Assert.NotNull(LandownerPayoutRules.ValidateAmount(1.001m));
        Assert.Null(LandownerPayoutRules.ValidateAmount(0.01m));
        Assert.Null(LandownerPayoutRules.ValidateAmount(LandownerPayoutRules.MaximumAmount));
        Assert.NotNull(LandownerPayoutRules.ValidateAmount(LandownerPayoutRules.MaximumAmount + 0.01m));
    }

    [Fact]
    public void Reference_is_trimmed_and_limited_to_one_hundred_characters()
    {
        var normalized = LandownerPayoutRules.NormalizeReference("  transfer-42  ");

        Assert.Equal("transfer-42", normalized);
        Assert.Null(LandownerPayoutRules.ValidateReference(normalized));
        Assert.NotNull(LandownerPayoutRules.ValidateReference(""));
        Assert.NotNull(LandownerPayoutRules.ValidateReference(new string('x', 101)));
        Assert.Null(LandownerPayoutRules.ValidateReference(new string('x', 100)));
    }

    [Theory]
    [InlineData(DealStatus.Current, true, true)]
    [InlineData(DealStatus.Overdue, true, true)]
    [InlineData(DealStatus.FullyPaid, true, true)]
    [InlineData(DealStatus.Current, false, false)]
    [InlineData(DealStatus.Cancelled, true, false)]
    [InlineData(DealStatus.Defaulted, true, false)]
    public void Eligibility_requires_confirmation_and_an_allowed_status(
        DealStatus status,
        bool confirmed,
        bool eligible)
    {
        var failure = LandownerPayoutRules.EligibilityFailure(
            status,
            confirmed ? DateTime.UtcNow : null);

        Assert.Equal(eligible, failure is null);
    }

    [Fact]
    public void Only_confirmed_payments_count_toward_the_payout_cap()
    {
        Payment[] payments =
        [
            new() { Amount = 75m, Status = PaymentStatus.Confirmed },
            new() { Amount = 400m, Status = PaymentStatus.AwaitingAdmin },
            new() { Amount = 200m, Status = PaymentStatus.Returned }
        ];

        var received = LandownerPayoutRules.ConfirmedPaymentsReceived(payments);
        var remaining = LandownerPayoutRules.RemainingPayable(received, 25m);

        Assert.Equal(75m, received);
        Assert.Equal(50m, remaining);
        Assert.Null(LandownerPayoutRules.ValidateAgainstRemaining(50m, remaining));
        Assert.NotNull(LandownerPayoutRules.ValidateAgainstRemaining(50.01m, remaining));
    }

    [Fact]
    public void Duplicate_reference_and_amount_match_ignoring_case_after_trim()
    {
        LandownerPayout[] payouts = [new() { Reference = "Wire-9", Amount = 125.50m }];

        Assert.True(LandownerPayoutRules.IsDuplicate(payouts, "wire-9", 125.50m));
        Assert.False(LandownerPayoutRules.IsDuplicate(payouts, "wire-9", 125.51m));
        Assert.False(LandownerPayoutRules.IsDuplicate(payouts, "wire-10", 125.50m));
    }

    [Fact]
    public void Payout_date_uses_local_midnight_and_refuses_future_dates()
    {
        var localDate = new DateTime(2026, 11, 19, 16, 30, 0);
        var expectedUtc = DateTime.SpecifyKind(localDate.Date, DateTimeKind.Local).ToUniversalTime();

        Assert.Equal(expectedUtc, LandownerPayoutRules.ToUtc(localDate));
        Assert.Null(LandownerPayoutRules.ValidateDate(expectedUtc, expectedUtc));
        Assert.NotNull(LandownerPayoutRules.ValidateDate(expectedUtc.AddTicks(1), expectedUtc));
    }
}
