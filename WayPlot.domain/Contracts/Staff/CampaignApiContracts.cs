namespace WayPlot.domain.Contracts.Staff;
public sealed record CampaignVersionRequest(
    int Version);

public sealed record RejectCampaignRequest(
    int Version,
    string? Note);
