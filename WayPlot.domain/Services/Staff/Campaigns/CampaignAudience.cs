using System.Text;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.Staff.Campaigns;

/// <summary>
/// One person who matches the audience filter, with only the facts the filter and consent need.
/// Built by the service from leads inside the caller's scope; it never leaves the domain.
/// </summary>
public sealed record AudienceCandidate(
    Guid ContactId,
    string Name,
    string? Phone,
    string? Email,
    bool ConsentSms,
    bool ConsentEmail,
    LeadTemperature Temperature,
    Guid ParcelId,
    LeadSource Source,
    ContactType Type);

/// <summary>
/// The audience rules, pure: no clock, database or screen. Every caller — preview, submit, export and
/// mark-as-sent — runs the same code, so a person who withdrew consent between two steps simply stops
/// matching instead of being remembered by an earlier answer.
/// </summary>
public static class CampaignAudience
{
    /// <summary>Only people the CRM already treats as a customer may be messaged.</summary>
    public static bool IsMessageable(ContactType type) => type is ContactType.Customer or ContactType.Client;

    /// <summary>The address for the campaign channel, or null when there is none or consent is missing.</summary>
    public static string? Address(AudienceCandidate candidate, CampaignChannel channel)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        var (address, consent) = channel switch
        {
            CampaignChannel.Sms => (candidate.Phone, candidate.ConsentSms),
            CampaignChannel.Email => (candidate.Email, candidate.ConsentEmail),
            _ => (null, false)
        };

        return consent && !string.IsNullOrWhiteSpace(address) ? address.Trim() : null;
    }

    /// <summary>Whether the person matches the filter at all, before consent is considered.</summary>
    public static bool Matches(AudienceCandidate candidate, CampaignAudienceFilter filter, Guid? campaignParcelId)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(filter);

        if (!IsMessageable(candidate.Type))
            return false;

        var temperatures = filter.TemperatureList;
        if (temperatures.Count > 0 && !temperatures.Contains(candidate.Temperature))
            return false;

        if (filter.Source is { } source && candidate.Source != source)
            return false;

        if (campaignParcelId is { } parcel && candidate.ParcelId != parcel)
            return false;

        var parcels = filter.ParcelIdList;
        if (parcels.Count > 0 && !parcels.Contains(candidate.ParcelId))
            return false;

        return true;
    }

    /// <summary>
    /// The people the campaign may message: matched, consenting, with an address on this channel.
    /// One row per contact even when several matching leads point at the same person.
    /// </summary>
    public static IReadOnlyList<AudienceCandidate> Eligible(
        IEnumerable<AudienceCandidate> candidates,
        CampaignAudienceFilter filter,
        Guid? campaignParcelId,
        CampaignChannel channel)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        var seen = new HashSet<Guid>();
        var eligible = new List<AudienceCandidate>();
        foreach (var candidate in candidates)
        {
            if (!Matches(candidate, filter, campaignParcelId))
                continue;
            if (Address(candidate, channel) is null)
                continue;
            if (!seen.Add(candidate.ContactId))
                continue;
            eligible.Add(candidate);
        }

        return eligible;
    }

    /// <summary>
    /// The numbers the editor shows. People removed for consent are only ever a count: no name, phone,
    /// email or lead fact leaves this method.
    /// </summary>
    public static CampaignAudiencePreview Preview(
        IEnumerable<AudienceCandidate> candidates,
        CampaignAudienceFilter filter,
        Guid? campaignParcelId,
        CampaignChannel channel)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        var seen = new HashSet<Guid>();
        var matched = 0;
        var eligible = 0;
        foreach (var candidate in candidates)
        {
            if (!Matches(candidate, filter, campaignParcelId) || !seen.Add(candidate.ContactId))
                continue;
            matched++;
            if (Address(candidate, channel) is not null)
                eligible++;
        }

        return new CampaignAudiencePreview(eligible, matched - eligible, matched);
    }
}

/// <summary>
/// Turns the recipients the export actually wrote into a CSV file. Pure, and deliberately narrow: one
/// name and one address per row, nothing about the lead.
/// </summary>
public static class CampaignCsv
{
    public const string Header = "Name,Address";

    /// <summary>
    /// A cell that starts with a spreadsheet formula character is prefixed with an apostrophe so the
    /// reader treats it as text. The apostrophe is the guard; nothing is executed by this code.
    /// </summary>
    public static string Neutralise(string? cell)
    {
        var text = cell ?? string.Empty;
        if (text.Length == 0)
            return text;

        return text[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + text : text;
    }

    public static string Build(IEnumerable<CampaignRecipient> recipients)
    {
        ArgumentNullException.ThrowIfNull(recipients);

        var rows = new List<string> { Header };
        rows.AddRange(recipients.Select(row => Row(row.Name, row.Address)));
        var text = new StringBuilder();
        foreach (var row in rows)
            text.Append(row).Append('\n');
        return text.ToString();
    }

    private static string Row(params string[] cells) => string.Join(",", cells.Select(Escape));

    private static string Escape(string? cell)
    {
        var safe = Neutralise(cell);
        return safe.IndexOfAny(['"', ',', '\n', '\r']) < 0
            ? safe
            : "\"" + safe.Replace("\"", "\"\"") + "\"";
    }
}
