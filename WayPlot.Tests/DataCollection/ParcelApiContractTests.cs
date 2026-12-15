using System.Net;
using System.Text;
using System.Text.Json;
using WayPlot.domain.Common;
using Xunit;
using WayPlot.Api.Auth;
using WayPlot.Api.DataCollection;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.Tests.DataCollection;

/// <summary>
/// Pass A transport contracts, the parcel side of <see cref="ContactApiContractTests"/>: the desktop's
/// client calls the verbs and routes ParcelsController serves, a business refusal stays HTTP 200 with
/// the service's own message, and every transport failure gets the wording ApiCall owns.
/// </summary>
public class ParcelApiContractTests
{
    [Fact]
    public async Task A_saved_parcel_comes_back_as_the_service_returned_it()
    {
        const string message = "Parcel saved.";
        var parcel = new ParcelDto(
            Guid.NewGuid(), "LOT-1", "Flat corner lot", 500m, "Residential", 2_500_000m,
            5_000m, 25_000m, 1m, ParcelStatus.Reserved, null, 14.6, 121.0,
            "TD-1", "T-1", "Water, power", "Concrete", Guid.NewGuid(), "Ana Cruz");
        var sent = new CapturedRequest();

        var client = ClientReturning(ServiceResult<ParcelDto>.Success(parcel, message), sent);

        var result = await client.CreateAsync(new CreateParcelRequest(
            "LOT-1", "Flat corner lot", 500m, "Residential", 2_500_000m, 25_000m,
            null, 14.6, 121.0, "TD-1", "T-1", "Water, power", "Concrete",
            parcel.OwnerId, ParcelStatus.Available));

        Assert.True(result.Ok);
        Assert.Equal(message, result.Message);
        Assert.NotNull(result.Value);
        Assert.Equal("LOT-1", result.Value!.Label);
        Assert.Equal(ParcelStatus.Reserved, result.Value.Status);
        Assert.Equal("Ana Cruz", result.Value.OwnerName);

        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/v1/parcels", sent.Path);
        // The request record travels with camelCase names and the status as its enum text.
        Assert.Contains("\"label\":\"LOT-1\"", sent.Body);
        Assert.Contains("\"status\":\"Available\"", sent.Body);
    }

    [Fact]
    public async Task Every_call_uses_the_route_and_verb_the_api_serves()
    {
        var sent = new List<CapturedRequest>();
        var client = ClientWith(async request =>
        {
            sent.Add(new CapturedRequest
            {
                Method = request.Method,
                Path = request.RequestUri?.AbsolutePath,
                Body = request.Content is null ? null : await request.Content.ReadAsStringAsync()
            });
            return await Envelope("{\"ok\":false,\"message\":\"stub\",\"value\":null}");
        });

        var parcelId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        await client.ListAsync();
        await client.GetAsync(parcelId);
        await client.ListFilterOptionsAsync();
        await client.ListOwnersAsync();
        await client.ListActiveAgentsAsync();
        await client.CreateOwnerAsync(new CreateOwnerRequest("Ana Cruz", "0917 123 4567", null, true));
        await client.UpdateOwnerAsync(new UpdateOwnerRequest(ownerId, "Ana Cruz", "0917 123 4567", null, true));
        await client.ArchiveOwnerAsync(ownerId);
        await client.CreateAsync(new CreateParcelRequest(
            "LOT-1", "Flat corner lot", 500m, "Residential", 2_500_000m, 25_000m,
            null, 14.6, 121.0, "TD-1", "T-1", "Water, power", "Concrete", ownerId));
        await client.UpdateAsync(new UpdateParcelRequest(
            parcelId, "LOT-1", "Flat corner lot", 500m, "Residential", null, 14.6, 121.0,
            "TD-1", "T-1", "Water, power", "Concrete", ownerId));
        await client.ChangePriceAsync(new ChangeParcelPriceRequest(parcelId, 2_600_000m, 26_000m));
        await client.ReassignAsync(new ReassignParcelRequest(parcelId, Guid.NewGuid()));
        await client.ArchiveAsync(parcelId);

        var expected = new (string Method, string Path)[]
        {
            ("GET", "/api/v1/parcels"),
            ("GET", $"/api/v1/parcels/{parcelId}"),
            ("GET", "/api/v1/parcels/filter-options"),
            ("GET", "/api/v1/parcels/owners"),
            ("GET", "/api/v1/parcels/agents"),
            ("POST", "/api/v1/parcels/owners"),
            ("PUT", $"/api/v1/parcels/owners/{ownerId}"),
            ("DELETE", $"/api/v1/parcels/owners/{ownerId}"),
            ("POST", "/api/v1/parcels"),
            ("PUT", $"/api/v1/parcels/{parcelId}"),
            ("PATCH", $"/api/v1/parcels/{parcelId}/price"),
            ("POST", $"/api/v1/parcels/{parcelId}/reassign"),
            ("DELETE", $"/api/v1/parcels/{parcelId}")
        };

        Assert.Equal(expected, sent.Select(request => (request.Method!.Method, request.Path!)));
    }

    [Fact]
    public async Task AServiceRefusalKeepsItsMessage()
    {
        const string message = "That parcel was not found or has already been archived.";

        var client = ClientReturning(ServiceResult<bool>.Fail(message), new CapturedRequest());

        var result = await client.ArchiveAsync(Guid.NewGuid());

        Assert.False(result.Ok);
        Assert.Equal(message, result.Message);
        Assert.False(result.Value);
    }

    [Fact]
    public async Task TransportFailuresGetTheOneWording()
    {
        var parcelId = Guid.NewGuid();

        var expired = ClientWith(_ => Respond(HttpStatusCode.Unauthorized));
        Assert.Equal("Your session expired. Sign in again.", (await expired.GetAsync(parcelId)).Message);

        var broken = ClientWith(_ => Respond(HttpStatusCode.InternalServerError));
        var brokenResult = await broken.GetAsync(parcelId);
        Assert.False(brokenResult.Ok);
        Assert.Equal("Something went wrong. Try again.", brokenResult.Message);

        // A 200 that is not the envelope is a fault, not a business answer.
        var unreadable = ClientWith(_ => Envelope("not json"));
        Assert.Equal("Something went wrong. Try again.", (await unreadable.GetAsync(parcelId)).Message);

        var offline = ClientWith(_ => throw new HttpRequestException("No route to host."));
        Assert.Equal(
            "Could not reach the server. Check the connection and try again.",
            (await offline.GetAsync(parcelId)).Message);
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private static ApiParcelService ClientReturning<T>(ServiceResult<T> result, CapturedRequest sent)
    {
        var json = JsonSerializer.Serialize(ServiceResultEnvelope<T>.From(result), ApiJson.Options);
        return ClientWith(async request =>
        {
            // The request is disposed by the client, so its parts are recorded while it is alive.
            sent.Method = request.Method;
            sent.Path = request.RequestUri?.AbsolutePath;
            sent.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return await Envelope(json);
        });
    }

    private static ApiParcelService ClientWith(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
    {
        var http = new HttpClient(new StubHandler(respond))
        {
            BaseAddress = new Uri("http://127.0.0.1:5039/")
        };
        // Signed out: no bearer token, so the request shape is what this test measures.
        return new ApiParcelService(http, new AuthClient(new HttpClient(new StubHandler(
            _ => Respond(HttpStatusCode.Unauthorized)))));
    }

    private static Task<HttpResponseMessage> Respond(HttpStatusCode status) =>
        Task.FromResult(new HttpResponseMessage(status));

    private static Task<HttpResponseMessage> Envelope(string json) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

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
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request);
    }
}
