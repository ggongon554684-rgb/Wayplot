using WayPlot.domain.Services.Staff.DealsPayments;
using Xunit;

namespace WayPlot.Tests.DealsPayments;

public sealed class PaymentReversalRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Reversal_needs_a_reason(string? reason)
    {
        Assert.Equal("Enter the reason for reversing this confirmed payment.",
            PaymentReversalRules.ValidateReason(reason));
    }

    [Fact]
    public void Reversal_accepts_a_reason_and_rejects_a_very_long_one()
    {
        Assert.Null(PaymentReversalRules.ValidateReason("  Check bounced. "));
        Assert.NotNull(PaymentReversalRules.ValidateReason(new string('x', 501)));
    }

    [Fact]
    public void Reversal_is_refused_when_landowner_payouts_would_be_uncovered()
    {
        var failure = PaymentReversalRules.ValidatePayoutCoverage(
            confirmedAfterReversal: 50_000m, totalLandownerPayouts: 80_000m);

        Assert.NotNull(failure);
        Assert.Contains("₱80,000.00", failure);
        Assert.Contains("₱50,000.00", failure);
    }

    [Fact]
    public void Reversal_is_refused_when_a_commission_was_already_paid()
    {
        var failure = PaymentReversalRules.ValidateNoPaidPayouts(paidCommissions: 1, paidReferralBonuses: 0);

        Assert.NotNull(failure);
        Assert.Contains("a commission", failure);
        Assert.Contains("already marked Paid", failure);
    }

    [Fact]
    public void Reversal_is_refused_when_a_referral_bonus_was_already_paid()
    {
        var failure = PaymentReversalRules.ValidateNoPaidPayouts(paidCommissions: 0, paidReferralBonuses: 2);

        Assert.NotNull(failure);
        Assert.Contains("a referral bonus", failure);
    }

    [Fact]
    public void Reversal_names_both_paid_payouts()
    {
        var failure = PaymentReversalRules.ValidateNoPaidPayouts(paidCommissions: 1, paidReferralBonuses: 1);

        Assert.NotNull(failure);
        Assert.Contains("a commission and a referral bonus", failure);
    }

    [Fact]
    public void Reversal_is_allowed_when_no_payout_is_paid()
    {
        Assert.Null(PaymentReversalRules.ValidateNoPaidPayouts(paidCommissions: 0, paidReferralBonuses: 0));
    }

    [Fact]
    public void Reversal_is_allowed_when_payouts_stay_covered()
    {
        Assert.Null(PaymentReversalRules.ValidatePayoutCoverage(
            confirmedAfterReversal: 80_000m, totalLandownerPayouts: 80_000m));
        Assert.Null(PaymentReversalRules.ValidatePayoutCoverage(
            confirmedAfterReversal: 90_000m, totalLandownerPayouts: 10_000m));
    }

    [Theory]
    [InlineData(0, 2, 30, 0)]
    [InlineData(10_000, 0, 30, 0)]
    [InlineData(10_000, 2, 0, 0)]
    [InlineData(10_000, 2, 30, 200)]
    [InlineData(10_000, 2, 15, 100)]
    [InlineData(220_000, 2, 291, 42_680)]
    public void Late_penalty_is_prorated_by_days_overdue(
        decimal overdue, decimal percentPerMonth, int daysOverdue, decimal expected)
    {
        Assert.Equal(expected, LatePenaltyRules.Amount(overdue, percentPerMonth, daysOverdue));
    }
}
