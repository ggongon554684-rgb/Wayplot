using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Entities;

namespace WayPlot.UI.Presentation;

/// <summary>
/// How a reminder is worded in one place, so the Actions screen and the bell's panel can never drift
/// apart about what "3 days late" or "Payment overdue" means.
/// </summary>
public static class ReminderText
{
    /// <summary>The kind on its own, for a single reminder rather than a group heading.</summary>
    public static string KindLabel(ActionKind kind) => kind switch
    {
        ActionKind.PaymentOverdue => "Payment overdue",
        ActionKind.ViewingOutcomeMissing => "Viewing without an outcome",
        ActionKind.ViewingSoon => "Viewing coming up",
        ActionKind.PaymentDueSoon => "Payment due soon",
        _ => "Lead gone quiet"
    };

    /// <summary>The time part of a reminder, phrased against now.</summary>
    public static string When(ActionItem item) => item.Kind switch
    {
        ActionKind.PaymentOverdue => $"{Days(item.Days)} late",
        ActionKind.ViewingOutcomeMissing => $"passed {Days(item.Days)} ago",
        ActionKind.ViewingSoon or ActionKind.PaymentDueSoon => item.Days == 0 ? "today" : $"in {Days(item.Days)}",
        _ => $"{Days(item.Days)} quiet"
    };

    /// <summary>What a row says to a screen reader, where the drawn layout is not available.</summary>
    public static string Spoken(ActionItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return $"{KindLabel(item.Kind)}: {item.ContactName}, {When(item)}";
    }

    private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";
}
