using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using WayPlot.api.Auth;
using WayPlot.api.Tenancy;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Data.Seed;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Contracts.Common;

var builder = WebApplication.CreateBuilder(args);

// One JSON dialect on both sides: camelCase and enums as text, from the shared ApiJson options.
builder.Services.AddControllers()
    .AddJsonOptions(options => ApiJson.ApplyTo(options.JsonSerializerOptions));
builder.Services.AddOpenApi();

// Fails fast, with instructions, when the signing key is missing. The key lives in user-secrets or
// the environment, never in a committed file.
var jwt = JwtSetup.Read(builder.Configuration);
builder.Services.AddSingleton(jwt);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep the claim names exactly as issued: "sub", "name", "tenant_id", "tier", "role".
        options.MapInboundClaims = false;
        options.TokenValidationParameters = jwt.ValidationParameters();
    });
builder.Services.AddAuthorization();

// One built-in limiter for the anonymous registration endpoint: five requests per address every
// ten minutes. No queue, so a refusal is immediate.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("registration", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var tenantConnectionOptions = builder.Configuration.GetSection("Tenancy").Get<TenantConnectionOptions>()
    ?? new TenantConnectionOptions();
builder.Services.AddSingleton(tenantConnectionOptions);
builder.Services.AddWayPlotInfrastructure(builder.Configuration.GetConnectionString("Master")!);

// Request-scoped tenant graph for [Authorize] endpoints. The desktop client's singleton graph is
// never registered here.
builder.Services.AddWayPlotTenantApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Development only: create Master and seed demo logins.
    var server = builder.Configuration["Tenancy:ServerName"] ?? "(localdb)\\MSSQLLocalDB";
    await MasterSeeder.SeedAsync(app.Services, server);
}

// Every startup: migrate, provision staff, and ensure Tier C branches for every non-suspended tenant.
using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<TenantMigrator>().MigrateAllAsync();

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.Run();
