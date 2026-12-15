using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;

namespace WayPlot.api.Controllers.Shared.DataCollection;

/// <summary>
/// The Contacts endpoints. Deliberately thin: bind the request, call IContactService, return the
/// envelope. Every business outcome (including a duplicate capture, which is a success with
/// MatchedExisting = true) comes back as HTTP 200 with the service's own message. Role checks and
/// the Agent/Branch row scope stay in ContactService through TenantAccessPolicy, not here.
/// </summary>
[ApiController]
[Route("api/v1/contacts")]
[Authorize]
public sealed class ContactsController(IContactService contacts) : ControllerBase
{
    private const string ContactIdMismatch =
        "The contact in the address does not match the contact in the request.";

    [HttpPost("search")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<PeopleListItemDto>>> SearchAsync(
        [FromBody] PeopleFilter filter) =>
        ServiceResultEnvelope<IReadOnlyList<PeopleListItemDto>>.From(await contacts.ListPeopleAsync(filter));

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ContactListItem>>> ListAsync(
        [FromQuery] string? search = null) =>
        ServiceResultEnvelope<IReadOnlyList<ContactListItem>>.From(await contacts.ListAsync(search));

    [HttpGet("referral-options")]
    public async Task<ServiceResultEnvelope<ContactReferralOptions>> ListReferralOptionsAsync() =>
        ServiceResultEnvelope<ContactReferralOptions>.From(await contacts.ListReferralOptionsAsync());

    [HttpGet("{id:guid}")]
    public async Task<ServiceResultEnvelope<ContactListItem>> GetAsync(Guid id) =>
        ServiceResultEnvelope<ContactListItem>.From(await contacts.GetAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<CaptureContactResult>> CaptureAsync(
        CaptureContactRequest request) =>
        ServiceResultEnvelope<CaptureContactResult>.From(await contacts.CaptureAsync(request));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<ContactListItem>> UpdateAsync(
        Guid id, UpdateContactRequest request)
    {
        if (id != request.ContactId)
            return ServiceResultEnvelope<ContactListItem>.Fail(ContactIdMismatch);
        return ServiceResultEnvelope<ContactListItem>.From(await contacts.UpdateAsync(request));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ArchiveAsync(Guid id) =>
        ServiceResultEnvelope<bool>.From(await contacts.ArchiveContactAsync(id));
}
