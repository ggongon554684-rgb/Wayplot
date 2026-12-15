using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff;
using Xunit;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.Tests.Actions;

/// <summary>
/// The Actions reminders against the documented flows: a viewing is flagged in the week before it and
/// when its outcome is missing, a lead is flagged after 3 quiet days, and a payment is flagged in the
/// week before it is due and while it is overdue.
/// </summary>
public sealed class ActionInboxTests
{
    private static readonly DateTime Now = new(2026, 11, 27, 9, 0, 0, DateTimeKind.Local);

    [Fact]
    public void A_viewing_inside_the_week_is_a_reminder_and_one_beyond_it_is_not()
    {
        var inbox = ActionInboxBuilder.Build(
            [Lead(appointment: Now.AddDays(5))], [], ActionRules.Default, Now);

        var item = Assert.Single(inbox.Items);
        Assert.Equal(ActionKind.ViewingSoon, item.Kind);
        Assert.Equal(5, item.Days);
        Assert.Contains("Viewing in 5 days", item.Detail);

        var later = ActionInboxBuilder.Build(
            [Lead(appointment: Now.AddDays(30))], [], ActionRules.Default, Now);
        Assert.Empty(later.Items);
    }

    [Fact]
    public void A_viewing_date_that_passed_while_the_lead_is_still_in_viewing_asks_for_the_outcome()
    {
        var inbox = ActionInboxBuilder.Build(
            [Lead(stage: LeadStage.Viewing, appointment: Now.AddDays(-2), lastActivityDaysAgo: 2)],
            [], ActionRules.Default, Now);

        var item = Assert.Single(inbox.Items);
        Assert.Equal(ActionKind.ViewingOutcomeMissing, item.Kind);
        Assert.Equal(2, item.Days);
        Assert.True(item.IsUrgent);
        Assert.Contains("log its outcome", item.Detail);
    }

    [Fact]
    public void A_lead_that_moved_past_the_viewing_gets_no_outcome_reminder()
    {
        var inbox = ActionInboxBuilder.Build(
            [Lead(stage: LeadStage.Negotiation, appointment: Now.AddDays(-2), lastActivityDaysAgo: 1)],
            [], ActionRules.Default, Now);

        Assert.Empty(inbox.Items);
    }

    [Fact]
    public void A_quiet_lead_appears_after_three_days_and_not_before()
    {
        var quiet = ActionInboxBuilder.Build(
            [Lead(lastActivityDaysAgo: 4)], [], ActionRules.Default, Now);
        var item = Assert.Single(quiet.Items);
        Assert.Equal(ActionKind.LeadWentQuiet, item.Kind);
        Assert.Equal(4, item.Days);
        Assert.Contains("No activity for 4 days", item.Detail);

        var fresh = ActionInboxBuilder.Build(
            [Lead(lastActivityDaysAgo: 2)], [], ActionRules.Default, Now);
        Assert.Empty(fresh.Items);
    }

    [Fact]
    public void Closed_and_lost_leads_are_never_nagged()
    {
        var inbox = ActionInboxBuilder.Build(
            [Lead(stage: LeadStage.Closed, lastActivityDaysAgo: 90),
             Lead(stage: LeadStage.Lost, lastActivityDaysAgo: 90)],
            [], ActionRules.Default, Now);

        Assert.Empty(inbox.Items);
    }

    [Fact]
    public void A_payment_is_flagged_in_the_week_before_and_while_it_is_overdue()
    {
        var dueSoon = ActionInboxBuilder.Build([], [Deal(dueInDays: 3, amount: 12500m)],
            ActionRules.Default, Now);
        var soon = Assert.Single(dueSoon.Items);
        Assert.Equal(ActionKind.PaymentDueSoon, soon.Kind);
        Assert.Equal(3, soon.Days);
        Assert.Equal(12500m, soon.Amount);
        Assert.Contains("₱12,500.00 is due in 3 days", soon.Detail);

        var overdue = ActionInboxBuilder.Build([], [Deal(dueInDays: -4, amount: 12500m)],
            ActionRules.Default, Now);
        var late = Assert.Single(overdue.Items);
        Assert.Equal(ActionKind.PaymentOverdue, late.Kind);
        Assert.Equal(4, late.Days);
        Assert.True(late.IsUrgent);
        Assert.Contains("was due on", late.Detail);
    }

    [Fact]
    public void A_payment_further_than_the_lead_period_is_not_a_reminder()
    {
        Assert.Empty(ActionInboxBuilder.Build([], [Deal(dueInDays: 20, amount: 500m)],
            ActionRules.Default, Now).Items);
    }

    [Fact]
    public void Overdue_money_and_missing_viewing_outcomes_come_before_softer_nudges()
    {
        var inbox = ActionInboxBuilder.Build(
            [Lead(lastActivityDaysAgo: 9),
             Lead(stage: LeadStage.Viewing, appointment: Now.AddDays(-1), lastActivityDaysAgo: 1),
             Lead(appointment: Now.AddDays(2))],
            [Deal(dueInDays: -2, amount: 100m), Deal(dueInDays: 1, amount: 200m)],
            ActionRules.Default, Now);

        Assert.Equal(
            [ActionKind.PaymentOverdue, ActionKind.ViewingOutcomeMissing, ActionKind.ViewingSoon,
             ActionKind.PaymentDueSoon, ActionKind.LeadWentQuiet],
            inbox.Items.Select(item => item.Kind));
    }

    [Fact]
    public void A_tenant_can_shorten_or_lengthen_the_periods()
    {
        var rules = ActionRulesJson.Read("{\"quietDays\":1,\"paymentLeadDays\":30}");

        Assert.Equal(1, rules.QuietDays);
        Assert.Equal(30, rules.PaymentLeadDays);
        Assert.Equal(ActionRules.Default.ViewingLeadDays, rules.ViewingLeadDays);

        Assert.Single(ActionInboxBuilder.Build([Lead(lastActivityDaysAgo: 1)], [], rules, Now).Items);
        Assert.Single(ActionInboxBuilder.Build([], [Deal(dueInDays: 25, amount: 10m)], rules, Now).Items);
    }

    [Fact]
    public void Instructions_fall_back_to_the_documented_periods()
    {
        Assert.Equal(ActionRules.Default, ActionRulesJson.Read(null));
        Assert.Equal(ActionRules.Default, ActionRulesJson.Read("not json"));
        Assert.Equal(ActionRules.Default, ActionRulesJson.Read("{\"quietDays\":0}"));
        Assert.Equal(1, ActionRulesJson.Read("{\"quietDays\":1}").QuietDays);
    }

    [Fact]
    public void The_caption_counts_what_is_on_the_screen()
    {
        var inbox = ActionInboxBuilder.Build(
            [Lead(lastActivityDaysAgo: 9)], [Deal(dueInDays: -1, amount: 100m)], ActionRules.Default, Now);

        Assert.Contains("2 reminder(s)", inbox.Caption);
        Assert.Contains("1 overdue payment(s)", inbox.Caption);
        Assert.Contains("1 quiet lead(s)", inbox.Caption);
    }

    [Fact]
    public void A_dismissed_viewing_reminder_comes_back_when_the_date_changes()
    {
        var leadId = Guid.NewGuid();
        var lead = new ActionLeadRow(leadId, "Maria Santos", "Blk 1 Lot 2", "Ana (Tenant B)",
            LeadStage.Contacted, Now.AddDays(3), Now);

        var item = Assert.Single(ActionInboxBuilder.Build([lead], [], ActionRules.Default, Now).Items);
        var dismissals = new[] { new ActionDismissal(item.Signature, Now, Guid.NewGuid()) };

        Assert.Empty(ActionInboxBuilder.Build([lead], [], ActionRules.Default, Now, dismissals).Items);

        // A new viewing date is a new fact, so dismissing the old reminder must not hide it.
        var moved = lead with { AppointmentAtUtc = Now.AddDays(4) };
        Assert.Single(ActionInboxBuilder.Build([moved], [], ActionRules.Default, Now, dismissals).Items);
    }

    [Fact]
    public void A_dismissed_quiet_reminder_comes_back_for_the_next_quiet_spell()
    {
        var leadId = Guid.NewGuid();
        var lead = new ActionLeadRow(leadId, "Maria Santos", "Blk 1 Lot 2", "Ana (Tenant B)",
            LeadStage.Contacted, null, Now.AddDays(-6));

        var item = Assert.Single(ActionInboxBuilder.Build([lead], [], ActionRules.Default, Now).Items);
        Assert.Equal(ActionKind.LeadWentQuiet, item.Kind);
        var dismissals = new[] { new ActionDismissal(item.Signature, Now, Guid.NewGuid()) };

        Assert.Empty(ActionInboxBuilder.Build([lead], [], ActionRules.Default, Now, dismissals).Items);

        // Activity clears the reminder anyway, and a later quiet spell raises a new one.
        var afterActivity = lead with { LastActivityAtUtc = Now.AddDays(-5) };
        Assert.Single(ActionInboxBuilder.Build([afterActivity], [], ActionRules.Default, Now, dismissals).Items);
    }

    [Fact]
    public void Dismissals_round_trip_with_the_staff_who_cleared_them()
    {
        var at = new DateTime(2026, 11, 27, 9, 0, 0, DateTimeKind.Utc);
        var staff = Guid.NewGuid();

        var read = ActionDismissalJson.Read(
            ActionDismissalJson.Write([new ActionDismissal("viewing|a|1", at, staff)]));
        var one = Assert.Single(read);
        Assert.Equal("viewing|a|1", one.Signature);
        Assert.Equal(at, one.DismissedAtUtc);
        Assert.Equal(staff, one.StaffId);

        Assert.Empty(ActionDismissalJson.Read(null));
        Assert.Empty(ActionDismissalJson.Read("not json"));

        // Clearing the same reminder again replaces its entry instead of adding a duplicate.
        var replaced = ActionDismissalJson.Add(read, new ActionDismissal("viewing|a|1", at.AddHours(1), staff));
        Assert.Single(replaced);
        Assert.Equal(at.AddHours(1), replaced[0].DismissedAtUtc);
    }

    [Fact]
    public void Each_staff_member_keeps_their_own_dismissals_within_the_cap()
    {
        var at = new DateTime(2026, 11, 27, 9, 0, 0, DateTimeKind.Utc);
        var busy = Guid.NewGuid();
        var colleague = Guid.NewGuid();

        var many = Enumerable.Range(0, ActionDismissalJson.MaxEntriesPerStaff + 5)
            .Select(index => new ActionDismissal($"quiet|{index}", at.AddMinutes(index), busy))
            .ToList();

        // One staff member keeps only their newest entries, so the setting cannot grow without bound.
        var capped = ActionDismissalJson.Add(many, new ActionDismissal("quiet|last", at.AddDays(1), busy));
        Assert.Equal(ActionDismissalJson.MaxEntriesPerStaff, capped.Count);
        Assert.Equal("quiet|last", capped[^1].Signature);
        Assert.DoesNotContain(capped, item => item.Signature == "quiet|0");

        // A busy colleague never pushes somebody else's dismissals out of the setting.
        var shared = many.Append(new ActionDismissal("viewing|b|1", at, colleague)).ToList();
        var after = ActionDismissalJson.Add(shared, new ActionDismissal("quiet|last", at.AddDays(1), busy));
        Assert.Contains(after, item => item.StaffId == colleague && item.Signature == "viewing|b|1");
        Assert.Single(ActionDismissalJson.ForStaff(after, colleague));
        Assert.DoesNotContain(ActionDismissalJson.ForStaff(after, colleague), item => item.StaffId == busy);
    }

    [Fact]
    public void An_unknown_agent_is_named_as_unknown_and_never_as_the_customer()
    {
        var known = Guid.NewGuid();
        var names = new Dictionary<Guid, string> { [known] = "Ana (Tenant B)" };

        Assert.Equal("Ana (Tenant B)", ActionInboxBuilder.ResolveAgentName(known, names));
        Assert.Null(ActionInboxBuilder.ResolveAgentName(Guid.NewGuid(), names));
        Assert.Null(ActionInboxBuilder.ResolveAgentName(known, new Dictionary<Guid, string> { [known] = " " }));
    }

    [Fact]
    public void The_reminder_queries_are_uncapped_and_never_the_paged_browse_list()
    {
        var repository = SourceFile("WayPlot.infrastructure", "Repositories", "Staff", "LeadRepository.cs")
            + Environment.NewLine
            + SourceFile("WayPlot.infrastructure", "Repositories", "Staff", "DealRepository.cs");
        var reminderQueries = MethodBlocks(repository, "ListForRemindersAsync");
        Assert.Equal(2, reminderQueries.Count);
        foreach (var query in reminderQueries)
        {
            Assert.Contains("ToListAsync()", query);
            Assert.DoesNotContain("Take(", query);
        }

        var service = SourceFile("WayPlot.domain", "Services", "Staff", "ActionInboxService.cs");
        Assert.Equal(2, CountOf(service, ".ListForRemindersAsync("));
        Assert.DoesNotContain(".Leads.ListAsync(", service);
        Assert.DoesNotContain(".Deals.ListAsync(", service);
    }

    /// <summary>Reads a source file by walking up from the test output folder to the repository root.</summary>
    private static string SourceFile(params string[] parts)
    {
        var directory = FindRepositoryRoot(AppContext.BaseDirectory)
            ?? FindRepositoryRoot(Environment.CurrentDirectory)
            ?? FindRepositoryRoot(Environment.GetEnvironmentVariable("WAYPLOT_REPO_ROOT"));

        Assert.False(directory is null, "Could not find the repository root above the test output folder.");
        var path = Path.Combine(new[] { directory!.FullName }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Expected source file at {path}.");
        return File.ReadAllText(path);
    }

    private static DirectoryInfo? FindRepositoryRoot(string? start)
    {
        if (string.IsNullOrWhiteSpace(start)) return null;
        var directory = new DirectoryInfo(start);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "WayPlot.infrastructure")))
            directory = directory.Parent;
        return directory;
    }

    /// <summary>
    /// The text of each member with this name, from the signature to the next member declaration. Used
    /// to pin a data-access property (no page cap) that would otherwise need a database to test.
    /// </summary>
    private static IReadOnlyList<string> MethodBlocks(string source, string methodName)
    {
        var blocks = new List<string>();
        var index = 0;
        while ((index = source.IndexOf(methodName, index, StringComparison.Ordinal)) >= 0)
        {
            var end = source.Length;
            foreach (var marker in new[] { "\n    public ", "\n    private ", "\n    internal " })
            {
                var next = source.IndexOf(marker, index, StringComparison.Ordinal);
                if (next >= 0 && next < end)
                    end = next;
            }

            blocks.Add(source[index..end]);
            index = end;
        }

        return blocks;
    }

    private static int CountOf(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static ActionLeadRow Lead(
        LeadStage stage = LeadStage.Contacted,
        DateTime? appointment = null,
        int lastActivityDaysAgo = 0) =>
        new(Guid.NewGuid(), "Maria Santos", "Blk 1 Lot 2", "Ana (Tenant B)", stage,
            appointment, Now.AddDays(-lastActivityDaysAgo));

    private static ActionDealRow Deal(int dueInDays, decimal amount) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Maria Santos", "Blk 1 Lot 2", "Ana (Tenant B)",
            DealStatus.Current, 200000m, Now.Date.AddDays(dueInDays), amount);
}
