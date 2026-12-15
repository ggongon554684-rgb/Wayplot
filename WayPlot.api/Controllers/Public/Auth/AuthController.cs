using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WayPlot.api.Auth;
using WayPlot.api.Tenancy;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Identity;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.api.Controllers.Public.Auth;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(
    UserManager<AppUser> users,
    MasterDbContext master,
    JwtSetup jwt,
    IClock clock,
    TenantConnectionOptions? connectionOptions = null) : ControllerBase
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
    /// admin's TenantId. Without a branch, the tenant Staff row is created by SessionStarter at the
    /// new user's first sign-in. In Tier C a branch can be chosen (and is required for a Branch
    /// Manager): the Staff row is then written here, in that branch, so the first sign-in already
    /// lands in the right branch.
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

        // Tier C branch choice: checked before the login exists, so a refusal creates nothing.
        string? tenantConnection = null;
        if (request.BranchId is not null || request.Role == Roles.BranchManager)
        {
            var tenant = await master.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct);
            if (tenant is null)
                return BadRequest("This administrator is not linked to a workspace.");
            var (_, tier) = await WorkspaceReadOnlyCheck.EvaluateWithTierAsync(master, tenant, clock.UtcNow, ct);
            var hasBranching = tier == Tier.C;

            if (request.BranchId is not null && !hasBranching)
                return BadRequest("Branches are part of the Tier C plan. Leave the branch empty.");
            if (hasBranching && request.Role == Roles.BranchManager && request.BranchId is null)
                return BadRequest("Choose the branch this Branch Manager runs.");

            if (request.BranchId is { } branchId)
            {
                tenantConnection = TenantConnection.For(tenant, connectionOptions);
                await using var tenantDb = OpenTenant(tenantConnection);
                if (!await tenantDb.Branches.AsNoTracking().AnyAsync(branch => branch.Id == branchId, ct))
                    return BadRequest("That branch does not exist or was deactivated. Reload the Team screen.");
            }
        }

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

        if (tenantConnection is not null && request.BranchId is { } staffBranchId)
        {
            try
            {
                await using var tenantDb = OpenTenant(tenantConnection);
                tenantDb.Staffs.Add(new global::WayPlot.domain.Entities.Staff
                {
                    Id = user.Id,
                    UserId = user.Id,
                    Username = user.UserName!,
                    FullName = user.DisplayName,
                    Role = request.Role,
                    BranchId = staffBranchId,
                    IsActive = true
                });
                await tenantDb.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Never leave a login without its branch: undo the Master account.
                await users.DeleteAsync(user);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    "The user could not be placed in the branch. Nothing was created. Try again.");
            }
        }

        return new CreateStaffAccountResult(user.Id, user.UserName!);
    }

    /// <summary>Rotates the signed-in user's own password (including Tenant Admins with a one-time SA1 password).</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<ServiceResultEnvelope<bool>> ChangePassword(
        [FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            return ServiceResultEnvelope<bool>.Fail("Enter your current password.");
        if (string.IsNullOrWhiteSpace(request.NewPassword))
            return ServiceResultEnvelope<bool>.Fail("Enter a new password.");
        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
            return ServiceResultEnvelope<bool>.Fail("Choose a new password that differs from your current password.");

        var subject = User.FindFirstValue(TenantRequestIdentity.SubjectClaim)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(subject, out var userId))
            return ServiceResultEnvelope<bool>.Fail("Your account could not be identified. Sign in again.");

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
            return ServiceResultEnvelope<bool>.Fail("This account is not active.");

        var changed = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!changed.Succeeded)
        {
            var message = string.Join(" ", changed.Errors.Select(error => error.Description));
            return ServiceResultEnvelope<bool>.Fail(
                string.IsNullOrWhiteSpace(message) ? "The password could not be changed." : message);
        }

        return ServiceResultEnvelope<bool>.From(ServiceResult<bool>.Success(true, "Password changed."));
    }

    private TenantDbContext OpenTenant(string connectionString) =>
        new(new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer(connectionString).Options,
            SessionContext.SystemUser, clock);
}