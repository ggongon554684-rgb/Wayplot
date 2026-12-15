using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using Xunit;
using WayPlot.Api.Auth;
using WayPlot.api.Controllers.Shared.DataCollection;
using WayPlot.Api.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.Tests.DataCollection;

/// <summary>
/// Phase 2e contracts: JWT role refusal on ParcelPhotosController, binary JPEG/thumbnail round-trip
/// through ApiParcelPhotoService, and request-scoped API DI.
/// </summary>
public sealed class ParcelPhotosApiTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    private const string TenantConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantA;Trusted_Connection=True";

    [Theory]
    [InlineData(nameof(ParcelPhotosController.ListPhotosAsync), Roles.SuperAdmin, false)]
    [InlineData(nameof(ParcelPhotosController.ListPhotosAsync), Roles.BranchManager, true)]
    [InlineData(nameof(ParcelPhotosController.ListPhotosAsync), Roles.Agent, true)]
    [InlineData(nameof(ParcelPhotosController.ListPhotosAsync), Roles.TenantAdmin, true)]
    [InlineData(nameof(ParcelPhotosController.GetPhotoImageAsync), Roles.SuperAdmin, false)]
    [InlineData(nameof(ParcelPhotosController.GetPhotoImageAsync), Roles.BranchManager, true)]
    [InlineData(nameof(ParcelPhotosController.GetPhotoImageAsync), Roles.Agent, true)]
    [InlineData(nameof(ParcelPhotosController.AddPhotoAsync), Roles.SuperAdmin, false)]
    [InlineData(nameof(ParcelPhotosController.AddPhotoAsync), Roles.BranchManager, false)]
    [InlineData(nameof(ParcelPhotosController.AddPhotoAsync), Roles.Agent, true)]
    [InlineData(nameof(ParcelPhotosController.AddPhotoAsync), Roles.TenantAdmin, false)]
    [InlineData(nameof(ParcelPhotosController.RemovePhotoAsync), Roles.SuperAdmin, false)]
    [InlineData(nameof(ParcelPhotosController.RemovePhotoAsync), Roles.BranchManager, false)]
    [InlineData(nameof(ParcelPhotosController.RemovePhotoAsync), Roles.Agent, true)]
    [InlineData(nameof(ParcelPhotosController.RemovePhotoAsync), Roles.TenantAdmin, false)]
    public async Task ParcelPhotosController_enforces_jwt_roles_and_refuses_wrong_roles(
        string actionName, string role, bool expectedAllowed)
    {
        var controllerType = typeof(ParcelPhotosController);
        var method = controllerType.GetMethod(actionName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        var authorizeAttributes = controllerType.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Concat(method!.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            .ToArray();
        Assert.NotEmpty(authorizeAttributes);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        await using var provider = services.BuildServiceProvider();
        var authService = provider.GetRequiredService<IAuthorizationService>();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();
        var policy = await AuthorizationPolicy.CombineAsync(policyProvider, authorizeAttributes);
        Assert.NotNull(policy);

        var principal = Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.A, role, "user.test");
        var result = await authService.AuthorizeAsync(principal, null, policy!);

        Assert.Equal(expectedAllowed, result.Succeeded);
    }

    [Fact]
    public async Task ApiParcelPhotoService_round_trips_jpeg_bytes_and_maps_routes()
    {
        var parcelId = Guid.NewGuid();
        var photoId = Guid.NewGuid();
        byte[] imageBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
        byte[] thumbBytes = [0xFF, 0xD8, 0xFF, 0xDB, 0x00, 0x08];

        var addSent = new CapturedRequest();
        var thumbDto = new ParcelPhotoThumbnailDto(photoId, "lot1.jpg", imageBytes.Length, thumbBytes);
        var addClient = new ApiParcelPhotoService(
            HttpReturning(ServiceResult<ParcelPhotoThumbnailDto>.Success(thumbDto, "Photo added."), addSent),
            EmptyAuth());
        var added = await addClient.AddPhotoAsync(parcelId, "lot1.jpg", imageBytes, thumbBytes);
        Assert.True(added.Ok);
        Assert.Equal(thumbBytes, added.Value!.ThumbnailBytes);
        Assert.Equal(HttpMethod.Post, addSent.Method);
        Assert.Equal($"/api/v1/parcel-photos/parcels/{parcelId}", addSent.Path);
        Assert.Contains(Convert.ToBase64String(imageBytes), addSent.Body);

        var imageSent = new CapturedRequest();
        var imageClient = new ApiParcelPhotoService(
            HttpReturning(ServiceResult<ParcelPhotoImageDto>.Success(
                new ParcelPhotoImageDto("lot1.jpg", "image/jpeg", imageBytes)), imageSent),
            EmptyAuth());
        var loaded = await imageClient.GetPhotoImageAsync(photoId);
        Assert.True(loaded.Ok);
        Assert.Equal(imageBytes, loaded.Value!.ImageBytes);
        Assert.Equal(HttpMethod.Get, imageSent.Method);
        Assert.Equal($"/api/v1/parcel-photos/{photoId}/image", imageSent.Path);

        var deleteSent = new CapturedRequest();
        var deleteClient = new ApiParcelPhotoService(
            HttpReturning(ServiceResult<bool>.Success(true, "Photo removed."), deleteSent),
            EmptyAuth());
        var removed = await deleteClient.RemovePhotoAsync(parcelId, photoId);
        Assert.True(removed.Ok);
        Assert.Equal(HttpMethod.Delete, deleteSent.Method);
        Assert.Equal($"/api/v1/parcel-photos/parcels/{parcelId}/{photoId}", deleteSent.Path);

        var forbiddenClient = new ApiParcelPhotoService(
            new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))))
            {
                BaseAddress = new Uri("http://127.0.0.1:5039/")
            },
            EmptyAuth());
        var forbidden = await forbiddenClient.AddPhotoAsync(parcelId, "lot1.jpg", imageBytes, thumbBytes);
        Assert.False(forbidden.Ok);
        Assert.Equal("You do not have permission to do that.", forbidden.Message);
    }

    [Fact]
    public async Task Scoped_api_graph_resolves_parcel_photo_service_per_request()
    {
        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApiCurrentUser>()
            .Apply(TenantRequestIdentity.FromClaims(
                Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.A, Roles.Agent, "ana.a"),
                branchId: null,
                readOnly: false));
        scope.ServiceProvider.GetRequiredService<TenantRequestState>().Start(TenantConnectionString);

        Assert.IsType<ParcelPhotoService>(scope.ServiceProvider.GetRequiredService<IParcelPhotoService>());
    }

    private static HttpClient HttpReturning<T>(ServiceResult<T> result, CapturedRequest sent)
    {
        var json = JsonSerializer.Serialize(ServiceResultEnvelope<T>.From(result), ApiJson.Options);
        return new HttpClient(new StubHandler(async request =>
        {
            sent.Method = request.Method;
            sent.Path = request.RequestUri?.AbsolutePath;
            sent.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }))
        {
            BaseAddress = new Uri("http://127.0.0.1:5039/")
        };
    }

    private static AuthClient EmptyAuth() =>
        new(new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)))));

    private static ClaimsPrincipal Principal(
        Guid userId, Guid tenantId, Tier tier, string role, string username) =>
        new(new ClaimsIdentity(
        [
            new Claim(TenantRequestIdentity.SubjectClaim, userId.ToString()),
            new Claim(TenantRequestIdentity.NameClaim, username),
            new Claim(TenantRequestIdentity.RoleClaim, role),
            new Claim(TenantRequestIdentity.TenantIdClaim, tenantId.ToString()),
            new Claim(TenantRequestIdentity.TierClaim, tier.ToString())
        ], "Bearer", TenantRequestIdentity.NameClaim, TenantRequestIdentity.RoleClaim));

    private sealed class CapturedRequest
    {
        public HttpMethod? Method { get; set; }
        public string? Path { get; set; }
        public string? Body { get; set; }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => respond(request);
    }
}
