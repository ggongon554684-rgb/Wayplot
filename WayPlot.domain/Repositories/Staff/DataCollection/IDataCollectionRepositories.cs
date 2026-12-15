using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Repositories.Staff.DataCollection;
// Only the methods the Data Collection services need. Steps 5 and 6 add list/search methods when the screens need them.
// Entities come back TRACKED, so a service can change them and call SaveAsync on the unit of work.

public interface IOwnerRepository
{
    Task<Owner?> GetAsync(Guid id);
    Task<IReadOnlyList<Owner>> ListAsync();
    Task<IReadOnlyList<Owner>> ListForVisibleParcelsAsync(TenantDataScope scope);
    void Add(Owner owner);
}

public interface IParcelRepository
{
    /// <summary>The parcel with its Owner loaded.</summary>
    Task<Parcel?> GetAsync(Guid id);
    /// <summary>All parcels with Owner loaded, ordered by Label.</summary>
    Task<IReadOnlyList<Parcel>> ListAsync();
    Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope);
    Task<IReadOnlyList<ParcelFilterOption>> ListFilterOptionsAsync();
    Task<IReadOnlyList<ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope);
    Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope);
    /// <summary>Checks labels across active and archived parcels, optionally excluding the edited parcel.</summary>
    Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null);
    Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId);
    void Add(Parcel parcel);
    void Touch(Parcel parcel);
}

public interface IParcelPhotoRepository
{
    Task<int> CountByParcelAsync(Guid parcelId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParcelPhotoThumbnailDto>> ListByParcelAsync(Guid parcelId, CancellationToken cancellationToken = default);
    Task<ParcelPhoto?> GetAsync(Guid photoId, CancellationToken cancellationToken = default);
    Task<ParcelPhotoImageDto?> GetImageAsync(Guid photoId, CancellationToken cancellationToken = default);
    void Add(ParcelPhoto photo);
    void AddData(ParcelPhotoData data);
    void Remove(ParcelPhoto photo);
    Task<int> DeleteDataAsync(Guid photoId, CancellationToken cancellationToken = default);
}

public interface IContactRepository
{
    Task<Contact?> GetAsync(Guid id, TenantDataScope? scope = null);
    /// <summary>Contacts available as referrers, ordered by name, without tracking.</summary>
    Task<IReadOnlyList<Contact>> ListReferralContactsAsync(TenantDataScope? scope = null);
    /// <summary>First contact whose PhoneNormalized equals the phone OR whose Email equals the email. Null arguments are ignored.</summary>
    Task<Contact?> FindByPhoneOrEmailAsync(string? phoneNormalized, string? email);
    /// <summary>Contacts matching any normalized phone or email in the supplied batch, without tracking.</summary>
    Task<IReadOnlyList<Contact>> FindMatchesAsync(IReadOnlyCollection<string> phoneNumbers, IReadOnlyCollection<string> emails, TenantDataScope? scope = null);
    /// <summary>Contacts ordered by name. Matches the text against name, email and (for 3+ digits) phone. Blank returns everyone.</summary>
    Task<IReadOnlyList<Contact>> SearchAsync(string? text, TenantDataScope? scope = null);
    void Add(Contact contact);
}

public interface IDuplicateInquiryRepository
{
    void Add(DuplicateInquiry inquiry);
}

public interface IUtilityRepository
{
    Task<IReadOnlyList<Utility>> ListByNamesAsync(IReadOnlyCollection<string> names);
    void Add(Utility utility);
    void AddParcelUtility(ParcelUtility link);
    void RemoveParcelUtility(ParcelUtility link);
}

public interface IExternalReferrerRepository
{
    Task<ExternalReferrer?> FindByPhoneNormalizedAsync(string phoneNormalized);
    Task<ExternalReferrer?> GetAsync(Guid id);
    void Add(ExternalReferrer referrer);
    void AddContactReferral(ContactReferral referral);
}
