using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Repositories.Staff.DealsPayments;
public interface IDocumentRepository
{
    Task<int> CountForDealAsync(Guid dealId);
    Task<int> CountForParcelAsync(Guid parcelId);
    Task<IReadOnlyList<DocumentListItem>> ListForDealAsync(Guid dealId);
    Task<IReadOnlyList<DocumentListItem>> ListForParcelAsync(Guid parcelId);
    Task<Document?> GetAsync(Guid documentId);
    Task<DocumentData?> GetDataAsync(Guid documentId);
    void Add(Document document);
    void AddData(DocumentData data);
    void Remove(Document document);
}

public interface ICommissionRepository
{
    Task<Commission?> GetAsync(Guid id);
    Task<IReadOnlyList<Commission>> ListAsync(Guid? recipientStaffId, Guid? branchId, bool includeCompanyShares);
    Task<IReadOnlyList<Commission>> ListByDealAsync(Guid dealId);
    Task<bool> ExistsForDealAsync(Guid dealId);
    void Add(Commission commission);
}

public interface ICommissionRuleRepository
{
    Task<IReadOnlyList<CommissionRuleVersionRecord>> ListVersionsAsync();
    void AddVersion(CommissionRuleVersionRecord version);
}

public interface IReferralBonusRepository
{
    Task<ReferralBonus?> GetAsync(Guid id);
    Task<IReadOnlyList<ReferralBonus>> ListAsync(Guid? referrerStaffId, Guid? branchId);
    Task<IReadOnlyList<ReferralBonus>> ListByDealAsync(Guid dealId);
    Task<bool> ExistsForDealAsync(Guid dealId);
    void Add(ReferralBonus bonus);
}

public interface IDealRepository
{
    /// <summary>The tracked deal with its lead, contact, parcel and payments loaded.</summary>
    Task<Deal?> GetAsync(Guid id);
    Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id);
    Task<Deal?> GetForDocumentMutationAsync(Guid id);
    /// <summary>Deals for the deal-management screen, without tracking.</summary>
    Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId);
    /// <summary>
    /// Every confirmed Current/Overdue deal in scope for the reminder inbox, with its lead, contact,
    /// parcel and payments loaded. Never page-capped: the oldest unpaid deals must not fall off the end.
    /// </summary>
    Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope);
    /// <summary>Confirmed FullyPaid deals without any commission rows, for idempotent backfill.</summary>
    Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync();
    /// <summary>True when a deal already holds the parcel.</summary>
    Task<bool> ActiveForParcelExistsAsync(Guid parcelId);
    /// <summary>The active deal holding a parcel, if one exists.</summary>
    Task<Deal?> GetActiveForParcelAsync(Guid parcelId);
    Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId);
    Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId);
    /// <summary>Parcel ids held by a FullyPaid deal. Those lots are sold, paid off and off the map.</summary>
    Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync();
    Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId);
    Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null);
    void Add(Deal deal);
    void Touch(Deal deal);
}

public interface IPaymentRepository
{
    /// <summary>The tracked payment with its deal, parcel and deal payments loaded.</summary>
    Task<Payment?> GetAsync(Guid id);
    /// <summary>Payments for one deal, newest first, without tracking.</summary>
    Task<IReadOnlyList<Payment>> ListByDealAsync(Guid dealId);
    Task<bool> ReceiptExistsAsync(string receiptNo);
    void Add(Payment payment);
}

public interface ILandownerPayoutRepository
{
    /// <summary>Payouts for one deal, newest first.</summary>
    Task<IReadOnlyList<LandownerPayout>> ListByDealAsync(Guid dealId);
    void Add(LandownerPayout payout);
}
