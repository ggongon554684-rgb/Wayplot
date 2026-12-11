namespace WayPlot.domain.Contracts.Campaigns;
public sealed record CampaignVersionRequest(
    int Version);

public sealed record RejectCampaignRequest(
    int Version,
    string? Note);
