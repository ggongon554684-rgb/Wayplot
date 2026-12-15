using System.Data;
using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.Presenters.Shared.DealsPayments;
using WayPlot.Tests.UI;
using WayPlot.UI.Controls;
using WayPlot.Views.Shared.DataCollection;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// FIX2 L1 headless proof. The Deals and Contacts paths and the payment service must share one
/// status rule: Current and Overdue confirmed deals accept payments; every other status does not.
/// No rendering, snapshots or DPI matrices are involved (S16).
/// </summary>
public sealed class Fix2L1Tests
{
    private const string BlockedReason =
        "Only a confirmed deal that is not cancelled, defaulted or fully paid can receive payments.";

    [Theory]
    [InlineData(DealStatus.Current, false, true)]
    [InlineData(DealStatus.Overdue, false, true)]
    [InlineData(DealStatus.Current, true, false)]          // pending confirmation
    [InlineData(DealStatus.FullyPaid, false, false)]
    [InlineData(DealStatus.Cancelled, false, false)]
    [InlineData(DealStatus.Defaulted, false, false)]
    public void Deals_record_payment_allows_only_confirmed_current_and_overdue(
        DealStatus status, bool pending, bool expected)
    {
        var presenter = DealsPresenterFor(Roles.Agent);
        var deal = Deal(status, confirmed: !pending, active: true, balance: 50m);

        var action = presenter.GetActionStates(deal, null).RecordPayment;

        Assert.True(action.Visible);
        Assert.Equal(expected, action.Enabled);
        Assert.Equal(expected ? null : BlockedReason, action.DisabledReason);
    }

    [Theory]
    [InlineData(Roles.Agent)]
    public void Deals_record_payment_is_visible_for_roles_that_may_record_payments(string role)
    {
        var action = DealsPresenterFor(role)
            .GetActionStates(Deal(DealStatus.Overdue, true, true, 50m), null).RecordPayment;

        Assert.True(action.Visible);
        Assert.True(action.Enabled);
        Assert.Null(action.DisabledReason);
    }

    [Theory]
    [InlineData(Roles.TenantAdmin)]
    [InlineData(Roles.BranchManager)]
    [InlineData(Roles.SuperAdmin)]
    public void Deals_record_payment_is_hidden_for_roles_without_payment_permission(string role)
    {
        var action = DealsPresenterFor(role)
            .GetActionStates(Deal(DealStatus.Overdue, true, true, 50m), null).RecordPayment;

        Assert.False(action.Visible);
        Assert.False(action.Enabled);
        Assert.Null(action.DisabledReason);
    }

    [Fact]
    public void Deals_record_payment_stays_visible_but_muted_in_a_read_only_workspace()
    {
        var user = new FakeCurrentUser(Roles.Agent, Tier.A, readOnly: true);
        var presenter = new DealsPresenter(
            null!, null!, null!, null!, user, new DefaultPipelineStageProvider());

        var action = presenter
            .GetActionStates(Deal(DealStatus.Overdue, true, true, 50m), null).RecordPayment;

        Assert.True(action.Visible);
        Assert.False(action.Enabled);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, action.DisabledReason);
    }

    public static IEnumerable<object[]> RecordPaymentCases() =>
        from role in new[] { Roles.SuperAdmin, Roles.TenantAdmin, Roles.BranchManager, Roles.Agent }
        from status in new[]
        {
            DealStatus.Current, DealStatus.Overdue, DealStatus.FullyPaid,
            DealStatus.Cancelled, DealStatus.Defaulted
        }
        from pending in new[] { false, true }
        select new object[] { role, status, pending };

    [Theory]
    [MemberData(nameof(RecordPaymentCases))]
    public void Contacts_and_deals_record_payment_rule_is_identical(string role, DealStatus status, bool pending)
    {
        // Recording a payment is Agent work; a Tenant Admin confirms it instead.
        var roleAllowed = role is Roles.Agent;
        var expectedEnabled = roleAllowed && !pending && status is DealStatus.Current or DealStatus.Overdue;
        var deal = Deal(status, confirmed: !pending, active: true, balance: 50m);

        var deals = DealsPresenterFor(role).GetActionStates(deal, null).RecordPayment;
        var (contactsVisible, contactsEnabled, contactsReason) =
            ContactsRecordPayment(role, readOnly: false, status, pending);

        Assert.Equal(roleAllowed, deals.Visible);
        Assert.Equal(roleAllowed, contactsVisible);
        Assert.Equal(expectedEnabled, deals.Enabled);
        Assert.Equal(deals.Enabled, contactsEnabled);
        if (deals.Enabled)
        {
            Assert.Null(deals.DisabledReason);
            Assert.Null(contactsReason);
        }
        else if (roleAllowed)
        {
            Assert.Equal(BlockedReason, deals.DisabledReason);
            Assert.Equal(BlockedReason, contactsReason);
        }
        else
        {
            Assert.Null(deals.DisabledReason);
            Assert.Null(contactsReason);
        }
    }

    [Theory]
    [InlineData(Roles.SuperAdmin)]
    [InlineData(Roles.TenantAdmin)]
    [InlineData(Roles.BranchManager)]
    [InlineData(Roles.Agent)]
    public void Contacts_and_deals_record_payment_stay_visible_but_muted_when_read_only(string role)
    {
        var user = new FakeCurrentUser(role, Tier.A, readOnly: true);
        var presenter = new DealsPresenter(
            null!, null!, null!, null!, user, new DefaultPipelineStageProvider());
        var deals = presenter
            .GetActionStates(Deal(DealStatus.Overdue, true, true, 50m), null).RecordPayment;
        var (contactsVisible, contactsEnabled, contactsReason) =
            ContactsRecordPayment(role, readOnly: true, DealStatus.Overdue, pending: false);

        Assert.Equal(deals.Visible, contactsVisible);
        Assert.Equal(deals.Enabled, contactsEnabled);
        if (deals.Visible)
        {
            Assert.False(deals.Enabled);
            Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, deals.DisabledReason);
            Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, contactsReason);
        }
        else
        {
            Assert.Null(deals.DisabledReason);
            Assert.Null(contactsReason);
        }
    }

    [Fact]
    public async Task Payment_service_accepts_a_confirmed_overdue_deal()
    {
        var user = new FakeCurrentUser(Roles.Agent, Tier.A);
        var deal = EntityDeal(DealStatus.Overdue, staffId: user.UserId!.Value);
        var uow = new PaymentUnitOfWork(deal);
        var service = new DealService(
            new PaymentUnitOfWorkFactory(uow),
            new EventCollector(),
            user,
            new FixedClock(),
            null!,
            new TenantAccessPolicy(user),
            TimeProvider.System,
            new DefaultPipelineStageProvider());

        var result = await service.RecordPaymentAsync(new RecordPaymentRequest(
            deal.Id, 100m, new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc),
            PaymentMethod.Cash, "RCPT-OVERDUE-1"));

        Assert.True(result.Ok);
        Assert.NotNull(result.Value);
        Assert.Single(uow.Payments.Added);
        Assert.Equal(PaymentStatus.AwaitingAdmin, uow.Payments.Added[0].Status);
    }

    private static DealsPresenter DealsPresenterFor(string role)
    {
        var user = new FakeCurrentUser(role, Tier.A);
        return new DealsPresenter(
            null!, null!, null!, null!, user, new DefaultPipelineStageProvider());
    }

    private static DealListItem Deal(
        DealStatus status, bool confirmed, bool active, decimal balance) =>
        new(
            Guid.NewGuid(), Guid.NewGuid(), "Contact", "Parcel A", LeadStage.Negotiation,
            false, 1000m, 0m, 500m, 100m, 0m, balance, status, confirmed, active,
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            ParcelStatus.Reserved, false, false);

    private static Deal EntityDeal(DealStatus status, Guid staffId)
    {
        var leadId = Guid.NewGuid();
        var parcelId = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var lead = new Lead
        {
            Id = leadId,
            ParcelId = parcelId,
            ContactId = contactId,
            Stage = LeadStage.Negotiation
        };
        var parcel = new Parcel { Id = parcelId, Label = "Parcel A", Status = ParcelStatus.Reserved };
        var contact = new Contact
        {
            Id = contactId,
            FullName = "Contact"
        };
        lead.Contact = contact;
        lead.Parcel = parcel;
        return new Deal
        {
            Id = Guid.NewGuid(),
            LeadId = leadId,
            Lead = lead,
            ParcelId = parcelId,
            Parcel = parcel,
            ContactId = contactId,
            Contact = contact,
            AgentStaffId = staffId,
            Price = 1000m,
            ReservationFee = 100m,
            DownPayment = 500m,
            ConfirmedAtUtc = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            Status = status,
            IsActive = true,
            Payments = []
        };
    }

    private static (bool Visible, bool Enabled, string? Reason) ContactsRecordPayment(
        string role, bool readOnly, DealStatus status, bool pending)
    {
        using var view = new ContactsView();
        var user = new FakeCurrentUser(role, Tier.A, readOnly);
        view.Presenter = new ContactsPresenter(
            null!, null!, null!, null!, null!, null!, null!, null!,
            user, new FakeTenantFeatures(), new TenantAccessPolicy(user), new DefaultPipelineStageProvider());

        var person = new PeopleListItemDto(
            PersonKind.Client, Guid.NewGuid(), "Contact", "0917", "contact@example.test",
            "Agent One", 1, 1, 500m, 1, Guid.NewGuid(), false, Guid.NewGuid());
        var summary = new DealSummaryDto(
            Guid.NewGuid(), person.ContactId!.Value, Guid.NewGuid(), "Parcel A", null, status,
            1000m, 500m, 0m, 500m, 50m, DateTime.Today.AddDays(7), 500m,
            0m, 0, 8, 12, 2m, pending, "Agent One", null, null, null, null);

        var contact = new ContactListItem(
            person.ContactId!.Value, person.Name, person.Phone, person.Email,
            LeadSource.Referral, ContactType.Client, true, true);
        Set(view, "_selectedPerson", person);
        Set(view, "_selectedPersonId", person.Id);
        Set(view, "_selectedContactId", person.ContactId);
        Set(view, "_selectedContact", contact);
        Set(view, "_detailDeals", new[] { summary });
        Set(view, "_detailLeads", Array.Empty<ContactLeadCardDto>());
        Set(view, "_detailParcels", Array.Empty<ParcelDto>());
        Invoke(view, "ClearDetailContent");
        Invoke(view, "AddContactDetailsSection", person, contact);
        Invoke(view, "AddMoneyBlocks", (object)new[] { summary });
        Invoke(view, "AddLeadHistorySection", (object?)null);
        Invoke(view, "AddParcelsSection", (object?)null);
        Invoke(view, "BuildDetailActions", person);

        var button = FindControls<System.Windows.Forms.Button>(view)
            .FirstOrDefault(control => control.Text == "Record payment");
        if (button is null) return (false, false, null);

        // The detail pane is not shown in the headless host, so its child controls report
        // Visible=false through their parent. Button existence is the S6 hidden/muted proof.
        return (true, button.Enabled, DisabledReason(button));
    }

    private static void Set(object target, string field, object? value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(target, value);

    private static string? DisabledReason(System.Windows.Forms.Button button)
    {
        if (button.Parent is null) return null;
        var trackers = typeof(StyledButton)
            .GetField("DisabledToolTipTrackers", BindingFlags.Static | BindingFlags.NonPublic)!
            .GetValue(null)!;
        object?[] args = [button.Parent, null];
        var found = (bool)trackers.GetType().GetMethod("TryGetValue")!.Invoke(trackers, args)!;
        if (!found || args[1] is not { } tracker) return null;
        var reasons = (System.Collections.IDictionary)tracker.GetType()
            .GetField("_reasons", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(tracker)!;
        return reasons.Contains(button) ? reasons[button]?.ToString() : null;
    }

    private static object? Invoke(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(target, args);

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }

    private sealed class EventCollector : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    }

    private sealed class PaymentUnitOfWorkFactory(PaymentUnitOfWork uow) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => uow;
    }

    private sealed class PaymentUnitOfWork(Deal deal) : ITenantUnitOfWork
    {
        public PaymentRepository Payments { get; } = new();

        IPaymentRepository ITenantUnitOfWork.Payments => Payments;
        IDealRepository ITenantUnitOfWork.Deals => new DealRepository(deal);
        public IOwnerRepository Owners => null!;
        public IParcelRepository Parcels => null!;
        public IUtilityRepository Utilities => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IContactRepository Contacts => null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IStaffRepository Staff => null!;
        public IBranchRepository Branches => null!;
        public ISettingRepository Settings => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public ILeadRepository Leads => null!;
        public IInteractionRepository Interactions => null!;
        public IStageHistoryRepository StageHistories => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;
        public ICommissionRepository Commissions => null!;
        public ICommissionRuleRepository CommissionRules => null!;
        public IReferralBonusRepository ReferralBonuses => null!;
        public ICampaignRepository Campaigns => null!;
        public IMessageLogRepository MessageLogs => null!;
        public IServiceCaseRepository ServiceCases => null!;

        public Task<int> SaveAsync() => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class PaymentRepository : IPaymentRepository
    {
        public List<Payment> Added { get; } = [];

        public Task<Payment?> GetAsync(Guid id) => Task.FromResult<Payment?>(null);
        public Task<IReadOnlyList<Payment>> ListByDealAsync(Guid dealId) =>
            Task.FromResult<IReadOnlyList<Payment>>(Added);
        public Task<bool> ReceiptExistsAsync(string receiptNo) =>
            Task.FromResult(Added.Any(item => item.ReceiptNo == receiptNo));
        public void Add(Payment payment) => Added.Add(payment);
    }

    private sealed class DealRepository(Deal deal) : IDealRepository
    {
        public Task<Deal?> GetAsync(Guid id) =>
            Task.FromResult(id == deal.Id ? deal : null);
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() => throw new NotSupportedException();
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public void Add(Deal item) => throw new NotSupportedException();
        public void Touch(Deal item) { }
    }
}
