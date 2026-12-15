using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// Plain-English explanation of one drilldown row. It is built only from what the dashboard already
/// computed: the row's own cells, the table's own description and the table's stable key. It never
/// invents a number, never queries anything and never reads a clock, so the same row always reads
/// the same way.
///
/// Three answers, in this order:
/// 1. what the row is,
/// 2. how the number on it was worked out,
/// 3. what a Tenant Admin can do about it.
/// </summary>
public static class BiRowAnalysis
{
    public const string WhatLabel = "What this is";
    public const string HowLabel = "How it is worked out";
    public const string ActionLabel = "What a Tenant Admin can do";

    /// <summary>The three-paragraph explanation for one row of one table.</summary>
    public static string Build(BiDrilldown drilldown, BiDrillRow row)
    {
        ArgumentNullException.ThrowIfNull(drilldown);
        ArgumentNullException.ThrowIfNull(row);

        return string.Join(
            Environment.NewLine,
            $"{WhatLabel}: {What(drilldown, row)}",
            $"{HowLabel}: {How(drilldown, row)}",
            $"{ActionLabel}: {Action(drilldown.Key)}");
    }

    private static string What(BiDrilldown drilldown, BiDrillRow row)
    {
        var pairs = new List<string>(drilldown.Columns.Count);
        for (var index = 0; index < drilldown.Columns.Count && index < row.Cells.Count; index++)
        {
            var column = drilldown.Columns[index];
            var cell = row.Cells[index];
            if (string.IsNullOrWhiteSpace(cell)) continue;
            pairs.Add($"{column.Name.ToLowerInvariant()} {cell}");
        }

        return pairs.Count == 0
            ? $"one row of the table \"{drilldown.Title}\"."
            : $"one row of \"{drilldown.Title}\" — {string.Join(", ", pairs)}.";
    }

    private static string How(BiDrilldown drilldown, BiDrillRow row)
    {
        var numbers = new List<string>();
        for (var index = 0; index < drilldown.Columns.Count && index < row.Cells.Count; index++)
        {
            if (!drilldown.Columns[index].IsNumeric) continue;
            if (string.IsNullOrWhiteSpace(row.Cells[index])) continue;
            numbers.Add($"{drilldown.Columns[index].Name.ToLowerInvariant()} {row.Cells[index]}");
        }

        var rule = string.IsNullOrWhiteSpace(drilldown.Description)
            ? "The dashboard built this row from the records inside the selected period."
            : drilldown.Description.Trim();

        if (numbers.Count == 0)
            return $"{rule} The row itself is a record on the list, so it carries no computed figure.";

        var total = string.IsNullOrWhiteSpace(drilldown.TotalLabel) || string.IsNullOrWhiteSpace(drilldown.TotalValue)
            ? string.Empty
            : $" The table total is {drilldown.TotalLabel.ToLowerInvariant()} {drilldown.TotalValue}.";

        return numbers.Count == 1
            ? $"{rule} The single figure on this row ({numbers[0]}) is the one the dashboard computed for it.{total}"
            : $"{rule} The figures on this row ({string.Join(", ", numbers)}) are the ones the dashboard computed for it.{total}";
    }

    /// <summary>
    /// The action offered for a row, keyed on the table's stable key. An unknown key gets the
    /// honest general answer rather than an invented one.
    /// </summary>
    private static string Action(string key) => key switch
    {
        "pipeline" => "Review the open deals on Deals & payments, chase the overdue payments, and "
                      + "reassign a stalled account on the Team screen.",
        "collections" => "Confirm a payment awaiting approval on Deals & payments, or record the "
                         + "collection there when the buyer has paid.",
        "closed" => "Open the deal on Deals & payments to check its payment schedule, or export the "
                    + "row from this dashboard for a record.",
        "pending-commissions" => "Approve and then pay the commission on the Review screen; a "
                                 + "referral bonus is paid the same way.",
        "conversion" => "Check the leads that are still open in Pipeline summary and move each one to "
                        + "its real stage, or record why it was lost.",
        "open-leads" => "Open the lead's file from Pipeline summary or the Parcel map, log the next "
                        + "interaction, or reassign it on the Team screen.",
        "trend" => "Compare the two series for the month, then open the Collections or Commissions "
                   + "table for the same period to see the records behind the gap.",
        "deals-status" => "Open the deals in that status on Deals & payments; a defaulted or "
                          + "cancelled deal needs its schedule reviewed there.",
        "lead-source" => "Ask the agents to keep the source accurate when they capture a lead; the "
                         + "campaigns screen then shows which offer actually brought people in.",
        "funnel" => "Review where the largest drop is and coach the agent who owns those leads from "
                    + "the Team screen.",
        "agents" => "Open the agent's rows in the tables above, or reassign work on the Team screen "
                    + "when one agent is carrying too much.",
        "methods" => "Check the payments recorded under that method on Deals & payments; a missing "
                     + "method is usually a payment recorded with the wrong method.",
        "service-cases" => "Open the case in Contacts > Feedback & cases, assign it, resolve it with a "
                           + "note, or archive it with a reason on the Review screen.",
        "campaigns-deleted" => "Read the reason before running a similar campaign again; a lot that "
                               + "is no longer available or a changed offer needs a new campaign on "
                               + "the Campaigns screen.",
        "branches-rollup" => "Filter Business intelligence to that branch to inspect its agents and deals, "
                             + "or open Branches & splits to review its staff, parcels, and commission split.",
        _ => "Open the record's own screen from the first column of the row to act on it."
    };
}
