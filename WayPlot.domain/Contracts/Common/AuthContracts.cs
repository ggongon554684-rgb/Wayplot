using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts.Common;

public sealed record LoginRequest(string Username, string Password);

/// <summary>What the desktop app learns at login. It never receives the cloud connection string.
/// Token is the bearer token for the Parcel API; it is trailing and optional so existing callers
/// and tests keep working unchanged.</summary>
public sealed record LoginResult(
    Guid UserId,
    string Username,
    string DisplayName,
    string Role,
    Guid? TenantId,
    string? TenantName,
    Tier? Tier,
    string? DatabaseName,
    bool ReadOnly,
    string? Token = null);

/// <summary>
/// A Tenant Admin creating another login in their own workspace. The desktop app holds no bearer
/// token, so the admin's own username and password authorise this single call.
/// </summary>
public sealed record CreateStaffAccountRequest(
    string AdminUsername,
    string AdminPassword,
    string Username,
    string DisplayName,
    string Role,
    string Password);

/// <summary>The new login's identity. The Staff row in the tenant database is created at first sign-in.</summary>
public sealed record CreateStaffAccountResult(Guid UserId, string Username);
