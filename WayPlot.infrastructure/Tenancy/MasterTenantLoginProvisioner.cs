using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Platform;
using WayPlot.infrastructure.Identity;
using WayPlot.domain.Common.Security;

namespace WayPlot.infrastructure.Tenancy;

/// <summary>
/// Creates the first Tenant Admin login of a new tenant with a random temporary password. The
/// plain text is returned once and is never stored: only the Identity hash is written.
/// </summary>
public sealed class MasterTenantLoginProvisioner(UserManager<AppUser> users) : ITenantLoginProvisioner
{
    private const int PasswordLength = 16;
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%*-_=+?";

    public async Task<ServiceResult<CreatedTenantLogin>> CreateTenantAdminAsync(
        Guid tenantId, string businessName, CancellationToken ct = default)
    {
        var baseName = TenantProvisioningRules.Slug(businessName).Replace('_', '.');
        var username = baseName;
        for (var suffix = 2; await users.FindByNameAsync(username) is not null; suffix++)
        {
            ct.ThrowIfCancellationRequested();
            username = $"{baseName}{suffix}";
            if (suffix > 999)
                return ServiceResult<CreatedTenantLogin>.Fail(
                    "A login name could not be chosen for this business. Approve again with a different business name.");
        }

        var password = GeneratePassword();
        var user = new AppUser
        {
            UserName = username,
            Email = $"{username}@wayplot.local",
            EmailConfirmed = true,
            DisplayName = $"Admin ({businessName})",
            TenantId = tenantId,
            IsActive = true
        };

        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
            return ServiceResult<CreatedTenantLogin>.Fail(string.Join(" ",
                created.Errors.Select(error => error.Description)));

        var added = await users.AddToRoleAsync(user, Roles.TenantAdmin);
        if (!added.Succeeded)
        {
            // Never leave a login with no role behind.
            await users.DeleteAsync(user);
            return ServiceResult<CreatedTenantLogin>.Fail(string.Join(" ",
                added.Errors.Select(error => error.Description)));
        }

        return ServiceResult<CreatedTenantLogin>.Success(new CreatedTenantLogin(username, password));
    }

    /// <summary>
    /// Sets a new temporary password on one existing login of the tenant. The oldest Tenant Admin
    /// login by name is chosen, which is the login created at approval when the business made only
    /// one. Other Tenant Admin logins of the same tenant keep their passwords.
    /// </summary>
    public async Task<ServiceResult<CreatedTenantLogin>> ResetTenantAdminPasswordAsync(
        Guid tenantId, CancellationToken ct = default)
    {
        var admins = await users.GetUsersInRoleAsync(Roles.TenantAdmin);
        var target = admins
            .Where(user => user.TenantId == tenantId && user.IsActive)
            .OrderBy(user => user.UserName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
        if (target is null)
            return ServiceResult<CreatedTenantLogin>.Fail(
                "This tenant has no active Tenant Admin login to reset.");

        ct.ThrowIfCancellationRequested();
        var password = GeneratePassword();
        var token = await users.GeneratePasswordResetTokenAsync(target);
        var reset = await users.ResetPasswordAsync(target, token, password);
        if (!reset.Succeeded)
            return ServiceResult<CreatedTenantLogin>.Fail(string.Join(" ",
                reset.Errors.Select(error => error.Description)));

        // A lost password often comes with a locked account, so clear the lockout as well. The new
        // password must work at the next sign-in.
        await users.ResetAccessFailedCountAsync(target);
        if (await users.GetLockoutEndDateAsync(target) is not null)
            await users.SetLockoutEndDateAsync(target, null);

        return ServiceResult<CreatedTenantLogin>.Success(
            new CreatedTenantLogin(target.UserName ?? string.Empty, password));
    }

    /// <summary>Meets the Identity policy by construction: upper, lower, digit, symbol.</summary>
    public static string GeneratePassword()
    {
        var characters = new List<char>
        {
            Upper[RandomNumberGenerator.GetInt32(Upper.Length)],
            Lower[RandomNumberGenerator.GetInt32(Lower.Length)],
            Digits[RandomNumberGenerator.GetInt32(Digits.Length)],
            Symbols[RandomNumberGenerator.GetInt32(Symbols.Length)]
        };
        const string all = Upper + Lower + Digits + Symbols;
        while (characters.Count < PasswordLength)
            characters.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);

        // Shuffle so the guaranteed groups are not always in the same place.
        for (var index = characters.Count - 1; index > 0; index--)
        {
            var swap = RandomNumberGenerator.GetInt32(index + 1);
            (characters[index], characters[swap]) = (characters[swap], characters[index]);
        }
        return new string(characters.ToArray());
    }
}
