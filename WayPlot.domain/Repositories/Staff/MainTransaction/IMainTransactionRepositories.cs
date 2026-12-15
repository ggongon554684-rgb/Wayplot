using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Repositories.Staff.MainTransaction;
public interface ILeadRepository
{
    /// <summary>The lead with Contact and Parcel loaded.</summary>
    Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null);
    /// <summary>The lead with Contact and Parcel loaded for display, without tracking.</summary>
    Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null);
    /// <summary>Leads matching the optional stage and contact/parcel search, newest activity first.</summary>
    Task<IReadOnlyList<Lead>> ListAsync(LeadStage? stage, string? search, Guid? assignedStaffId = null, TenantDataScope? scope = null);
    /// <summary>
    /// Every open lead in scope for the reminder inbox, with Contact and Parcel loaded, quietest first.
    /// Never page-capped: the quietest leads are the ones the inbox exists to show.
    /// </summary>
    Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope);
    Task<int> CountOpenByStageAsync(LeadStage stage);
    /// <summary>Leads on the parcel with Contact and Parcel loaded, newest activity first.</summary>
    Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null);
    Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId);
    /// <summary>The contact's most recent lead that is not Lost, or null.</summary>
    Task<Lead?> GetLatestActiveForContactAsync(Guid contactId);
    /// <summary>True when the contact already has a lead on the parcel that is not Lost.</summary>
    Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId);
    /// <summary>True when a different lead on the parcel is in Negotiation.</summary>
    Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId);
    Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null);
    void Add(Lead lead);
}

public interface IInteractionRepository
{
    /// <summary>Interactions with lead, contact and parcel loaded, newest first, without tracking.</summary>
    Task<IReadOnlyList<Interaction>> ListAsync(Guid? leadId, InteractionType? type, TenantDataScope? scope = null);
    /// <summary>Interactions for one lead, newest first, without tracking.</summary>
    Task<IReadOnlyList<Interaction>> ListByLeadAsync(Guid leadId, TenantDataScope? scope = null);
    void Add(Interaction interaction);
}

public interface IStageHistoryRepository
{
    /// <summary>Stage changes for one lead, oldest first, without tracking.</summary>
    Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId);
    void Add(StageHistory history);
}

public interface IServiceCaseRepository
{
    Task<ServiceCase?> GetAsync(Guid id, TenantDataScope scope, Guid? excludedSubjectStaffId = null);
    Task<IReadOnlyList<ServiceCase>> ListByContactAsync(
        Guid contactId, TenantDataScope scope, Guid? excludedSubjectStaffId = null);
    Task<IReadOnlyList<ServiceCase>> ListByOwnerAsync(
        Guid ownerId, TenantDataScope scope, Guid? excludedSubjectStaffId = null);
    Task<IReadOnlyList<ServiceCase>> ListOpenComplaintsAsync(
        TenantDataScope scope, Guid? excludedSubjectStaffId = null);

    /// <summary>
    /// Archived cases only, newest archive first. Every working list hides them, so this is the one
    /// read that brings back the reason they were cleared with.
    /// </summary>
    Task<IReadOnlyList<ServiceCase>> ListArchivedAsync(
        TenantDataScope scope, Guid? excludedSubjectStaffId = null);
    void Add(ServiceCase serviceCase);
}
