using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;

namespace WayPlot.Api.DataCollection;

/// <summary>
/// IContactService over WayPlot.api. It sends the same request records the in-process service takes
/// and returns the same ServiceResult, so the presenter cannot tell the difference; the transport
/// itself, its messages and its status mapping live in <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiContactService(HttpClient http, AuthClient auth) : IContactService
{
    private const string BaseRoute = "api/v1/contacts";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<IReadOnlyList<PeopleListItemDto>>> ListPeopleAsync(PeopleFilter filter) =>
        call.SendAsync<IReadOnlyList<PeopleListItemDto>>(HttpMethod.Post, $"{BaseRoute}/search", filter);

    public Task<ServiceResult<IReadOnlyList<ContactListItem>>> ListAsync(string? search) =>
        call.SendAsync<IReadOnlyList<ContactListItem>>(
            HttpMethod.Get,
            string.IsNullOrWhiteSpace(search)
                ? BaseRoute
                : $"{BaseRoute}?search={Uri.EscapeDataString(search)}");

    public Task<ServiceResult<ContactListItem>> GetAsync(Guid contactId) =>
        call.SendAsync<ContactListItem>(HttpMethod.Get, $"{BaseRoute}/{contactId}");

    public Task<ServiceResult<CaptureContactResult>> CaptureAsync(CaptureContactRequest request) =>
        call.SendAsync<CaptureContactResult>(HttpMethod.Post, BaseRoute, request);

    public Task<ServiceResult<ContactListItem>> UpdateAsync(UpdateContactRequest request) =>
        call.SendAsync<ContactListItem>(HttpMethod.Put, $"{BaseRoute}/{request.ContactId}", request);

    public Task<ServiceResult<bool>> ArchiveContactAsync(Guid contactId) =>
        call.SendAsync<bool>(HttpMethod.Delete, $"{BaseRoute}/{contactId}");

    public Task<ServiceResult<ContactReferralOptions>> ListReferralOptionsAsync() =>
        call.SendAsync<ContactReferralOptions>(HttpMethod.Get, $"{BaseRoute}/referral-options");
}
