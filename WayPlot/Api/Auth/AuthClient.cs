using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;

namespace WayPlot.Api.Auth;

/// <summary>Talks to WayPlot.api. First sign-in needs a connection.</summary>
public sealed class AuthClient(HttpClient http)
{
    /// <summary>The bearer token for the Parcel API, held in memory only for the life of the sign-in.</summary>
    public string? Token { get; private set; }

    public async Task<LoginResult?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync(
            "api/v1/auth/login", new LoginRequest(username, password), ApiJson.Options, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            Token = null;
            return null;
        }

        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResult>(ApiJson.Options, ct);
        Token = login?.Token;
        return login;
    }

    /// <summary>Sign-out: the token never outlives the session it was issued for.</summary>
    public void ClearToken() => Token = null;

    /// <summary>
    /// Creates a login in the caller's own workspace. The API refuses the call unless the admin
    /// credentials it carries belong to an active Tenant Admin of that workspace.
    /// </summary>
    public async Task<ServiceResult<CreateStaffAccountResult>> CreateStaffAccountAsync(
        CreateStaffAccountRequest request, CancellationToken ct = default)
    {
        try
        {
            var response = await http.PostAsJsonAsync("api/v1/auth/users", request, ApiJson.Options, ct);
            if (response.IsSuccessStatusCode)
            {
                var created = await response.Content.ReadFromJsonAsync<CreateStaffAccountResult>(ApiJson.Options, ct);
                return created is null
                    ? ServiceResult<CreateStaffAccountResult>.Fail(
                        "The account was created but not confirmed. Check the Team screen.")
                    : ServiceResult<CreateStaffAccountResult>.Success(created, "Staff account created.");
            }

            return ServiceResult<CreateStaffAccountResult>.Fail(await ReadProblemAsync(response, ct));
        }
        catch (Exception)
        {
            return ServiceResult<CreateStaffAccountResult>.Fail(
                "Could not reach the server. Start the API and try again.");
        }
    }

    private static async Task<string> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        const string fallback = "The user could not be created.";
        var body = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(body)) return fallback;
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.String
                && document.RootElement.GetString() is { Length: > 0 } sentence)
                return sentence;
            foreach (var key in new[] { "detail", "title" })
            {
                if (document.RootElement.TryGetProperty(key, out var value)
                    && value.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(value.GetString()))
                    return value.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Not a problem document; fall back to the raw sentence below.
        }
        return body.Length > 300 ? body[..300] : body;
    }
}
