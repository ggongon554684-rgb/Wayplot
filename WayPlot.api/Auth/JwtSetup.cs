using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Common;

namespace WayPlot.api.Auth;

/// <summary>
/// Reads and validates the bearer-token settings, and issues the token the desktop sends on Parcel
/// calls. The signing key comes from user-secrets or an environment variable — never a committed file.
/// </summary>
public sealed class JwtSetup
{
    private JwtSetup(string key, string issuer, string audience)
    {
        Key = key;
        Issuer = issuer;
        Audience = audience;
    }

    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    public string Key { get; }
    public string Issuer { get; }
    public string Audience { get; }

    /// <summary>Fails with instructions when Jwt:Key is missing or too short, so no endpoint runs unauthenticated by accident.</summary>
    public static JwtSetup Read(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(
                "Jwt:Key is not configured, so no login token can be issued. Set it once with: " +
                "dotnet user-secrets set \"Jwt:Key\" \"<at least 32 characters>\" --project WayPlot.api " +
                "or set the JWT__KEY environment variable. The key is never stored in appsettings.json.");

        if (Encoding.UTF8.GetByteCount(key) < 32)
            throw new InvalidOperationException(
                "Jwt:Key is too short for HS256. Use at least 32 characters (256 bits).");

        return new JwtSetup(
            key,
            configuration["Jwt:Issuer"] ?? "WayPlot.api",
            configuration["Jwt:Audience"] ?? "WayPlot.desktop");
    }

    /// <summary>The desktop's identity for the Parcel API. Branch and read-only state are looked up per
    /// request, so they are deliberately not claims.</summary>
    public string Create(LoginResult login)
    {
        ArgumentNullException.ThrowIfNull(login);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, login.UserId.ToString()),
            // Username, not DisplayName: the tenant audit trail records UpdatedBy from this name, so it
            // must match what the desktop session records today.
            new(TenantRequestIdentity.NameClaim, login.Username),
            new(TenantRequestIdentity.RoleClaim, login.Role)
        };
        if (login.TenantId is { } tenantId)
            claims.Add(new Claim(TenantRequestIdentity.TenantIdClaim, tenantId.ToString()));
        if (login.Tier is { } tier)
            claims.Add(new Claim(TenantRequestIdentity.TierClaim, tier.ToString()));

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: now,
            expires: now.Add(Lifetime),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(2),
        NameClaimType = TenantRequestIdentity.NameClaim,
        RoleClaimType = TenantRequestIdentity.RoleClaim
    };
}
