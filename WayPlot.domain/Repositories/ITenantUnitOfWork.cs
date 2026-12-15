using System.Data;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;

namespace WayPlot.domain.Repositories;

/// <summary>One short-lived unit of work per operation. Dispose it when the operation ends.</summary>
public interface ITenantUnitOfWork : IAsyncDisposable
{
    IOwnerRepository Owners { get; }
    IParcelRepository Parcels { get; }
    IUtilityRepository Utilities { get; }
    IParcelPhotoRepository ParcelPhotos { get; }
    IDocumentRepository Documents { get; }
    IContactRepository Contacts { get; }
    IExternalReferrerRepository ExternalReferrers { get; }
    IStaffRepository Staff { get; }
    IBranchRepository Branches { get; }
    ISettingRepository Settings { get; }
    IActionDismissalRepository ActionDismissals { get; }
    ILeadRepository Leads { get; }
    IInteractionRepository Interactions { get; }
    IStageHistoryRepository StageHistories { get; }
    IDuplicateInquiryRepository DuplicateInquiries { get; }
    IDealRepository Deals { get; }
    IPaymentRepository Payments { get; }
    ILandownerPayoutRepository LandownerPayouts { get; }
    ICommissionRepository Commissions { get; }
    ICommissionRuleRepository CommissionRules { get; }
    IReferralBonusRepository ReferralBonuses { get; }
    ICampaignRepository Campaigns { get; }
    IMessageLogRepository MessageLogs { get; }
    IServiceCaseRepository ServiceCases { get; }

    /// <summary>Saves everything changed in this unit of work. Returns the number of rows written.</summary>
    Task<int> SaveAsync();

    Task ExecuteInTransactionAsync(Func<Task> operation);
    Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel);
    Task<bool> AcquirePipelineStagesLockAsync();
}

/// <summary>Creates a unit of work for the signed-in tenant. Services call Create() per operation and never keep the result.</summary>
public interface ITenantUnitOfWorkFactory
{
    ITenantUnitOfWork Create();
}