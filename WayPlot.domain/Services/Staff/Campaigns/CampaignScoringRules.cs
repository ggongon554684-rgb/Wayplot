using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.domain.Services.Staff.Campaigns;

/// <summary>
/// The lead-scoring rules an audience is measured with. Reading them goes through
/// <see cref="LeadScoringRulesService"/>, and a tenant that never edited the rules gets the defaults.
/// </summary>
public interface ICampaignScoringRules
{
    Task<LeadScoringRules> GetAsync();
}

public sealed class CampaignScoringRules(LeadScoringRulesService scoring) : ICampaignScoringRules
{
    public async Task<LeadScoringRules> GetAsync()
    {
        var snapshot = await scoring.GetAsync();
        return snapshot.Ok && snapshot.Value is { } value ? value.Rules : LeadScoringRules.Default;
    }
}
