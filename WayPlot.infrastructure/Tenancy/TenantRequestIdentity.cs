using System.Security.Claims;
using WayPlot.domain.Common;

namespace WayPlot.infrastructure.Tenancy;

/// <summary>
/// What one authenticated request is allowed to act as. Built from the bearer token plus the facts
/// the API looks up itself (branch and read-only state), never from anything the caller posts.
/// </summary>
public sealed record TenantRequestIdentity(
    Guid UserId,
    string UserName,
    Guid TenantId,
    Tier? Tier,
    string Role,
    Guid? BranchId,
    bool ReadOnly)
{
    public const string SubjectClaim = "sub";
    public const string NameClaim = "name";
    public const string TenantIdClaim = "tenant_id";
    public const string TierClaim = "tier";
    public const string RoleClaim = "role";

    /// <summary>
    /// Reads the claims the API issues at login. Branch and read-only state are tenant-database and
    /// Master facts, so the caller that looked them up passes them in.
    /// </summary>
    public static TenantRequestIdentity FromClaims(
        ClaimsPrincipal principal,
        Guid? branchId,
        bool readOnly)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var userId = ParseGuid(principal.FindFirstValue(SubjectClaim))
            ?? throw new InvalidOperationException("The token has no usable subject claim.");
        var tenantId = ParseGuid(principal.FindFirstValue(TenantIdClaim))
            ?? throw new InvalidOperationException("The token has no usable tenant_id claim.");

        return new TenantRequestIdentity(
            userId,
            principal.FindFirstValue(NameClaim) ?? string.Empty,
            tenantId,
            Enum.TryParse<Tier>(principal.FindFirstValue(TierClaim), ignoreCase: true, out var tier)
                ? tier
                : null,
            principal.FindFirstValue(RoleClaim) ?? string.Empty,
            branchId,
            readOnly);
    }

    private static Guid? ParseGuid(string? value) => Guid.TryParse(value, out var id) ? id : null;
}
