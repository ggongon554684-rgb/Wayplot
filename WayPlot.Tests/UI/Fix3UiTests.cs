using System.Drawing;
using System.Windows.Forms;
using WayPlot.UI;
using Xunit;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;

namespace WayPlot.Tests.UI;

/// <summary>
/// FIX3 headless proof. No rendering, snapshots, harness runs or simulated-DPI sessions (S16):
/// these tests inspect real control trees and a pure DPI helper only.
/// </summary>
public sealed class Fix3UiTests
{
    // ---------------------------------------------------------------- A. recipient card

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Recipient_card_descendants_use_only_transparent_or_exact_fill_backgrounds(bool selected)
    {
        using var card = new RecipientCardControl
        {
            PersonName = "All recipients",
            Caption = "Whole workspace",
            PaidValue = "₱0.00",
            PendingValue = "₱0.00",
            WarningCount = 1,
            Selected = selected
        };

        Assert.Equal(Theme.Surface, card.BackColor);
        Assert.Equal(selected ? Theme.Primary : Theme.Border, card.BorderColor);

        foreach (var child in FindControls<Control>(card))
        {
            Assert.True(
                child.BackColor == Color.Transparent || child.BackColor == card.BackColor,
                $"{child.GetType().Name} '{child.Name}' has BackColor {child.BackColor}; "
                + $"expected Transparent or {card.BackColor}.");
        }

        foreach (var container in FindControls<Control>(card)
                     .Where(item => item is Panel or TableLayoutPanel))
        {
            Assert.True(
                container.BackColor == Color.Transparent || container.BackColor == card.BackColor,
                $"Inner container {container.GetType().Name} must not use a different opaque fill.");
        }
    }

    [Fact]
    public void Recipient_card_keeps_the_all_recipients_and_whole_workspace_text()
    {
        using var card = new RecipientCardControl
        {
            PersonName = "All recipients",
            Caption = "Whole workspace"
        };

        var values = FindControls<Label>(card).Select(label => label.Text).ToArray();
        Assert.Contains("All recipients", values);
        Assert.Contains("Whole workspace", values);
        Assert.Equal("All recipients", card.AccessibleName);
    }

    // ---------------------------------------------------------------- B. filter-card scaling

    [Theory]
    [InlineData(96, 32, 12, 88, 56)]
    [InlineData(120, 40, 15, 110, 70)]
    [InlineData(144, 48, 18, 132, 84)]
    public void Filter_card_scale_and_measure_are_pure_at_96_120_144_dpi(
        int dpi, int scaledControl, int scaledPadding, int tallCardHeight, int shortCardHeight)
    {
        Assert.Equal(scaledControl, FilterCardLayout.Scale(Theme.ControlHeight, dpi));
        Assert.Equal(scaledPadding, FilterCardLayout.Scale(Theme.SpaceMd, dpi));

        var shortCard = FilterCardLayout.Measure(Theme.ControlHeight, Theme.SpaceMd, dpi);
        Assert.Equal(scaledControl, shortCard.ContentHeight);
        Assert.Equal(scaledPadding, shortCard.TopPadding);
        Assert.Equal(scaledPadding, shortCard.BottomPadding);
        Assert.Equal(shortCardHeight, shortCard.CardHeight);

        var tallCard = FilterCardLayout.Measure(64, Theme.SpaceMd, dpi);
        Assert.Equal(tallCardHeight, tallCard.CardHeight);
        Assert.True(tallCard.CardHeight > shortCard.CardHeight,
            "A taller child must make the card taller; there is no fixed cap.");
    }

    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    public void Filter_card_padding_never_drops_below_12_logical_px(int dpi)
    {
        var measured = FilterCardLayout.Measure(Theme.ControlHeight, 4, dpi);

        Assert.Equal(FilterCardLayout.Scale(Theme.SpaceMd, dpi), measured.TopPadding);
        Assert.Equal(FilterCardLayout.Scale(Theme.SpaceMd, dpi), measured.BottomPadding);
        Assert.Equal(measured.ContentHeight + measured.TopPadding + measured.BottomPadding,
            measured.CardHeight);
    }

    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    public void Filter_card_logical_round_trip_preserves_the_measured_content_height(int dpi)
    {
        const int logical = 72;
        var device = FilterCardLayout.Scale(logical, dpi);

        Assert.Equal(logical, FilterCardLayout.ToLogical(device, dpi));
    }

    // ------------------------------------------------------------------------- helpers

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }
}
