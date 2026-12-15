using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;

namespace WayPlot.domain.Services.Staff.DataCollection;

/// <summary>
/// The contact surface ContactsPresenter needs, so the same screen can talk to the in-process
/// service or to WayPlot.api. Mirrors <see cref="ContactService"/> exactly: same names, parameters
/// and return types, and the same ServiceResult messages, because the messages are the UI text.
/// The static and internal helpers stay on <see cref="ContactService"/>: they are rules, not calls.
/// </summary>
public interface IContactService
{
    Task<ServiceResult<CaptureContactResult>> CaptureAsync(CaptureContactRequest request);
    Task<ServiceResult<ContactListItem>> UpdateAsync(UpdateContactRequest request);
    Task<ServiceResult<bool>> ArchiveContactAsync(Guid contactId);
    Task<ServiceResult<ContactListItem>> GetAsync(Guid contactId);
    Task<ServiceResult<IReadOnlyList<ContactListItem>>> ListAsync(string? search);
    Task<ServiceResult<IReadOnlyList<PeopleListItemDto>>> ListPeopleAsync(PeopleFilter filter);
    Task<ServiceResult<ContactReferralOptions>> ListReferralOptionsAsync();
}
