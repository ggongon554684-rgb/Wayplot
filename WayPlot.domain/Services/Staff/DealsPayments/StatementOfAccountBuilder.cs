using System.Globalization;
using System.Net;
using System.Text;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;

namespace WayPlot.domain.Services.Staff.DealsPayments;

/// <summary>
/// Renders a self-contained, printable HTML Statement of Account (SOA) from computed deal summary
/// and payment history records, including RA 6552 overdue aging context.
/// </summary>
public static class StatementOfAccountBuilder
{
    private static readonly CultureInfo PesoCulture = CultureInfo.GetCultureInfo("en-PH");

    public static string OverdueAgingLabel(int daysOverdue) => daysOverdue switch
    {
        <= 0 => "Current",
        <= 30 => "1–30 days overdue",
        <= 60 => "31–60 days overdue",
        _ => "60+ days overdue (RA 6552 notice window)"
    };

    public static string BuildHtml(
        DealListItem deal,
        DealSummaryDto summary,
        IReadOnlyList<DealPaymentDto> payments,
        string? companyName,
        DateTime generatedAtLocal)
    {
        ArgumentNullException.ThrowIfNull(deal);
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(payments);

        var business = string.IsNullOrWhiteSpace(companyName) ? "WayPlot Real Estate CRM" : companyName.Trim();
        var aging = OverdueAgingLabel(summary.DaysOverdue);
        var nextDue = summary.NextDueDate is { } dueDate
            ? $"{ShortDate(dueDate)} ({Peso(summary.NextDueAmount ?? 0m)})"
            : "None";

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\">");
        sb.Append("<title>Statement of Account — ").Append(Enc(deal.ContactName)).Append(" (").Append(Enc(deal.ParcelLabel)).AppendLine(")</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:'Segoe UI',Arial,sans-serif;color:#1e293b;margin:32px;max-width:860px;}");
        sb.AppendLine("h1{margin:0 0 4px 0;font-size:22px;} .sub{color:#64748b;font-size:13px;margin-bottom:20px;}");
        sb.AppendLine(".grid{display:grid;grid-template-columns:1fr 1fr;gap:12px 24px;background:#f8fafc;border:1px solid #e2e8f0;padding:16px;border-radius:8px;margin-bottom:20px;}");
        sb.AppendLine(".label{font-size:11px;text-transform:uppercase;color:#64748b;letter-spacing:.04em;} .val{font-size:15px;font-weight:600;margin-top:2px;}");
        sb.AppendLine("table{width:100%;border-collapse:collapse;margin-top:8px;} th,td{text-align:left;padding:8px 10px;border-bottom:1px solid #e2e8f0;font-size:13px;}");
        sb.AppendLine("th{background:#f1f5f9;font-weight:600;color:#475569;} .num{text-align:right;} .footer{margin-top:24px;color:#64748b;font-size:12px;}");
        sb.AppendLine("@media print{body{margin:16px;} .no-print{display:none;}}");
        sb.AppendLine("</style></head><body>");

        sb.Append("<h1>").Append(Enc(business)).AppendLine("</h1>");
        sb.Append("<div class=\"sub\">Statement of Account · Generated ").Append(Enc(generatedAtLocal.ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture))).AppendLine("</div>");

        sb.AppendLine("<div class=\"grid\">");
        AppendField(sb, "Buyer / Client", deal.ContactName);
        AppendField(sb, "Parcel / Lot", deal.ParcelLabel);
        AppendField(sb, "Deal Type & Status", $"{Pretty(summary.DealType ?? DealType.Sale)} · {Pretty(summary.Status)}");
        AppendField(sb, "Assigned Agent", string.IsNullOrWhiteSpace(summary.AgentName) ? "Unassigned" : summary.AgentName);
        AppendField(sb, "Contract Price", Peso(deal.Price));
        AppendField(sb, "Discount", Peso(deal.Discount));
        AppendField(sb, "Net Contract Price", Peso(summary.NetPrice));
        AppendField(sb, "Confirmed Payments", $"{Peso(summary.ConfirmedPaid)} ({summary.PercentPaid:N1}%)");
        AppendField(sb, "Pending Admin Review", Peso(summary.PendingPaymentsTotal));
        AppendField(sb, "Remaining Balance", Peso(summary.Balance));
        AppendField(sb, "Next Due", nextDue);
        AppendField(sb, "Overdue / Aging", summary.OverdueAmount > 0 ? $"{Peso(summary.OverdueAmount)} · {aging}" : aging);
        if (summary.LatePenaltyAmount > 0)
            AppendField(sb, "Late penalty (estimate)",
                $"{Peso(summary.LatePenaltyAmount)} · {summary.LatePenaltyPercentPerMonth:N2}% per month");
        sb.AppendLine("</div>");

        sb.AppendLine("<h2>Payment History</h2>");
        if (payments.Count == 0)
        {
            sb.AppendLine("<p class=\"sub\">No payments have been recorded for this deal yet.</p>");
        }
        else
        {
            sb.AppendLine("<table><thead><tr><th>Date</th><th>Receipt No.</th><th>Method</th><th>Status</th><th>Recorded By</th><th>Note</th><th class=\"num\">Amount</th></tr></thead><tbody>");
            foreach (var payment in payments.OrderBy(p => p.PaidAtUtc))
            {
                sb.Append("<tr>")
                    .Append("<td>").Append(Enc(ShortDate(payment.PaidAtUtc))).Append("</td>")
                    .Append("<td>").Append(Enc(string.IsNullOrWhiteSpace(payment.ReceiptNo) ? "—" : payment.ReceiptNo)).Append("</td>")
                    .Append("<td>").Append(Enc(Pretty(payment.Method))).Append("</td>")
                    .Append("<td>").Append(Enc(Pretty(payment.Status))).Append("</td>")
                    .Append("<td>").Append(Enc(payment.RecordedBy ?? "—")).Append("</td>")
                    .Append("<td>").Append(Enc(payment.ReviewNote ?? "—")).Append("</td>")
                    .Append("<td class=\"num\">").Append(Enc(Peso(payment.Amount))).Append("</td>")
                    .AppendLine("</tr>");
            }
            sb.AppendLine("</tbody></table>");
        }

        sb.AppendLine("<div class=\"footer\">Note: Only Confirmed payments reduce the remaining balance. Pending payments remain under admin review.</div>");
        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static void AppendField(StringBuilder sb, string label, string value) =>
        sb.Append("<div><div class=\"label\">").Append(Enc(label))
            .Append("</div><div class=\"val\">").Append(Enc(value)).AppendLine("</div></div>");

    private static string Enc(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", PesoCulture);

    private static string ShortDate(DateTime utcOrLocal) =>
        (utcOrLocal.Kind == DateTimeKind.Utc ? utcOrLocal.ToLocalTime() : utcOrLocal)
            .ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

    private static string Pretty<T>(T value) where T : struct, Enum
    {
        if (value is PaymentMethod.GCash) return "GCash";
        if (value is PaymentMethod.BankTransfer) return "Bank transfer";
        if (value is PaymentStatus.AwaitingAdmin) return "Awaiting admin";
        if (value is DealStatus.FullyPaid) return "Fully paid";

        var raw = value.ToString();
        var sb = new StringBuilder(raw.Length + 4);
        for (var i = 0; i < raw.Length; i++)
        {
            var ch = raw[i];
            if (i > 0 && char.IsUpper(ch) && !char.IsUpper(raw[i - 1]))
                sb.Append(' ').Append(char.ToLowerInvariant(ch));
            else
                sb.Append(ch);
        }
        return sb.ToString();
    }
}
