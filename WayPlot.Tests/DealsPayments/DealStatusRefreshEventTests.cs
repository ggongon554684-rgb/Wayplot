using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using Xunit;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Tests.DealsPayments;

public sealed class DealStatusRefreshEventTests
{
    [Theory]
    [InlineData(Roles.Agent)]
    [InlineData(Roles.TenantAdmin)]
    public async Task Refresh_dispatches_only_for_a_status_change_that_saved_successfully(string role)
    {
        var changed = CreateDeal(DealStatus.Overdue);
        var unchanged = CreateDeal(DealStatus.Current);
        var conflict = CreateDeal(DealStatus.Overdue);
        var events = new EventCollector();
        var factory = new UnitOfWorkFactory([changed, unchanged, conflict], conflict.Id);
        var service = CreateService(factory, events, role, Guid.NewGuid());

        var result = await service.RefreshDealStatusesAsync();

        Assert.True(result.Ok);
        Assert.Contains("1 conflicting row(s) were skipped", result.Message);
        var dealChanged = Assert.Single(events.Events.OfType<DealChanged>());
        Assert.Equal(changed.Id, dealChanged.DealId);
    }

    [Fact]
    public async Task Refresh_refuses_SuperAdmin()
    {
        var events = new EventCollector();
        var factory = new UnitOfWorkFactory([], Guid.Empty);
        var service = CreateService(factory, events, Roles.SuperAdmin, Guid.NewGuid());

        var result = await service.RefreshDealStatusesAsync();

        Assert.False(result.Ok);
        Assert.Equal("Cannot refresh deal statuses: Super Admin cannot access tenant records.", result.Message);
        Assert.Equal(0, factory.CreateCount);
        Assert.Empty(events.Events);
    }

    [Fact]
    public async Task Refresh_refuses_an_unauthenticated_Agent()
    {
        var events = new EventCollector();
        var factory = new UnitOfWorkFactory([], Guid.Empty);
        var service = CreateService(factory, events, Roles.Agent, null);

        var result = await service.RefreshDealStatusesAsync();

        Assert.False(result.Ok);
        Assert.Equal(
            "Cannot refresh deal statuses: your staff account could not be identified. Sign in again.",
            result.Message);
        Assert.Equal(0, factory.CreateCount);
        Assert.Empty(events.Events);
    }

    [Fact]
    public async Task Refresh_is_a_no_op_for_BranchManager()
    {
        var deal = CreateDeal(DealStatus.Overdue);
        var events = new EventCollector();
        var factory = new UnitOfWorkFactory([deal], Guid.Empty);
        var service = CreateService(factory, events, Roles.BranchManager, Guid.NewGuid());

        var result = await service.RefreshDealStatusesAsync();

        Assert.True(result.Ok);
        Assert.False(result.Value);
        Assert.Equal("No deal statuses were refreshed.", result.Message);
        Assert.Equal(0, factory.CreateCount);
        Assert.Empty(events.Events);
        Assert.Equal(DealStatus.Overdue, deal.Status);
    }

    [Fact]
    public async Task Refresh_is_a_no_op_for_a_read_only_session()
    {
        var deal = CreateDeal(DealStatus.Overdue);
        var events = new EventCollector();
        var factory = new UnitOfWorkFactory([deal], Guid.Empty);
        var service = CreateService(factory, events, Roles.TenantAdmin, Guid.NewGuid(), readOnly: true);

        var result = await service.RefreshDealStatusesAsync();

        Assert.True(result.Ok);
        Assert.False(result.Value);
        Assert.Equal(0, factory.CreateCount);
        Assert.Empty(events.Events);
        Assert.Equal(DealStatus.Overdue, deal.Status);
    }

    private static DealService CreateService(
        ITenantUnitOfWorkFactory factory,
        IDomainEventDispatcher events,
        string role,
        Guid? staffId,
        bool readOnly = false)
    {
        var user = new TestUser(role, staffId, readOnly);
        return new DealService(
            factory, events, user, new TestClock(), null!, new TenantAccessPolicy(user),
            TimeProvider.System, new DefaultPipelineStageProvider());
    }

    private static Deal CreateDeal(DealStatus status)
    {
        var parcelId = Guid.NewGuid();
        return new Deal
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            Parcel = new Parcel { Id = parcelId, Label = "Lot 1", Status = ParcelStatus.Sold },
            ContactId = Guid.NewGuid(),
            Price = 100m,
            ReservationFee = 100m,
            ConfirmedAtUtc = DateTime.UtcNow.AddDays(1),
            Status = status,
            IsActive = true
        };
    }

    private sealed class EventCollector : IDomainEventDispatcher
    {
        public List<IDomainEvent> Events { get; } = [];
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default)
        {
            Events.Add(domainEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    private sealed class TestUser(string role, Guid? staffId, bool readOnly) : ICurrentUser
    {
        public Guid? UserId => staffId;
        public string UserName => "test";
        public Guid? TenantId => null;
        public Guid? BranchId => role == Roles.BranchManager ? Guid.Empty : null;
        public string Role => role;
        public Tier? Tier => null;
        public bool IsAuthenticated => staffId is not null;
        public bool ReadOnly => readOnly;
        public bool IsSystemOperation => false;
    }

    private sealed class UnitOfWorkFactory(IReadOnlyList<Deal> deals, Guid conflictingDealId)
        : ITenantUnitOfWorkFactory
    {
        public int CreateCount { get; private set; }

        public ITenantUnitOfWork Create()
        {
            CreateCount++;
            return new UnitOfWork(deals, conflictingDealId);
        }
    }

    private sealed class UnitOfWork : ITenantUnitOfWork
    {
        private readonly Guid _conflictingDealId;
        private readonly DealRepository _deals;
        private Deal? _touched;

        public UnitOfWork(IReadOnlyList<Deal> deals, Guid conflictingDealId)
        {
            _conflictingDealId = conflictingDealId;
            _deals = new DealRepository(deals, deal => _touched = deal);
        }

        public IOwnerRepository Owners => null!;
        public IParcelRepository Parcels => null!;
        public IUtilityRepository Utilities => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IContactRepository Contacts => null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IStaffRepository Staff => null!;
        public IBranchRepository Branches => throw new NotSupportedException();
        public ISettingRepository Settings => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public ILeadRepository Leads => null!;
        public IInteractionRepository Interactions => null!;
        public IStageHistoryRepository StageHistories => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IDealRepository Deals => _deals;
        public IPaymentRepository Payments => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;
        public ICommissionRepository Commissions => null!;
        public ICommissionRuleRepository CommissionRules => null!;
        public IReferralBonusRepository ReferralBonuses => null!;
        public ICampaignRepository Campaigns => null!;
        public IMessageLogRepository MessageLogs => null!;
        public IServiceCaseRepository ServiceCases => null!;

        public Task<int> SaveAsync()
        {
            if (_touched?.Id == _conflictingDealId)
                throw new DealLifecycleConcurrencyConflictException(new InvalidOperationException("stale version"));
            return Task.FromResult(1);
        }

        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => ExecuteInTransactionAsync(operation);
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private sealed class DealRepository(IReadOnlyList<Deal> deals, Action<Deal> touch) : IDealRepository
        {
            public Task<Deal?> GetAsync(Guid id) => Task.FromResult(deals.FirstOrDefault(deal => deal.Id == id));
            public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotImplementedException();
            public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotImplementedException();
            public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) => Task.FromResult(deals);
            public Task<IReadOnlyList<Deal>> ListForRemindersAsync(
                WayPlot.domain.Common.Security.TenantDataScope scope) => Task.FromResult(deals);
            public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() => throw new NotImplementedException();
            public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotImplementedException();
            public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotImplementedException();
            public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) => throw new NotImplementedException();
            public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() =>
                Task.FromResult<IReadOnlyList<Guid>>([]);

            public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) => throw new NotImplementedException();
            public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotImplementedException();
            public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, WayPlot.domain.Common.Security.TenantDataScope? scope = null) => throw new NotImplementedException();
            public void Add(Deal deal) => throw new NotImplementedException();
            public void Touch(Deal deal) => touch(deal);
        }
    }
}
