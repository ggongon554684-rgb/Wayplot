namespace WayPlot.domain.Contracts.Staff.Actions;
/// <summary>Request bodies shared by the Phase 2d API controllers and desktop API clients.</summary>
public sealed record ActionSignatureRequest(
    string? Signature);
