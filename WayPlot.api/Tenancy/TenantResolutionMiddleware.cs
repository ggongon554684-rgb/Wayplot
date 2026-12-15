using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.api.Tenancy;

/// <summary>
/// Turns a bearer token into the request's tenant context, once per authenticated request:
/// claims -> Master tenant + subscription -> connection string -> Staff row -> the scoped user.
/// Nothing is accepted from the caller except the token, and every step is request-scoped.
/// </summary>
public sealed class TenantResolutionMiddleware(
    RequestDelegate next,
    ILogger<TenantResolutionMiddleware> log)
{
    public async Task InvokeAsync(
        HttpContext context,
        MasterDbContext master,
        ApiCurrentUser user,
        TenantRequestState state,
        IClock clock,
        TenantConnectionOptions connectionOptions)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            // Anonymous endpoints (login, staff creation) carry no tenant context.
            await next(context);
            return;
        }

        // Platform staff have no tenant and no tenant database. The Admin Panel reads Master rows
        // only, so this request is resolved with an empty tenant and never opens a tenant database.
        if (string.Equals(
                context.User.FindFirstValue(TenantRequestIdentity.RoleClaim),
                Roles.SuperAdmin,
                StringComparison.Ordinal))
        {
            if (!Guid.TryParse(context.User.FindFirstValue(TenantRequestIdentity.SubjectClaim), out var platformUserId))
            {
                await RejectAsync(context, "The token is missing a usable user.");
                return;
            }

            user.Apply(new TenantRequestIdentity(
                platformUserId,
                context.User.FindFirstValue(TenantRequestIdentity.NameClaim) ?? string.Empty,
                Guid.Empty,
                null,
                Roles.SuperAdmin,
                null,
                false));
            await next(context);
            return;
        }

        if (!Guid.TryParse(context.User.FindFirstValue(TenantRequestIdentity.TenantIdClaim), out var tenantId)
            || !Guid.TryParse(context.User.FindFirstValue(TenantRequestIdentity.SubjectClaim), out var userId))
        {
            await RejectAsync(context, "The token is missing a usable workspace or user.");
            return;
        }

        var tenant = await master.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == tenantId, context.RequestAborted);
        if (tenant is null)
        {
            log.LogWarning("Token for tenant {TenantId} has no workspace row.", tenantId);
            await RejectAsync(context, "The token names a workspace that no longer exists.");
            return;
        }

        var readOnly = await WorkspaceReadOnlyCheck.EvaluateAsync(
            master, tenant, clock.UtcNow, context.RequestAborted);

        var connectionString = TenantConnection.For(tenant, connectionOptions);

        // The Staff lookup runs as the system user: it is a read, and the request user is not built
        // yet. The connection string comes from the Master row, never from the request.
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        await using var tenantDb = new TenantDbContext(options, SessionContext.SystemUser, clock);
        var staff = await tenantDb.Staffs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.UserId == userId, context.RequestAborted);
        if (staff is null || staff.IsDeleted || !staff.IsActive)
        {
            log.LogWarning(
                "Token for user {UserId} has no active staff row in tenant {TenantId}.", userId, tenantId);
            await RejectAsync(context, "This staff account is not active in this workspace.");
            return;
        }

        TenantRequestIdentity identity;
        try
        {
            identity = TenantRequestIdentity.FromClaims(context.User, staff.BranchId, readOnly);
        }
        catch (InvalidOperationException ex)
        {
            log.LogWarning(ex, "Token claims could not be read.");
            await RejectAsync(context, "The token is missing a usable workspace or user.");
            return;
        }

        user.Apply(identity);
        state.Start(connectionString);
        await next(context);
    }

    private static async Task RejectAsync(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = message });
    }
}
