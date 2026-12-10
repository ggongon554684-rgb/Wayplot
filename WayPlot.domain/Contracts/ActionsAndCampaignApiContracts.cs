namespace WayPlot.domain.Contracts;

/// <summary>Request bodies shared by the Phase 2d API controllers and desktop API clients.</summary>
public sealed record ActionSignatureRequest(
    string? Signature);

public sealed record CampaignVersionRequest(
    int Version);

public sealed record RejectCampaignRequest(
    int Version,
    string? Note);
