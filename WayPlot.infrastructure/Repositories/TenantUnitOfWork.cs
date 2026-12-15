using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.infrastructure.Repositories.Admin.Admin;
using WayPlot.infrastructure.Repositories.Admin.DealsPayments;
using WayPlot.infrastructure.Repositories.Staff.Campaigns;
using WayPlot.infrastructure.Repositories.Staff.DataCollection;
using WayPlot.infrastructure.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Repositories.Staff.MainTransaction;

namespace WayPlot.infrastructure.Repositories;

/// <summary>Wraps ONE TenantDbContext. Disposing the unit of work disposes the context.</summary>
internal sealed class TenantUnitOfWork : ITenantUnitOfWork
{
    private readonly TenantDbContext _db;

    public TenantUnitOfWork(TenantDbContext db)
    {
        _db = db;
        Owners = new OwnerRepository(db);
        Parcels = new ParcelRepository(db);
        Utilities = new UtilityRepository(db);
        ParcelPhotos = new ParcelPhotoRepository(db);
        Documents = new DocumentRepository(db);
        Contacts = new ContactRepository(db);
        ExternalReferrers = new ExternalReferrerRepository(db);
        Staff = new StaffRepository(db);
        Branches = new BranchRepository(db);
        Settings = new SettingRepository(db);
        ActionDismissals = new ActionDismissalRepository(db);
        Leads = new LeadRepository(db);
        Interactions = new InteractionRepository(db);
        StageHistories = new StageHistoryRepository(db);
        DuplicateInquiries = new DuplicateInquiryRepository(db);
        Deals = new DealRepository(db);
        Payments = new PaymentRepository(db);
        LandownerPayouts = new LandownerPayoutRepository(db);
        Commissions = new CommissionRepository(db);
        CommissionRules = new CommissionRuleRepository(db);
        ReferralBonuses = new ReferralBonusRepository(db);
        Campaigns = new CampaignRepository(db);
        MessageLogs = new MessageLogRepository(db);
        ServiceCases = new ServiceCaseRepository(db);
    }

    public IOwnerRepository Owners { get; }
    public IParcelRepository Parcels { get; }
    public IUtilityRepository Utilities { get; }
    public IParcelPhotoRepository ParcelPhotos { get; }
    public IDocumentRepository Documents { get; }
    public IContactRepository Contacts { get; }
    public IExternalReferrerRepository ExternalReferrers { get; }
    public IStaffRepository Staff { get; }
    public IBranchRepository Branches { get; }
    public ISettingRepository Settings { get; }
    public IActionDismissalRepository ActionDismissals { get; }
    public ILeadRepository Leads { get; }
    public IInteractionRepository Interactions { get; }
    public IStageHistoryRepository StageHistories { get; }
    public IDuplicateInquiryRepository DuplicateInquiries { get; }
    public IDealRepository Deals { get; }
    public IPaymentRepository Payments { get; }
    public ILandownerPayoutRepository LandownerPayouts { get; }
    public ICommissionRepository Commissions { get; }
    public ICommissionRuleRepository CommissionRules { get; }
    public IReferralBonusRepository ReferralBonuses { get; }
    public ICampaignRepository Campaigns { get; }
    public IMessageLogRepository MessageLogs { get; }
    public IServiceCaseRepository ServiceCases { get; }

    public async Task<int> SaveAsync()
    {
        if (_db.IsReadOnlySession)
            throw new InvalidOperationException(TenantAccessPolicy.ReadOnlyWorkspaceMessage);

        try
        {
            return await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry => entry.Entity is global::WayPlot.domain.Entities.Staff))
        {
            throw new StaffConcurrencyConflictException(ex);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry => entry.Entity is Branch or BranchCommissionSplit))
        {
            throw new BranchConcurrencyConflictException(ex);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry => entry.Entity is Owner or Parcel or ParcelPhoto or ParcelUtility or Utility))
        {
            throw new ParcelConcurrencyConflictException(ex);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry => entry.Entity is Document))
        {
            throw new DocumentConcurrencyConflictException(ex);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry =>
            entry.Entity is Deal or Payment or Commission or ReferralBonus or Contact or ContactReferral or ExternalReferrer or Lead))
        {
            throw new DealLifecycleConcurrencyConflictException(ex);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry =>
            entry.Entity is Setting or ActionDismissalRecord or CommissionRuleVersionRecord or CommissionRuleAgentOverride or CommissionRuleParcelOverride))
        {
            throw new SettingConcurrencyConflictException(ex);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry => entry.Entity is ServiceCase))
        {
            throw new ServiceCaseConcurrencyConflictException(ex);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry =>
            entry.Entity is Campaign or CampaignPromotion or CampaignAudienceMember or CampaignFilterParcel or CampaignFilterTemperature))
        {
            throw new CampaignConcurrencyConflictException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.Entries.Any(entry => entry.Entity is Branch)
            && ex.InnerException is SqlException sql
            && sql.Number is 2601 or 2627)
        {
            throw new BranchNameConflictException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.Entries.Any(entry => entry.Entity is BranchCommissionSplit)
            && ex.InnerException is SqlException sql
            && sql.Number is 2601 or 2627)
        {
            throw new BranchConcurrencyConflictException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.Entries.Any(entry => entry.Entity is Setting or CommissionRuleVersionRecord or ActionDismissalRecord)
            && ex.InnerException is SqlException sql
            && sql.Number is 2601 or 2627)
        {
            throw new SettingConcurrencyConflictException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.Entries.Any(entry => entry.Entity is Parcel)
            && ex.InnerException is SqlException sql
            && sql.Number is 2601 or 2627
            && sql.Message.Contains("UX_Parcel_Label", StringComparison.Ordinal))
        {
            throw new ParcelLabelConflictException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.Entries.Any(entry => entry.Entity is Deal)
            && ex.InnerException is SqlException sql
            && sql.Number is 2601 or 2627
            && sql.Message.Contains("UX_Deal_OneActivePerParcel", StringComparison.Ordinal))
        {
            throw new ActiveDealConflictException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException sql
            && sql.Number is 2601 or 2627
            && sql.Message.Contains("UX_Payment_Receipt", StringComparison.Ordinal))
        {
            throw new ReceiptNumberConflictException(ex);
        }
        catch (DbUpdateException ex) when (
            ex.Entries.Any(entry => entry.Entity is Contact)
            && ex.InnerException is SqlException sql
            && ContactDuplicateConflictDetector.IsContactUniqueViolation(sql.Number, sql.Message))
        {
            throw new ContactDuplicateConflictException(ex);
        }
    }

    public Task ExecuteInTransactionAsync(Func<Task> operation) =>
        ExecuteInTransactionAsync(operation, IsolationLevel.ReadCommitted);

    public async Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel)
    {
        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(isolationLevel);
            await operation();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (
            isolationLevel == IsolationLevel.Serializable
            && ex.InnerException is SqlException sql
            && sql.Number == 1205)
        {
            throw new StaffConcurrencyConflictException(ex);
        }
        catch (SqlException ex) when (isolationLevel == IsolationLevel.Serializable && ex.Number == 1205)
        {
            throw new StaffConcurrencyConflictException(ex);
        }
    }

    public async Task<bool> AcquirePipelineStagesLockAsync()
    {
        var transaction = _db.Database.CurrentTransaction?.GetDbTransaction()
            ?? throw new InvalidOperationException("The pipeline stages lock requires an active transaction.");
        await using var command = _db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = N'Exclusive',
                @LockOwner = N'Transaction',
                @LockTimeout = 15000;
            SELECT @result;
            """;
        var resource = command.CreateParameter();
        resource.ParameterName = "@resource";
        resource.Value = "WayPlot:PipelineStages";
        command.Parameters.Add(resource);
        var result = await command.ExecuteScalarAsync();
        return result is not null
            && result != DBNull.Value
            && Convert.ToInt32(result, CultureInfo.InvariantCulture) >= 0;
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();
}

/// <summary>Every Create() opens a fresh context on the signed-in tenant's database. Nothing is kept between operations.</summary>
internal sealed class TenantUnitOfWorkFactory(ITenantDbContextFactory dbFactory, TenantSession session)
    : ITenantUnitOfWorkFactory
{
    public ITenantUnitOfWork Create() => new TenantUnitOfWork(dbFactory.Create(session.ConnectionString));
}