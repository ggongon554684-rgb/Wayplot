using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;

namespace WayPlot.Api.Auth;

/// <summary>Talks to WayPlot.api. First sign-in needs a connection.</summary>
public sealed class AuthClient(HttpClient http)
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(15);

    /// <summary>The bearer token for the API, held in memory only for the life of the sign-in.</summary>
    public string? Token { get; private set; }

    public async Task<LoginResult?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CallTimeout);
        var response = await http.PostAsJsonAsync(
            "api/v1/auth/login", new LoginRequest(username, password), ApiJson.Options, timeout.Token);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            Token = null;
            return null;
        }

        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResult>(ApiJson.Options, timeout.Token);
        Token = login?.Token;
        return login;
    }

    /// <summary>Sign-out: the token never outlives the session it was issued for.</summary>
    public void ClearToken() => Token = null;

    /// <summary>Rotates the signed-in user's password via WayPlot.api.</summary>
    public async Task<ServiceResult<bool>> ChangePasswordAsync(
        ChangePasswordRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return ServiceResult<bool>.Fail("Sign in again before changing your password.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CallTimeout);
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, "api/v1/auth/change-password");
            message.Content = JsonContent.Create(request, options: ApiJson.Options);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);

            using var response = await http.SendAsync(message, timeout.Token);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return ServiceResult<bool>.Fail("Your session expired. Sign in again.");

            if (response.IsSuccessStatusCode)
            {
                var envelope = await response.Content
                    .ReadFromJsonAsync<ServiceResultEnvelope<bool>>(ApiJson.Options, timeout.Token);
                return envelope is null
                    ? ServiceResult<bool>.Fail("The password change was not confirmed.")
                    : envelope.ToResult();
            }

            return ServiceResult<bool>.Fail(await ReadProblemAsync(response, timeout.Token));
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail("Could not reach the server. Start the API and try again.");
        }
    }

    /// <summary>
    /// Creates a login in the caller's own workspace. The API refuses the call unless the admin
    /// credentials it carries belong to an active Tenant Admin of that workspace.
    /// </summary>
    public async Task<ServiceResult<CreateStaffAccountResult>> CreateStaffAccountAsync(
        CreateStaffAccountRequest request, CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CallTimeout);
        try
        {
            var response = await http.PostAsJsonAsync("api/v1/auth/users", request, ApiJson.Options, timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                var created = await response.Content.ReadFromJsonAsync<CreateStaffAccountResult>(ApiJson.Options, timeout.Token);
                return created is null
                    ? ServiceResult<CreateStaffAccountResult>.Fail(
                        "The account was created but not confirmed. Check the Team screen.")
                    : ServiceResult<CreateStaffAccountResult>.Success(created, "Staff account created.");
            }

            return ServiceResult<CreateStaffAccountResult>.Fail(await ReadProblemAsync(response, timeout.Token));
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
