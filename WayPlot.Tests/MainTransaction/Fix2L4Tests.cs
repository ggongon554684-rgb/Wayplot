using System.Data;
using System.Reflection;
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
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.Tests.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Presentation;
using WayPlot.Views.Shared.DataCollection;
using WayPlot.Views.Shared.MainTransaction;
using WayPlot.Views.Staff.MainTransaction;

namespace WayPlot.Tests.MainTransaction;

/// <summary>
/// FIX2 L4 proof. The dialog itself kept its M8 behaviour; the active screens need reachable,
/// rule-driven entry points and a visible service refusal. Reflection keeps these tests compiling
/// before the new members exist, so the first run fails on the missing behaviour. No visual harness
/// work is involved (S16).
/// </summary>
public sealed class Fix2L4Tests
{
    [Fact]
    public void Move_stage_dialog_returns_ok_and_the_chosen_stage()
    {
        using var dialog = new MoveStageDialog(Stages(LeadStage.Contacted, LeadStage.Viewing));
        dialog.SelectStage(LeadStage.Viewing);
        Field(dialog, "txtNote").GetType().GetProperty("Text")!.SetValue(Field(dialog, "txtNote"), "moving on");

        Invoke(dialog, "Save");

        Assert.Equal(DialogResult.OK, dialog.DialogResult);
        var result = Assert.IsType<MoveStageDialogResult>(dialog.Result);
        Assert.Equal(LeadStage.Viewing, result.TargetStage);
        Assert.Equal("moving on", result.Note);
        Assert.Null(result.LostReason);
    }

    [Fact]
    public void Move_stage_choices_come_from_the_stage_provider_and_never_offer_closed()
    {
        var moves = new[]
        {
            Option(LeadStage.Contacted, true),
            Option(LeadStage.Viewing, true),
            Option(LeadStage.Lost, true),
            Option(LeadStage.Closed, true, opensClosedRequest: true)
        };

        var choices = MoveStageChoices(Stages(
            LeadStage.Contacted, LeadStage.Viewing, LeadStage.Lost, LeadStage.Closed), moves);

        Assert.Equal(
            ["Contacted", "Viewing", "Lost"],
            choices.Select(stage => stage.Name));
        Assert.DoesNotContain(choices, stage => stage.Key == PipelineStageDefinition.Key(LeadStage.Closed));
    }

    [Fact]
    public async Task Move_stage_button_is_visible_and_enabled_when_an_allowed_move_exists()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Contacted, "Contacted"));
        await ConfigureMoveAsync(dialog, [Option(LeadStage.Viewing, true)], true, false, "role denied");

        var button = FindButton(dialog, "Move stage...");
        Assert.True(OwnVisible(button));
        Assert.True(button.Enabled);
        Assert.Null(ToolTipFor(dialog, button));
    }

    [Fact]
    public async Task Move_stage_button_stays_visible_but_muted_when_every_move_is_denied()
    {
        const string reason = "This lead is already finished.";
        using var dialog = new LeadFileDialog(File(LeadStage.Closed, "Closed"));
        await ConfigureMoveAsync(dialog, [Option(LeadStage.Lost, false, reason)], true, false, "role denied");

        var button = FindButton(dialog, "Move stage...");
        Assert.True(OwnVisible(button));
        Assert.False(button.Enabled);
        Assert.Equal(reason, ToolTipFor(dialog, button));
    }

    [Fact]
    public async Task Move_stage_button_is_hidden_for_a_role_that_cannot_mutate_leads()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Contacted, "Contacted"));
        await ConfigureMoveAsync(dialog, [Option(LeadStage.Viewing, true)], false, false, "read-only role");

        Assert.False(OwnVisible(FindButton(dialog, "Move stage...")));
    }

    [Fact]
    public async Task Move_stage_button_stays_visible_but_muted_in_a_read_only_workspace()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Contacted, "Contacted"));
        await ConfigureMoveAsync(dialog, [Option(LeadStage.Viewing, true)], true, true, "role denied");

        var button = FindButton(dialog, "Move stage...");
        Assert.True(OwnVisible(button));
        Assert.False(button.Enabled);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, ToolTipFor(dialog, button));
    }

    [Fact]
    public void Contacts_detail_offers_move_stage_from_the_allowed_moves()
    {
        using var view = new ContactsView();
        var user = new FakeCurrentUser(Roles.Agent, Tier.A);
        var access = new TenantAccessPolicy(user);
        view.Presenter = (ContactsPresenter)CreatePresenter(null, user, new FakeTenantFeatures(), access);

        var person = Person();
        var lead = new ContactLeadCardDto(
            Guid.NewGuid(), Guid.NewGuid(), "Blk 1 Lot 2", LeadStage.Contacted, "Contacted",
            "Agent One", DateTime.UtcNow);
        Set(view, "_selectedPerson", person);
        Set(view, "_selectedPersonId", person.Id);
        Set(view, "_selectedContactId", person.ContactId);
        Set(view, "_selectedContact", new ContactListItem(
            person.ContactId!.Value, person.Name, person.Phone, person.Email,
            LeadSource.Other, ContactType.Customer, true, true));
        Set(view, "_detailDeals", Array.Empty<DealSummaryDto>());
        Set(view, "_detailLeads", new[] { lead });
        Set(view, "_detailParcels", Array.Empty<ParcelDto>());
        Set(view, "_leadStageMoves", new Dictionary<Guid, IReadOnlyList<LeadMoveOptionDto>>
        {
            [lead.LeadId] = [Option(LeadStage.Viewing, true), Option(LeadStage.Closed, false, opensClosedRequest: true)]
        });
        Invoke(view, "ClearDetailContent");
        Invoke(view, "AddContactDetailsSection", person, Field(view, "_selectedContact"));
        Invoke(view, "AddLeadHistorySection", (object?)null);
        Invoke(view, "AddParcelsSection", (object?)null);
        Invoke(view, "BuildDetailActions", person);

        var button = FindControls<Button>(view).SingleOrDefault(control => control.Text == "Move stage");
        Assert.NotNull(button);
        Assert.True(button.Enabled);
    }

    [Fact]
    public async Task Presenter_passes_the_dialog_request_to_the_lead_service()
    {
        var (presenter, lead, histories) = PresenterWithLeadService();
        var request = new MoveStageRequest(lead.Id, LeadStage.Contacted, "moving on", null);

        var result = await InvokePresenterMoveAsync(presenter, request);

        Assert.True(result.Ok, result.Message);
        Assert.Equal(LeadStage.Contacted, lead.Stage);
        var history = Assert.Single(histories.Added);
        Assert.Equal(lead.Id, history.LeadId);
        Assert.Equal(LeadStage.New, history.FromStage);
        Assert.Equal(LeadStage.Contacted, history.ToStage);
        Assert.Equal("moving on", history.Note);
    }

    [Fact]
    public async Task Service_refusal_is_shown_inline_in_the_lead_file()
    {
        const string refusal = "A lead moves one step at a time. The next stage is Viewing.";
        using var dialog = new LeadFileDialog(File(LeadStage.Contacted, "Contacted"));
        SetProperty(dialog, "MoveHandler",
            new Func<MoveStageRequest, Task<ServiceResult<LeadDto>>>(_ =>
                Task.FromResult(ServiceResult<LeadDto>.Fail(refusal))));

        var result = await InvokeSubmitAsync(dialog,
            new MoveStageRequest(dialog_Id(dialog), LeadStage.Closed, null, null));

        Assert.False(result.Ok);
        Assert.Equal(refusal, StatusText(dialog));
        Assert.Equal(Theme.ErrorText, ((Label)Field(dialog, "lblStatus")).ForeColor);
    }

    private static IReadOnlyList<PipelineStageInfo> Stages(params LeadStage[] stages) =>
        stages.Select((stage, index) => new PipelineStageInfo(
            PipelineStageDefinition.Key(stage), StageName(stage), index, stage is not (LeadStage.Closed or LeadStage.Lost)))
            .ToList();

    private static string StageName(LeadStage stage) => stage switch
    {
        LeadStage.Contacted => "Contacted",
        LeadStage.Viewing => "Viewing",
        LeadStage.Lost => "Lost",
        LeadStage.Closed => "Closed",
        _ => PipelineStageDefinition.Key(stage)
    };

    private static LeadMoveOptionDto Option(
        LeadStage stage, bool allowed, string? reason = null, bool opensClosedRequest = false) =>
        new(stage, allowed, reason, stage == LeadStage.Lost, opensClosedRequest);

    private static LeadFileDto File(LeadStage stage, string stageName) =>
        new(Guid.NewGuid(), "Ana Client", "09175550123", "ana@example.com", "Blk 1 Lot 2",
            stage, stageName, 1000m, Stages(stage), [], []);

    private static PeopleListItemDto Person() =>
        new(PersonKind.Client, Guid.NewGuid(), "Ana Client", "09175550123", "ana@example.com",
            "Agent One", 1, 1, 1000m, 1, Guid.NewGuid(), false, Guid.NewGuid());

    private static Guid dialog_Id(LeadFileDialog dialog)
    {
        var file = Field(dialog, "_file");
        return (Guid)file.GetType().GetProperty("Id")!.GetValue(file)!;
    }

    private static IReadOnlyList<PipelineStageInfo> MoveStageChoices(
        IReadOnlyList<PipelineStageInfo> stages, IReadOnlyList<LeadMoveOptionDto> moves)
    {
        var type = typeof(DealActionPresentation).Assembly.GetType("WayPlot.UI.Presentation.LeadStagePresentation")
            ?? throw new Xunit.Sdk.XunitException("Missing UI type LeadStagePresentation.");
        var method = type.GetMethod("MoveStageChoices", BindingFlags.Public | BindingFlags.Static)
            ?? throw new Xunit.Sdk.XunitException("Missing LeadStagePresentation.MoveStageChoices.");
        return (IReadOnlyList<PipelineStageInfo>)method.Invoke(null, [stages, moves])!;
    }

    private static object CreatePresenter(
        LeadService? leads, ICurrentUser user, ITenantFeatures features, TenantAccessPolicy access)
    {
        var constructor = typeof(ContactsPresenter).GetConstructors().Single();
        var args = constructor.GetParameters().Select<ParameterInfo, object?>(parameter =>
        {
            if (parameter.ParameterType == typeof(LeadService)
                || parameter.ParameterType == typeof(ILeadService)) return leads;
            if (parameter.ParameterType == typeof(ICurrentUser)) return user;
            if (parameter.ParameterType == typeof(ITenantFeatures)) return features;
            if (parameter.ParameterType == typeof(TenantAccessPolicy)) return access;
            if (parameter.ParameterType == typeof(IPipelineStageProvider)) return new DefaultPipelineStageProvider();
            return null;
        }).ToArray();
        return constructor.Invoke(args);
    }

    private static (ContactsPresenter Presenter, Lead Lead, StageHistoryRepository Histories)
        PresenterWithLeadService()
    {
        var user = new FakeCurrentUser(Roles.Agent, Tier.A);
        var features = new FakeTenantFeatures();
        var access = new TenantAccessPolicy(user);
        var contactId = Guid.NewGuid();
        var parcelId = Guid.NewGuid();
        var lead = new Lead
        {
            Id = Guid.NewGuid(),
            ContactId = contactId,
            Contact = new Contact { Id = contactId, FullName = "Ana Client", Phone = "0917", Email = "ana@example.test" },
            ParcelId = parcelId,
            Parcel = new Parcel { Id = parcelId, Label = "Blk 1 Lot 2" },
            Stage = LeadStage.New,
            AssignedStaffId = user.UserId
        };
        var histories = new StageHistoryRepository();
        var settings = new SettingRepository(PipelineStageConfigJson.Serialize(
            new PipelineStageConfigHistory([
                new PipelineStageConfigVersion(1, DateTime.UtcNow, "test", PipelineStageDefinition.Defaults)
            ])));
        var uow = new LeadUnitOfWork(lead, settings, histories);
        var leads = new LeadService(
            new LeadUnitOfWorkFactory(uow), new EventCollector(), user, new FixedClock(), access,
            new DefaultPipelineStageProvider(), TimeProvider.System, features);
        var presenter = (ContactsPresenter)CreatePresenter(leads, user, features, access);
        return (presenter, lead, histories);
    }

    private static async Task<ServiceResult<LeadDto>> InvokePresenterMoveAsync(
        ContactsPresenter presenter, MoveStageRequest request)
    {
        var method = presenter.GetType().GetMethod("MoveStageAsync", BindingFlags.Instance | BindingFlags.Public)
            ?? throw new Xunit.Sdk.XunitException("Missing ContactsPresenter.MoveStageAsync.");
        var task = method.Invoke(presenter, [request]) as Task<ServiceResult<LeadDto>>
            ?? throw new Xunit.Sdk.XunitException("MoveStageAsync returned the wrong task type.");
        return await task;
    }

    private static async Task<ServiceResult<LeadDto>> InvokeSubmitAsync(
        LeadFileDialog dialog, MoveStageRequest request)
    {
        var method = Method(dialog, "SubmitMoveStageAsync");
        var task = method.Invoke(dialog, [request]) as Task<ServiceResult<LeadDto>>
            ?? throw new Xunit.Sdk.XunitException("SubmitMoveStageAsync returned the wrong task type.");
        return await task;
    }

    private static async Task ConfigureMoveAsync(
        LeadFileDialog dialog,
        IReadOnlyList<LeadMoveOptionDto> moves,
        bool roleAllowed,
        bool readOnly,
        string unavailableReason)
    {
        SetProperty(dialog, "AllowedMovesHandler",
            new Func<Guid, Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>>>(_ =>
                Task.FromResult(ServiceResult<IReadOnlyList<LeadMoveOptionDto>>.Success(moves))));
        var method = Method(dialog, "ConfigureStageActionsAsync");
        var args = method.GetParameters().Select<ParameterInfo, object?>(parameter =>
        {
            if (parameter.ParameterType == typeof(Guid)) return Guid.Empty;
            if (parameter.ParameterType == typeof(bool))
                return parameter.Name == "roleAllowed" ? roleAllowed : readOnly;
            if (parameter.ParameterType == typeof(string)) return unavailableReason;
            return null;
        }).ToArray();
        await Assert.IsAssignableFrom<Task>(method.Invoke(dialog, args));
    }

    private static void SetProperty(LeadFileDialog dialog, string name, object value)
    {
        var property = dialog.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new Xunit.Sdk.XunitException($"Missing dialog property {name}.");
        property.SetValue(dialog, value);
    }

    private static MethodInfo Method(LeadFileDialog dialog, string name) =>
        dialog.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new Xunit.Sdk.XunitException($"Missing dialog method {name}.");

    private static object Field(object target, string name) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(target)
        ?? throw new Xunit.Sdk.XunitException($"Missing field {name}.");

    private static void Set(object target, string field, object? value)
    {
        var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new Xunit.Sdk.XunitException($"Missing field {field}.");
        info.SetValue(target, value);
    }

    private static object? Invoke(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(target, args);

    private static string? ToolTipFor(LeadFileDialog dialog, Control button)
    {
        if (button.Parent is not null)
        {
            var trackers = typeof(StyledButton)
                .GetField("DisabledToolTipTrackers", BindingFlags.Static | BindingFlags.NonPublic)!
                .GetValue(null)!;
            object?[] args = [button.Parent, null];
            var found = (bool)trackers.GetType().GetMethod("TryGetValue")!.Invoke(trackers, args)!;
            if (found && args[1] is { } tracker)
            {
                var reasons = (System.Collections.IDictionary)tracker.GetType()
                    .GetField("_reasons", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(tracker)!;
                if (reasons.Contains(button))
                    return reasons[button]?.ToString();
            }
        }
        return null;
    }

    private static string StatusText(LeadFileDialog dialog) => ((Label)Field(dialog, "lblStatus")).Text;

    /// <summary>WinForms Visible also considers the unshown parent form; read the control's own flag.</summary>
    private static bool OwnVisible(Control control)
    {
        var getState = typeof(Control).GetMethod("GetState", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new Xunit.Sdk.XunitException("Control.GetState is unavailable.");
        return (bool)getState.Invoke(control, [2])!;
    }

    private static Button FindButton(Control root, string text) =>
        Descendants(root).OfType<Button>().Single(button => button.Text == text);

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child))
                yield return nested;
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

    private sealed class LeadUnitOfWorkFactory(LeadUnitOfWork uow) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => uow;
    }

    private sealed class LeadUnitOfWork(
        Lead lead, SettingRepository settings, StageHistoryRepository histories) : ITenantUnitOfWork
    {
        public ILeadRepository Leads { get; } = new LeadRepository(lead);
        public ISettingRepository Settings { get; } = settings;
        public IStageHistoryRepository StageHistories { get; } = histories;
        public IOwnerRepository Owners => null!;
        public IParcelRepository Parcels => null!;
        public IUtilityRepository Utilities => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IContactRepository Contacts => null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IStaffRepository Staff => null!;
        public IBranchRepository Branches => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public IInteractionRepository Interactions => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IDealRepository Deals => null!;
        public IPaymentRepository Payments => null!;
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

    private sealed class LeadRepository(Lead lead) : ILeadRepository
    {
        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) =>
            Task.FromResult(id == lead.Id ? lead : null);
        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListAsync(
            LeadStage? stage, string? search, Guid? assignedStaffId = null, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) =>
            throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) => throw new NotSupportedException();
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) => Task.FromResult(false);
        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Lead item) => throw new NotSupportedException();
    }

    private sealed class SettingRepository(string json) : ISettingRepository
    {
        public Task<Setting?> GetForDisplayAsync(string key) => throw new NotSupportedException();
        public Task<Setting?> GetByKeyAsync(string key) =>
            Task.FromResult<Setting?>(new Setting { Key = key, Value = json });
        public void Add(Setting setting) => throw new NotSupportedException();
    }

    private sealed class StageHistoryRepository : IStageHistoryRepository
    {
        public List<StageHistory> Added { get; } = [];
        public Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<StageHistory>>(Added);
        public void Add(StageHistory history) => Added.Add(history);
    }
}
