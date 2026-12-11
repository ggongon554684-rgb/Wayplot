using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WayPlot.api.Auth;
using WayPlot.api.Tenancy;
using WayPlot.domain.Common;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Identity;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.api.Controllers.Public.Auth;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(UserManager<AppUser> users, MasterDbContext master, JwtSetup jwt) : ControllerBase
{
    private const string Invalid = "Invalid username or password.";

    /// <summary>Username and password only. Master finds the tenant, so the screen never asks for one.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<LoginResult>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.FindByNameAsync(request.Username);
        if (user is null || !user.IsActive || await users.IsLockedOutAsync(user))
            return Unauthorized(Invalid);

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return Unauthorized(Invalid);
        }
        await users.ResetAccessFailedCountAsync(user);

        var tenant = user.TenantId is null
            ? null
            : await master.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == user.TenantId, ct);

        var role = (await users.GetRolesAsync(user)).FirstOrDefault() ?? string.Empty;
        // The same computation the per-request tenant resolution runs, so the two cannot disagree.
        var (readOnly, tier) = tenant is null
            ? (false, (Tier?)null)
            : await WorkspaceReadOnlyCheck.EvaluateWithTierAsync(master, tenant, DateTime.UtcNow, ct);

        var login = new LoginResult(user.Id, user.UserName!, user.DisplayName, role,
            tenant?.Id, tenant?.Name, tier, tenant?.DatabaseName, readOnly);
        return login with { Token = jwt.Create(login) };
    }

    /// <summary>
    /// A Tenant Admin adds another login to their own tenant. The desktop app has no bearer token,
    /// so the admin's own credentials authorise this one call and the new account inherits the
    /// admin's TenantId. The tenant Staff row is created by SessionStarter at the new user's first
    /// sign-in, so nothing is written to a tenant database here.
    /// </summary>
    [HttpPost("users")]
    public async Task<ActionResult<CreateStaffAccountResult>> CreateUser(
        CreateStaffAccountRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.DisplayName))
            return BadRequest("Enter the user's name and username.");
        if (request.Role is not (Roles.Agent or Roles.TenantAdmin or Roles.BranchManager))
            return BadRequest("Choose Agent, Tenant Admin or Branch Manager.");

        var admin = await users.FindByNameAsync(request.AdminUsername);
        if (admin is null || !admin.IsActive
            || !await users.CheckPasswordAsync(admin, request.AdminPassword))
            return Unauthorized("The administrator's username or password is wrong.");

        if (admin.TenantId is not { } tenantId)
            return BadRequest("This administrator is not linked to a workspace.");
        if (!(await users.GetRolesAsync(admin)).Contains(Roles.TenantAdmin))
            return StatusCode(StatusCodes.Status403Forbidden, "Only a Tenant Admin can add a user.");

        var username = request.Username.Trim();
        if (await users.FindByNameAsync(username) is not null)
            return Conflict($"The username {username} is already taken.");

        var user = new AppUser
        {
            UserName = username,
            DisplayName = request.DisplayName.Trim(),
            TenantId = tenantId,
            IsActive = true
        };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(string.Join(" ", created.Errors.Select(error => error.Description)));

        var added = await users.AddToRoleAsync(user, request.Role);
        if (!added.Succeeded)
        {
            await users.DeleteAsync(user);
            return BadRequest(string.Join(" ", added.Errors.Select(error => error.Description)));
        }

        return new CreateStaffAccountResult(user.Id, user.UserName!);
    }
}