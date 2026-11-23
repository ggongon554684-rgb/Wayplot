using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.DataCollection;
using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

public partial class ContactsView : UserControl, IContactsView, IScreenView
{
    private const string DetailExtensionTag = "contact-detail-section-extension";

    private ContactsPresenter? _presenter;
    private readonly BindingList<PeopleListItemDto> _rows = [];
    private IReadOnlySet<PersonKind> _kinds = new HashSet<PersonKind>();
    private readonly HashSet<Guid> _selectedPeople = [];
    private Guid? _selectedPersonId;
    private Guid? _selectedContactId;
    private PeopleListItemDto? _selectedPerson;
    private ContactListItem? _selectedContact;
    private IReadOnlyList<PeopleListItemDto> _people = [];
    private IReadOnlyList<DealSummaryDto> _detailDeals = [];
    private IReadOnlyList<ContactLeadCardDto> _detailLeads = [];
    private IReadOnlyList<ParcelDto> _detailParcels = [];
    private readonly Dictionary<Guid, IReadOnlyList<DealPaymentDto>> _detailPayments = [];
    private readonly Dictionary<Guid, LeadMoveOptionDto?> _requestClosedOptions = [];
    private readonly Dictionary<Guid, DetailSection> _paymentSections = [];
    private readonly HashSet<Guid> _expandedPayments = [];
    private int _dealLoadToken;
    private int _preferredDetailWidth = ContactsDetailPresentation.DefaultWidth;
    private bool _detailOpen;
    private bool _settingsLoaded;
    private bool _loadInProgress;
    private bool _suppressSelection;
    private readonly Dictionary<string, Func<Guid, string>> _columnLookups = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _mutedColumnReasons = new(StringComparer.Ordinal);
    private readonly List<Control> _extensionControls = [];
    private string _normalStatus = "Loading people...";

    public ContactsView()
    {
        InitializeComponent();
        ConfigureGrid();
        ApplyTheme();

        screen.SearchChanged += (_, _) => AsyncUiEvent.Run(
            this, () => LoadContactsAsync(screen.SearchText), "Could not refresh contacts. Try again.");
        screen.ErrorRetry = () => AsyncUiEvent.Run(
            this, () => LoadContactsAsync(screen.SearchText), "Could not refresh contacts. Try again.");

        btnKindAll.Click += (_, _) => AsyncUiEvent.Run(this, () => SetKindAsync(null), "Could not filter contacts. Try again.");
        btnKindCustomers.Click += (_, _) => AsyncUiEvent.Run(this, () => SetKindAsync(PersonKind.Customer), "Could not filter contacts. Try again.");
        btnKindClients.Click += (_, _) => AsyncUiEvent.Run(this, () => SetKindAsync(PersonKind.Client), "Could not filter contacts. Try again.");
        btnKindLandowners.Click += (_, _) => AsyncUiEvent.Run(this, () => SetKindAsync(PersonKind.Landowner), "Could not filter contacts. Try again.");
        cboAgent.SelectedIndexChanged += (_, _) => AsyncUiEvent.Run(this, async () =>
        {
            if (_presenter is null || _filterLoading > 0 || !cboAgent.Enabled) return;
            _presenter.SetAgentFilter(cboAgent.SelectedItem is StaffListItem staff && staff.Id != Guid.Empty
                ? staff.Id : null);
            await LoadContactsAsync(screen.SearchText);
        }, "Could not filter contacts. Try again.");
        btnNew.Click += (_, _) => AsyncUiEvent.Run(this, NewContactAsync, "Could not open the contact form. Try again.");
        btnImport.Click += (_, _) => AsyncUiEvent.Run(this, ImportCsvAsync, "Could not import contacts. Try again.");
        btnCloseDetail.Click += (_, _) => CloseDetail();
        screen.Grid.SelectionChanged += (_, _) => AsyncUiEvent.Run(this, SelectPersonAsync, "Could not load the selected contact. Try again.");
        detailPanel.Resize += (_, _) => SaveDetailWidth();
        statusTimer.Tick += (_, _) => RestoreStatus();

        ApplyKindSelection(null);
        UpdateAgentFilterAvailability();
    }

    // The shell top bar owns the visible title; this is only the screen identity string.
    public string Title => "Contacts";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowParcelOnMap { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid? ShowContactSelection { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ContactsPresenter? Presenter
    {
        set
        {
            _presenter = value;
            UpdateImportAction();
            UpdateAgentFilterAvailability();
            ApplyExtensionSlots();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DocumentsDialog>? DocumentsDialogFactory { get; set; }

    /// <summary>The one boolean the view uses instead of a role literal for staff assignment.</summary>
    public bool IsAssignableAgent(StaffListItem staff) =>
        _presenter?.IsAssignableAgent(staff) ?? ContactsPresenter.IsAssignableAgentRole(staff.Role);

    protected override async void OnLoad(EventArgs e)
    {
        try
        {
            base.OnLoad(e);
            LoadDetailWidth();
            ApplyDetailState(false);
            UpdateImportAction();
            UpdateAgentFilterAvailability();
            ApplyExtensionSlots();

            if (_presenter is null || DesignMode)
            {
                ApplyFinalState();
                return;
            }

            await LoadAgentsAsync();
            await _presenter.RefreshDealStatusesAsync();
            await LoadContactsAsync();
            if (ShowContactSelection is { } contactId)
                await OpenPendingContactAsync(contactId);
        }
        catch (Exception ex)
        {
            AppLog.Error("ContactsView.OnLoad", ex);
            if (!IsDisposed)
            {
                const string message = "Could not load contacts. Try again.";
                ShowStatus(message, true);
                screen.SetError(message);
            }
        }
        finally
        {
            _loadInProgress = false;
        }
    }

    private void ConfigureGrid()
    {
        var grid = screen.Grid;
        grid.AutoGenerateColumns = false;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.DataSource = _rows;
        grid.Columns.AddRange(
            GridColumn("colName", "Name", nameof(PeopleListItemDto.Name), 210),
            GridColumn("colKind", "Kind", nameof(PeopleListItemDto.Kind), 90),
            GridColumn("colPhone", "Phone", nameof(PeopleListItemDto.Phone), 130),
            GridColumn("colEmail", "Email", nameof(PeopleListItemDto.Email), 220),
            GridColumn("colAgent", "Agent", nameof(PeopleListItemDto.AssignedAgentName), 140),
            GridColumn("colOpenLeads", "Open leads", nameof(PeopleListItemDto.OpenLeadCount), 90),
            GridColumn("colDeals", "Deals", nameof(PeopleListItemDto.DealCount), 70),
            GridColumn("colBalance", "Balance", nameof(PeopleListItemDto.BalanceTotal), 110),
            GridColumn("colParcels", "Parcels", nameof(PeopleListItemDto.ParcelCount), 80));
        grid.CellFormatting += GridCellFormatting;
    }

    private DataGridViewTextBoxColumn GridColumn(string name, string header, string property, int width) =>
        new()
        {
            Name = name,
            HeaderText = header,
            DataPropertyName = property,
            Width = LogicalToDeviceUnits(width),
            ReadOnly = true
        };

    private void GridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        var grid = screen.Grid;
        if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
        if (grid.Rows[e.RowIndex].DataBoundItem is not PeopleListItemDto person) return;

        var name = grid.Columns[e.ColumnIndex].Name;
        switch (name)
        {
            case "colName":
                e.Value = person.Name + (person.HasOverdueDeal ? "  OVERDUE" : "");
                if (person.HasOverdueDeal)
                    e.CellStyle.ForeColor = Theme.Danger;
                return;
            case "colKind":
                e.Value = person.Kind.ToString();
                return;
            case "colPhone":
                e.Value = Dash(person.Phone);
                return;
            case "colEmail":
                e.Value = Dash(person.Email);
                return;
            case "colAgent":
                e.Value = Dash(person.AssignedAgentName);
                return;
            case "colOpenLeads":
                e.Value = person.OpenLeadCount.ToString(CultureInfo.InvariantCulture);
                return;
            case "colDeals":
                e.Value = person.DealCount.ToString(CultureInfo.InvariantCulture);
                return;
            case "colBalance":
                e.Value = person.Kind == PersonKind.Client ? Peso(person.BalanceTotal ?? 0) : "—";
                return;
            case "colParcels":
                e.Value = person.Kind == PersonKind.Landowner
                    ? person.ParcelCount.ToString(CultureInfo.InvariantCulture)
                    : "—";
                return;
        }

        if (_columnLookups.TryGetValue(name, out var lookup))
        {
            e.Value = Lookup(lookup, person.Id);
            if (_mutedColumnReasons.TryGetValue(name, out var reason))
                grid.Rows[e.RowIndex].Cells[e.ColumnIndex].ToolTipText = reason;
        }
    }

    private static string Lookup(Func<Guid, string> lookup, Guid id)
    {
        try { return lookup(id) ?? "—"; }
        catch { return "—"; }
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Background;
        screen.SubtitleLabel.Font = Theme.Body;
        screen.SubtitleLabel.ForeColor = Theme.TextMuted;
        cboAgent.Font = Theme.Body;
        screen.Grid.Font = Theme.Body;
        UpdateKindButtons();
        UpdateImportAction();
    }

    private async Task SetKindAsync(PersonKind? kind)
    {
        _kinds = kind is null
            ? new HashSet<PersonKind>()
            : new HashSet<PersonKind> { kind.Value };
        _presenter?.SetKindFilter(_kinds);
        ApplyKindSelection(kind);
        await LoadContactsAsync(screen.SearchText);
    }

    private void ApplyKindSelection(PersonKind? kind) => UpdateKindButtons(kind);

    private void UpdateKindButtons(PersonKind? kind = null)
    {
        var selected = kind switch
        {
            PersonKind.Customer => btnKindCustomers,
            PersonKind.Client => btnKindClients,
            PersonKind.Landowner => btnKindLandowners,
            _ => btnKindAll
        };
        var availability = new[]
        {
            btnKindAll, btnKindCustomers, btnKindClients, btnKindLandowners
        }.Select(button => new ButtonAvailability(
            button, true, true, null, ReferenceEquals(button, selected)));
        ButtonStyle.ApplyAvailability(availability, actionToolTip);
    }

    // Incremented while the combo is being populated so the handler ignores programmatic changes.
    private int _filterLoading;

    private async Task LoadAgentsAsync()
    {
        if (_presenter is null || !_presenter.IsAdmin)
        {
            UpdateAgentFilterAvailability();
            return;
        }
        var result = await _presenter.ListStaffAsync();
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            return;
        }
        _filterLoading++;
        try
        {
            cboAgent.Items.Clear();
            cboAgent.Items.Add(new StaffListItem(Guid.Empty, "", "All agents", "", null, true, 0, 0));
            foreach (var staff in result.Value.Where(item => item.IsActive && IsAssignableAgent(item)))
                cboAgent.Items.Add(staff);
            cboAgent.SelectedIndex = 0;
        }
        finally
        {
            _filterLoading--;
        }
        UpdateAgentFilterAvailability();
    }

    private void UpdateAgentFilterAvailability()
    {
        // S6: role denial is hidden; there is no state-muted presentation for this filter.
        var visible = _presenter?.IsAdmin ?? false;
        cboAgent.Visible = visible;
        cboAgent.Enabled = visible;
        cboAgent.ForeColor = Theme.TextPrimary;
        cboAgent.BackColor = Theme.Surface;
    }

    private async Task LoadContactsAsync(string? search = null, string? notice = null)
    {
        if (_presenter is null) return;
        _loadInProgress = true;
        screen.SetState(ViewState.Loading, "Loading contacts...");
        try
        {
            await _presenter.LoadAsync(search, notice);
        }
        catch (Exception ex)
        {
            AppLog.Error("ContactsView.LoadContactsAsync", ex);
            ShowStatus("Could not load contacts. Check the database connection and try again.", true);
        }
        finally
        {
            _loadInProgress = false;
            if (screen.State == ViewState.Loading)
                ApplyFinalState();
        }
    }

    private void ApplyFinalState()
    {
        var state = ContactsListState.ForPeople(_people.Count);
        if (state == ViewState.Content)
        {
            screen.SetState(ViewState.Content);
            return;
        }

        const string message = "No contacts yet";
        screen.SetState(ViewState.Empty, message);
        if (_presenter?.CanCapture == true)
            screen.SetEmptyAction("Add contact", () =>
                AsyncUiEvent.Run(this, NewContactAsync, "Could not open the contact form. Try again."));
        else
            screen.ClearEmptyAction();
    }

    private async Task NewContactAsync()
    {
        if (_presenter is null) return;
        var choices = await _presenter.GetReferralOptionsAsync();
        if (IsDisposed) return;
        if (!choices.Ok || choices.Value is null)
        {
            ShowStatus(choices.Message, true);
            return;
        }
        using var dialog = new ContactDialog
        {
            SaveHandler = _presenter.CaptureAsync,
            ReferralOptions = choices.Value
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } saved)
            return;
        screen.SearchText = string.Empty;
        screen.StopSearch();
        await LoadContactsAsync(null, saved.Message);
    }

    private async Task ImportCsvAsync()
    {
        if (_presenter is null || !_presenter.CanImport) return;
        using var dialog = new ContactImportDialog
        {
            ColumnsHandler = _presenter.ReadImportColumns,
            PreviewHandler = _presenter.PreviewImportAsync,
            ImportHandler = _presenter.ImportCsvAsync,
            CanMapAgent = _presenter.CanAssignImportedContacts
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } summary)
            return;
        await LoadContactsAsync(screen.SearchText,
            $"Import complete: {summary.ContactsCreated} contacts, {summary.LeadsCreated} leads, " +
            $"{summary.Duplicates} duplicates, {summary.Rejected} rejected.");
    }

    private void UpdateImportAction()
    {
        // S6: role-denied actions are hidden. Read-only workspace is a state, so it stays muted.
        var presenter = _presenter;
        var newVisible = presenter?.CanCapture ?? false;
        var importVisible = presenter?.CanImport ?? false;
        var readOnly = presenter is not null && IsWorkspaceReadOnly;
        var canCapture = newVisible && !readOnly;
        var canImport = importVisible && !readOnly;
        var reason = readOnly ? TenantAccessPolicy.ReadOnlyWorkspaceMessage : null;
        ButtonStyle.ApplyAvailability([
            new ButtonAvailability(btnNew, newVisible, canCapture,
                canCapture ? null : reason, true),
            new ButtonAvailability(btnImport, importVisible, canImport,
                canImport ? null : reason, false)
        ], actionToolTip);
    }

    private void ApplyExtensionSlots()
    {
        ClearExtensionControls();
        _columnLookups.Clear();
        _mutedColumnReasons.Clear();
        RemoveExtensionColumns();
        if (_presenter is null) return;

        var user = _presenter.CurrentUser;
        var features = _presenter.Features;
        AddExtensionButtons(SlotKeys.ContactsFilters, screen.FiltersPanel, user, features);
        AddExtensionButtons(SlotKeys.ContactsActions, screen.ActionsPanel, user, features);
        AddExtensionColumns(user, features);
    }

    private void ClearExtensionControls()
    {
        foreach (var control in _extensionControls)
        {
            control.Parent?.Controls.Remove(control);
            control.Dispose();
        }
        _extensionControls.Clear();
    }

    private void RemoveExtensionColumns()
    {
        var grid = screen.Grid;
        foreach (var column in grid.Columns.Cast<DataGridViewColumn>()
                     .Where(item => item.Name.StartsWith("extension.", StringComparison.Ordinal))
                     .ToList())
            grid.Columns.Remove(column);
    }

    private void AddExtensionButtons(
        string slotKey,
        Control panel,
        WayPlot.domain.Interfaces.ICurrentUser user,
        WayPlot.domain.Interfaces.ITenantFeatures features)
    {
        foreach (var item in ScreenExtensions.Resolve(slotKey, user, features))
        {
            var contribution = item.Factory();
            var (text, click, kind) = contribution switch
            {
                FilterContribution filter => (filter.Text, filter.Click, filter.Kind),
                ActionContribution action => (action.Text, action.Click, action.Kind),
                _ => (null, null, ButtonKind.Secondary)
            };
            if (text is null || click is null) continue;

            var button = new StyledButton
            {
                Text = text,
                Primary = kind == ButtonKind.Primary,
                Margin = Padding.Empty
            };
            panel.Controls.Add(button);
            _extensionControls.Add(button);
            var availability = item.Visibility == ModuleVisibility.Muted
                ? new ButtonAvailability(button, true, false, item.Reason, kind == ButtonKind.Primary)
                : new ButtonAvailability(button, true, true, null, kind == ButtonKind.Primary);
            ButtonStyle.ApplyAvailability([availability], actionToolTip);
            if (item.Visibility == ModuleVisibility.Visible)
            {
                var handler = click;
                button.Click += (_, _) => AsyncUiEvent.Run(
                    this, () => { handler(); return Task.CompletedTask; },
                    "Could not complete the screen action. Try again.");
            }
        }
    }

    private void AddExtensionColumns(
        WayPlot.domain.Interfaces.ICurrentUser user,
        WayPlot.domain.Interfaces.ITenantFeatures features)
    {
        var index = 0;
        foreach (var item in ScreenExtensions.Resolve(SlotKeys.ContactsColumns, user, features))
        {
            if (item.Factory() is not ColumnContribution column) continue;
            var name = "extension." + index++;
            var gridColumn = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = column.Header,
                DataPropertyName = string.Empty,
                Width = LogicalToDeviceUnits(column.Width),
                ReadOnly = true
            };
            if (item.Visibility == ModuleVisibility.Muted)
            {
                var reason = string.IsNullOrWhiteSpace(item.Reason)
                    ? "Not available for this workspace."
                    : item.Reason;
                gridColumn.HeaderCell.ToolTipText = reason;
                gridColumn.HeaderCell.Style.ForeColor = Theme.DisabledText;
                gridColumn.DefaultCellStyle.ForeColor = Theme.DisabledText;
                _mutedColumnReasons[name] = reason;
            }
            else
            {
                _columnLookups[name] = column.Lookup;
            }
            screen.Grid.Columns.Add(gridColumn);
        }
    }

    public void ShowContacts(IReadOnlyList<PeopleListItemDto> people)
    {
        if (IsDisposed) return;
        _people = people;
        _normalStatus = people.Count == 200
            ? "Showing the first 200. Refine the search."
            : people.Count == 1 ? "1 person" : $"{people.Count} people";
        // Always update summary when fresh data arrives, not only while "Loading...".
        screen.SubtitleLabel.Text = _normalStatus;
        screen.SubtitleLabel.ForeColor = Theme.TextMuted;

        _suppressSelection = true;
        _rows.RaiseListChangedEvents = false;
        _rows.Clear();
        foreach (var person in people)
            _rows.Add(person);
        _rows.RaiseListChangedEvents = true;
        _rows.ResetBindings();
        _suppressSelection = false;

        ApplyFinalState();
        if (_selectedPersonId is { } selectedId)
            SelectPersonInGrid(selectedId);
    }

    private async Task SelectPersonAsync()
    {
        if (_presenter is null || _suppressSelection) return;
        if (screen.Grid.CurrentRow?.DataBoundItem is not PeopleListItemDto person) return;
        _selectedPersonId = person.Id;
        _selectedPerson = person;
        await OpenDetailAsync(person);
    }

    private async Task OpenPendingContactAsync(Guid contactId)
    {
        if (_presenter is null) return;
        var person = _people.FirstOrDefault(item => item.Id == contactId);
        if (person is null)
        {
            var contact = await _presenter.GetContactAsync(contactId);
            if (contact.Ok && contact.Value is { } selected)
            {
                screen.SearchText = selected.FullName;
                await LoadContactsAsync(selected.FullName);
                person = _people.FirstOrDefault(item => item.Id == contactId);
            }
        }
        if (person is not null)
            SelectPersonInGrid(person.Id);
        ShowContactSelection = null;
    }

    private void SelectPersonInGrid(Guid personId)
    {
        var grid = screen.Grid;
        _suppressSelection = true;
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.DataBoundItem is not PeopleListItemDto person || person.Id != personId) continue;
            if (row.Cells.Count > 0)
                grid.CurrentCell = row.Cells[0];
            row.Selected = true;
            break;
        }
        _suppressSelection = false;
    }

    private async Task OpenDetailAsync(PeopleListItemDto person)
    {
        if (_presenter is null) return;

        _selectedPerson = person;
        _selectedPersonId = person.Id;
        _selectedContactId = person.ContactId ?? person.Id;
        lblDetailName.Text = person.Name;
        avatarBadge.PersonName = person.Name;
        clientTagPill.Visible = person.Kind == PersonKind.Client;
        if (clientTagPill.Visible)
            clientTagPill.SetStatus("ContactTag", "Client");
        ApplyPreferredDetailWidth();
        ClearDetailContent();

        _detailDeals = [];
        _detailLeads = [];
        _detailParcels = [];
        _selectedContact = null;
        _detailPayments.Clear();
        _expandedPayments.Clear();
        _requestClosedOptions.Clear();

        ContactListItem? contact = null;
        if (person.ContactId is { } contactId)
        {
            var result = await _presenter.GetContactAsync(contactId);
            if (IsDisposed) return;
            if (result.Ok && result.Value is { } loaded)
            {
                contact = loaded;
                _selectedContact = loaded;
            }
            else
            {
                AddDetailMessage(result.Message);
            }
        }
        AddContactDetailsSection(person, contact);

        if (person.Kind == PersonKind.Client)
            await AddMoneyBlocksAsync(person);
        if (IsDisposed) return;

        if (person.ContactId is { } historyContactId &&
            person.Kind is PersonKind.Customer or PersonKind.Client)
            await AddLeadHistoryAsync(historyContactId);
        else if (person.OwnerId is { } ownerId)
            await AddParcelsSectionAsync(ownerId);
        if (IsDisposed) return;

        AddDetailExtensionSections(_selectedContactId.Value);
        BuildDetailActions(person);
        detailScroll.VerticalScroll.Value = 0;
    }

    private bool IsWorkspaceReadOnly =>
        _presenter?.CurrentUser.ReadOnly == true && !_presenter.CurrentUser.IsSystemOperation;

    private void ClearDetailContent()
    {
        foreach (var control in detailBody.Controls.Cast<Control>().ToList())
        {
            detailBody.Controls.Remove(control);
            control.Dispose();
        }
        foreach (var button in detailActions.Controls.Cast<Control>().ToList())
        {
            detailActions.Controls.Remove(button);
            button.Dispose();
        }
        foreach (var section in _paymentSections.Values)
            section.Dispose();
        _paymentSections.Clear();
    }

    private static DetailSection CreateDetailSection(string heading)
    {
        var section = new DetailSection
        {
            Heading = heading,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            Margin = new Padding(8, 8, 8, 8)
        };
        section.Content.AutoSize = true;
        section.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        return section;
    }

    private void AddContactDetailsSection(PeopleListItemDto person, ContactListItem? contact)
    {
        var section = CreateDetailSection("Contact details");
        section.AddRow("Kind", person.Kind.ToString());
        section.AddRow("Phone", Dash(contact?.Phone ?? person.Phone));
        section.AddRow("Email", Dash(contact?.Email ?? person.Email));
        section.AddRow("Assigned agent", Dash(person.AssignedAgentName));
        if (contact is not null)
        {
            section.AddRow("Source", EnumText.Pretty(contact.Source));
            section.AddRow("SMS consent", contact.ConsentSms ? "Yes" : "No");
            section.AddRow("Email consent", contact.ConsentEmail ? "Yes" : "No");
        }
        detailBody.Controls.Add(section);
    }

    private void AddDetailMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        var section = CreateDetailSection("Notice");
        section.AddRow("Details", message);
        detailBody.Controls.Add(section);
    }

    private async Task AddMoneyBlocksAsync(PeopleListItemDto person)
    {
        if (_presenter is null) return;
        var token = ++_dealLoadToken;
        var result = await _presenter.GetDealSummariesAsync(person.Id);
        if (token != _dealLoadToken || IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            AddDetailMessage(result.Message);
            return;
        }

        _detailDeals = result.Value.ToList();
        AddMoneyBlocks(_detailDeals);
    }

    private void AddMoneyBlocks(IReadOnlyList<DealSummaryDto> deals)
    {
        var blocks = ContactDetailPresentation.MoneyBlocks(
            true,
            deals.Select(deal => (
                deal.ParcelLabel,
                deal.Balance,
                deal.NextDueDate,
                deal.Status.ToString())).ToList());
        if (blocks.Count == 0) return;

        var section = new Card
        {
            Title = "Money summary",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            Margin = new Padding(8, 8, 8, 8)
        };
        section.Content.AutoSize = true;
        section.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var flow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.None,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = Padding.Empty
        };
        foreach (var block in blocks)
        {
            var tile = new SummaryTile
            {
                Label = block.Parcel,
                Value = block.Balance,
                Secondary = block.NextDue,
                Margin = new Padding(4)
            };
            tile.Content.AutoSize = true;
            tile.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tile.SetStatus("DealStatus", block.Status);
            flow.Controls.Add(tile);
        }
        section.Content.Controls.Add(flow);
        detailBody.Controls.Add(section);
    }

    private async Task AddLeadHistoryAsync(Guid contactId)
    {
        if (_presenter is null) return;
        var result = await _presenter.ListByContactAsync(contactId);
        if (IsDisposed) return;
        if (result.Ok && result.Value is not null)
            _detailLeads = result.Value.ToList();

        if (_presenter.CanAddOrSwitchLeads && !IsWorkspaceReadOnly)
        {
            foreach (var lead in _detailLeads.Where(item =>
                         item.Stage is not LeadStage.Closed and not LeadStage.Lost))
            {
                var moves = await _presenter.GetAllowedMovesAsync(lead.LeadId);
                _requestClosedOptions[lead.LeadId] = moves.Ok && moves.Value is not null
                    ? moves.Value.FirstOrDefault(move => move.OpensClosedRequest)
                    : null;
            }
        }
        if (IsDisposed) return;
        AddLeadHistorySection(result.Ok && result.Value is not null ? null : result.Message);
    }

    private void AddLeadHistorySection(string? message)
    {
        var section = CreateDetailSection("Lead history");
        if (message is not null)
        {
            section.AddRow("Details", message);
        }
        else if (_detailLeads.Count == 0)
        {
            section.AddRow("Leads", "No leads yet.");
        }
        else
        {
            foreach (var lead in _detailLeads)
            {
                section.AddRow(
                    lead.ParcelLabel,
                    $"Stage: {lead.StageName}{Environment.NewLine}Agent: {lead.AgentName}");
            }
        }
        detailBody.Controls.Add(section);
    }

    private async Task AddParcelsSectionAsync(Guid? ownerId)
    {
        if (_presenter is null || ownerId is null) return;
        var result = await _presenter.ListParcelsAsync();
        if (IsDisposed) return;

        if (result.Ok && result.Value is not null)
            _detailParcels = result.Value.Where(parcel => parcel.OwnerId == ownerId).ToList();
        AddParcelsSection(result.Ok && result.Value is not null ? null : result.Message);
    }

    private void AddParcelsSection(string? message)
    {
        var section = CreateDetailSection("Parcels");
        if (message is not null)
        {
            section.AddRow("Details", message);
        }
        else if (_detailParcels.Count == 0)
        {
            section.AddRow("Parcels", "No parcels yet.");
        }
        else
        {
            foreach (var parcel in _detailParcels)
                section.AddRow(parcel.Label, EnumText.Pretty(parcel.Status));
        }
        detailBody.Controls.Add(section);
    }

    private async Task EditContactAsync(ContactListItem contact)
    {
        if (_presenter is null) return;
        using var dialog = new ContactDialog(contact)
        {
            UpdateHandler = _presenter.UpdateContactAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        _selectedPersonId = contact.Id;
        screen.SearchText = string.Empty;
        screen.StopSearch();
        await LoadContactsAsync();
        var updatedPerson = _people.FirstOrDefault(person => person.Id == contact.Id);
        if (updatedPerson is not null)
            await OpenDetailAsync(updatedPerson);
    }

    private async Task ArchiveContactAsync(Guid contactId)
    {
        if (_presenter is null) return;
        if (MessageBox.Show(
                FindForm(),
                "Archive this contact?",
                "Archive contact",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var result = await _presenter.ArchiveContactAsync(contactId);
        ShowStatus(result.Message, !result.Ok);
        if (!result.Ok) return;
        CloseDetail();
        await LoadContactsAsync(screen.SearchText);
    }

    private async Task OpenDealDocumentsAsync(DealSummaryDto deal)
    {
        var presenter = _presenter;
        if (presenter is null)
            return;

        using var dialog = DocumentsDialogFactory?.Invoke() ?? new DocumentsDialog();
        dialog.Target = DocumentTargetKind.Deal;
        dialog.LoadHandler = () => presenter.ListDocumentsForDealAsync(deal.DealId);
        dialog.AddHandler = (type, fileName, bytes) =>
            presenter.AddDocumentForDealAsync(new AddDealDocumentRequest(deal.DealId, type, fileName, bytes));
        dialog.OpenHandler = presenter.OpenDocumentAsync;
        dialog.RemoveHandler = presenter.RemoveDocumentAsync;
        var canAttach = presenter.CanAttachDealDocuments && !IsWorkspaceReadOnly;
        dialog.SetAccess(
            canAttach,
            IsWorkspaceReadOnly ? TenantAccessPolicy.ReadOnlyWorkspaceMessage : presenter.DealDocumentAddUnavailableReason,
            presenter.IsAdmin);
        await dialog.LoadAsync();
        if (!IsDisposed)
            dialog.ShowDialog(FindForm());
    }

    private async Task RecordPaymentAsync(DealSummaryDto summary)
    {
        if (_presenter is null) return;
        var dealItem = new DealListItem(
            summary.DealId, Guid.Empty, "", summary.ParcelLabel, LeadStage.Closed, true,
            summary.NetPrice, 0, 0, 0, 0, summary.Balance, summary.Status,
            !summary.IsPendingConfirmation, true, DateTime.UtcNow,
            summary.DealType == DealType.Lease ? ParcelStatus.Leased : ParcelStatus.Sold,
            true, false);
        using var dialog = new RecordPaymentDialog
        {
            Deal = dealItem,
            PrefillAmount = summary.OverdueAmount > 0
                ? summary.OverdueAmount
                : summary.NextDueAmount,
            SaveHandler = _presenter.RecordPaymentAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        ShowStatus("Payment recorded.", false);
        await RefreshSelectedDealSectionAsync();
        await RefreshListAsync();
        await _presenter.RefreshDealStatusesAsync();
    }

    private async Task ConfirmDealAsync(DealSummaryDto summary)
    {
        if (_presenter is null) return;
        using var dialog = new ConfirmClosedDialog();
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        var result = await _presenter.ConfirmClosedAsync(summary.DealId, dialog.SelectedStatus);
        ShowStatus(result.Ok ? result.Message : result.Message, !result.Ok);
        await RefreshSelectedDealSectionAsync();
        await RefreshListAsync();
        await _presenter.RefreshDealStatusesAsync();
    }

    private async Task ReturnDealRequestAsync(DealSummaryDto summary)
    {
        if (_presenter is null) return;
        if (MessageBox.Show(FindForm(), "Return this pending Closed request?",
                "Return request", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        var result = await _presenter.ReturnRequestAsync(summary.DealId);
        ShowStatus(result.Message, true);
        await RefreshSelectedDealSectionAsync();
        await RefreshListAsync();
    }

    private async Task TerminateDealAsync(DealSummaryDto summary, bool defaulted)
    {
        if (_presenter is null) return;
        var summaryResult = await _presenter.GetTerminationSummaryAsync(summary.DealId);
        if (!summaryResult.Ok || summaryResult.Value is null)
        {
            ShowStatus(summaryResult.Message, true);
            return;
        }
        using var dialog = new TerminateDealDialog(defaulted, summaryResult.Value);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } result)
            return;
        var save = defaulted
            ? await _presenter.DefaultDealAsync(summary.DealId, result.Reason, result.MoneyOutcome, result.RefundedAmount)
            : await _presenter.CancelDealAsync(summary.DealId, result.Reason, result.MoneyOutcome, result.RefundedAmount);
        ShowStatus(save.Message, !save.Ok);
        await RefreshSelectedDealSectionAsync();
        await RefreshListAsync();
    }

    private async Task ConfirmPaymentAsync(DealPaymentDto payment)
    {
        if (_presenter is null) return;
        var result = await _presenter.ConfirmPaymentAsync(payment.Id);
        ShowStatus(result.Message, !result.Ok);
        await RefreshSelectedDealSectionAsync();
        await RefreshListAsync();
        await _presenter.RefreshDealStatusesAsync();
    }

    private async Task ReturnPaymentAsync(DealPaymentDto payment)
    {
        if (_presenter is null) return;
        using var dialog = new ReturnPaymentDialog
        {
            SaveHandler = async note => await _presenter.ReturnPaymentAsync(payment.Id, note)
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        var result = dialog.Result;
        if (result is not { } returnResult) return;
        ShowStatus(returnResult.Message, false);
        await RefreshSelectedDealSectionAsync();
        await RefreshListAsync();
    }

    private async Task RefreshSelectedDealSectionAsync()
    {
        if (_selectedPerson is null) return;
        await OpenDetailAsync(_selectedPerson);
    }

    private async Task RefreshListAsync()
    {
        if (_presenter is null) return;
        await LoadContactsAsync(screen.SearchText);
    }

    private void BuildDetailActions(PeopleListItemDto person)
    {
        ClearDetailActions();
        if (_presenter is null) return;

        var hasAddLead = person.Kind is PersonKind.Customer or PersonKind.Client;

        if (_selectedContact is { } contact)
        {
            AddAction(
                "edit-contact", "Edit contact",
                () => EditContactAsync(contact),
                true,
                null,
                true,
                !hasAddLead,
                _presenter.CanEditContacts);
            AddAction(
                "archive", "Archive contact",
                () => ArchiveContactAsync(contact.Id),
                true,
                null,
                true,
                roleAllowed: _presenter.IsAdmin);
        }

        if (hasAddLead)
        {
            AddAction(
                "add-lead", "Add lead",
                () => AddLeadAsync(person),
                true,
                null,
                true,
                true,
                _presenter.CanCapture);
        }

        foreach (var lead in _detailLeads)
        {
            AddAction(
                "lead-map", $"Show on map — {lead.ParcelLabel}",
                () => { ShowParcelOnMap?.Invoke(lead.ParcelId); return Task.CompletedTask; },
                ShowParcelOnMap is not null,
                "The map is unavailable in this workspace.",
                false);

            if (lead.Stage is LeadStage.Closed or LeadStage.Lost) continue;
            AddAction(
                "switch-lot", $"Switch lot — {lead.ParcelLabel}",
                () => SwitchLotAsync(person, lead),
                true,
                null,
                true,
                roleAllowed: _presenter.CanCapture);

            _requestClosedOptions.TryGetValue(lead.LeadId, out var option);
            AddAction(
                "request-closed", $"Request Closed — {lead.ParcelLabel}",
                () => RequestClosedAsync(lead.LeadId),
                option?.Allowed == true,
                option?.Reason ?? "Closed request options are unavailable.",
                true,
                roleAllowed: _presenter.CanCapture);
        }

        foreach (var deal in _detailDeals)
        {
            AddAction(
                "deal-map", $"Show on map — {deal.ParcelLabel}",
                () => { ShowParcelOnMap?.Invoke(deal.ParcelId); return Task.CompletedTask; },
                ShowParcelOnMap is not null,
                "The map is unavailable in this workspace.",
                false);
            AddAction(
                "payments", _expandedPayments.Contains(deal.DealId)
                    ? $"Hide payments — {deal.ParcelLabel}"
                    : $"Payments — {deal.ParcelLabel}",
                () => TogglePaymentsAsync(deal),
                true,
                null,
                false);

            var dealActive = !deal.IsPendingConfirmation &&
                             deal.Status is DealStatus.Current or DealStatus.Overdue;
            if (dealActive)
            {
                AddAction(
                    "record-payment", $"Record payment — {deal.ParcelLabel}",
                    () => RecordPaymentAsync(deal),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.CanCapture);
                AddAction(
                    "cancel-deal", $"Cancel deal — {deal.ParcelLabel}",
                    () => TerminateDealAsync(deal, false),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.IsAdmin);
                AddAction(
                    "default-deal", $"Default deal — {deal.ParcelLabel}",
                    () => TerminateDealAsync(deal, true),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.IsAdmin);
            }

            if (deal.IsPendingConfirmation)
            {
                AddAction(
                    "confirm-request", $"Confirm Closed — {deal.ParcelLabel}",
                    () => ConfirmDealAsync(deal),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.IsAdmin);
                AddAction(
                    "return-request", $"Return request — {deal.ParcelLabel}",
                    () => ReturnDealRequestAsync(deal),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.IsAdmin);
                AddAction(
                    "cancel-request", $"Cancel request — {deal.ParcelLabel}",
                    () => ReturnDealRequestAsync(deal),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.IsAgent);
            }

            AddAction(
                "deal-documents", $"Documents — {deal.ParcelLabel}",
                () => OpenDealDocumentsAsync(deal),
                true,
                null,
                false,
                roleAllowed: _presenter.CanShowDealDocuments);

            if (!_expandedPayments.Contains(deal.DealId) ||
                !_detailPayments.TryGetValue(deal.DealId, out var payments)) continue;
            foreach (var payment in payments.Where(item => item.Status == PaymentStatus.AwaitingAdmin))
            {
                AddAction(
                    "confirm-payment", $"Confirm payment — {payment.ReceiptNo}",
                    () => ConfirmPaymentAsync(payment),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.IsAdmin);
                AddAction(
                    "return-payment", $"Return payment — {payment.ReceiptNo}",
                    () => ReturnPaymentAsync(payment),
                    true,
                    null,
                    true,
                    roleAllowed: _presenter.IsAdmin);
            }
        }

        foreach (var parcel in _detailParcels)
        {
            AddAction(
                "parcel-map", $"Show on map — {parcel.Label}",
                () => { ShowParcelOnMap?.Invoke(parcel.Id); return Task.CompletedTask; },
                ShowParcelOnMap is not null,
                "The map is unavailable in this workspace.",
                false);
        }

        AddDetailExtensionActions(_selectedContactId ?? Guid.Empty);
    }

    private void ClearDetailActions()
    {
        foreach (var control in detailActions.Controls.Cast<Control>().ToList())
        {
            detailActions.Controls.Remove(control);
            control.Dispose();
        }
    }

    private void AddAction(
        string key,
        string text,
        Func<Task> click,
        bool allowed,
        string? deniedReason,
        bool mutation,
        bool isMain = false,
        bool roleAllowed = true)
    {
        var visibility = ContactDetailPresentation.ActionVisibility(
            roleAllowed, allowed, deniedReason, IsWorkspaceReadOnly, mutation);
        if (!visibility.Visible) return;

        var kind = ContactDetailPresentation.KindFor(key, isMain);
        var button = new StyledButton
        {
            Text = text,
            Primary = kind == ButtonKind.Primary,
            Margin = new Padding(4, 0, 4, 4)
        };
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(button, true, visibility.Enabled, visibility.Reason, kind == ButtonKind.Primary)],
            actionToolTip);
        if (kind == ButtonKind.Danger && visibility.Enabled)
        {
            button.BackColor = Theme.Negative;
            button.ForeColor = Theme.OnDark;
            button.FlatAppearance.BorderColor = Theme.Negative;
            button.FlatAppearance.MouseOverBackColor = Theme.Danger;
            button.FlatAppearance.MouseDownBackColor = Theme.Danger;
        }
        button.Click += (_, _) =>
        {
            if (!button.Enabled) return;
            AsyncUiEvent.Run(this, click, "Could not complete the contact action. Try again.");
        };
        detailActions.Controls.Add(button);
    }

    private void AddDetailExtensionSections(Guid selectedId)
    {
        if (_presenter is null) return;
        foreach (var item in ScreenExtensions.Resolve(
                     SlotKeys.ContactDetailSections, _presenter.CurrentUser, _presenter.Features))
        {
            if (item.Factory() is not SectionContribution section || section.Build is null) continue;
            var control = section.Build(selectedId);
            if (control is null) continue;

            var muted = item.Visibility == ModuleVisibility.Muted;
            var reason = string.IsNullOrWhiteSpace(item.Reason)
                ? "Not available for this workspace."
                : item.Reason;
            var host = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Top,
                Margin = new Padding(8, 4, 8, 8),
                RowCount = muted ? 2 : 1,
                Tag = DetailExtensionTag,
                BackColor = Theme.Surface
            };
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (var row = 0; row < host.RowCount; row++)
                host.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var controlRow = 0;
            if (muted)
            {
                host.Controls.Add(new Label
                {
                    Text = reason,
                    AutoSize = true,
                    ForeColor = Theme.DisabledText,
                    Margin = new Padding(4, 4, 4, 0)
                }, 0, 0);
                MuteContribution(control, reason);
                controlRow = 1;
            }
            control.Dock = DockStyle.Fill;
            host.Controls.Add(control, 0, controlRow);
            actionToolTip.SetToolTip(host, muted ? reason : null);
            detailBody.Controls.Add(host);
        }
    }

    private void RemoveDetailExtensionSections()
    {
        foreach (var host in detailBody.Controls.Cast<Control>()
                     .Where(item => item.Tag as string == DetailExtensionTag).ToList())
        {
            detailBody.Controls.Remove(host);
            host.Dispose();
        }
    }

    private void MuteContribution(Control control, string reason)
    {
        control.Enabled = false;
        foreach (var item in new[] { control }.Concat(Descendants(control)))
        {
            item.ForeColor = Theme.DisabledText;
            if (item is Panel or TableLayoutPanel or FlowLayoutPanel or Button)
                item.BackColor = Theme.DisabledBack;
            actionToolTip.SetToolTip(item, reason);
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

    private void AddDetailExtensionActions(Guid selectedId)
    {
        if (_presenter is null) return;
        foreach (var item in ScreenExtensions.Resolve(
                     SlotKeys.ContactDetailActions, _presenter.CurrentUser, _presenter.Features))
        {
            if (item.Factory() is not ActionContribution contribution || contribution.Click is null) continue;
            var allowed = item.Visibility == ModuleVisibility.Visible;
            AddAction(
                "extension-action", contribution.Text,
                () => { contribution.Click(); return Task.CompletedTask; },
                allowed,
                item.Reason ?? "Not available for this workspace.",
                false,
                contribution.Kind == ButtonKind.Primary);
        }
        _ = selectedId;
    }

    private async Task TogglePaymentsAsync(DealSummaryDto deal)
    {
        if (_presenter is null || IsDisposed) return;
        if (!_expandedPayments.Add(deal.DealId))
        {
            _expandedPayments.Remove(deal.DealId);
        }
        else if (!_detailPayments.ContainsKey(deal.DealId))
        {
            var result = await _presenter.GetPaymentsAsync(deal.DealId);
            if (IsDisposed) return;
            _detailPayments[deal.DealId] = result.Ok && result.Value is not null
                ? result.Value
                : Array.Empty<DealPaymentDto>();
            if (!result.Ok) ShowStatus(result.Message, true);
        }
        RebuildPaymentSections();
        if (_selectedPerson is not null)
            BuildDetailActions(_selectedPerson);
    }

    private void RebuildPaymentSections()
    {
        RemoveDetailExtensionSections();
        foreach (var section in _paymentSections.Values)
        {
            section.Parent?.Controls.Remove(section);
            section.Dispose();
        }
        _paymentSections.Clear();
        foreach (var deal in _detailDeals.Where(item => _expandedPayments.Contains(item.DealId)))
        {
            if (!_detailPayments.TryGetValue(deal.DealId, out var payments)) continue;
            var section = CreateDetailSection($"Payments — {deal.ParcelLabel}");
            section.Margin = new Padding(8, 4, 8, 8);
            if (payments.Count == 0)
                section.AddRow("Payments", "No payments yet.");
            foreach (var payment in payments)
            {
                var note = string.IsNullOrWhiteSpace(payment.ReviewNote) ? "" : $" — {payment.ReviewNote}";
                section.AddRow(
                    payment.PaidAtUtc.ToLocalTime().ToString("dd MMM yyyy"),
                    $"{Peso(payment.Amount)} — {EnumText.Pretty(payment.Method)} — " +
                    $"Receipt {payment.ReceiptNo}{note}");
            }
            detailBody.Controls.Add(section);
            _paymentSections[deal.DealId] = section;
        }
        AddDetailExtensionSections(_selectedContactId ?? Guid.Empty);
    }

    private async Task RequestClosedAsync(Guid leadId)
    {
        if (_presenter is null) return;
        var candidates = await _presenter.GetDealCandidatesAsync();
        if (!candidates.Ok || candidates.Value is null)
        {
            ShowStatus(candidates.Message, true);
            return;
        }
        var candidate = candidates.Value.FirstOrDefault(item => item.LeadId == leadId);
        if (candidate is null)
        {
            ShowStatus("This lead is not eligible for a Closed request.", true);
            return;
        }
        using var dialog = new CreateDealDialog
        {
            Candidates = [candidate],
            SaveHandler = _presenter.RequestClosedAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        ShowStatus("Closed request submitted.", false);
        await RefreshSelectedDealSectionAsync();
        await RefreshListAsync();
    }

    private async Task AddLeadAsync(PeopleListItemDto person)
    {
        if (_presenter is null) return;
        var parcels = await _presenter.ListParcelsAsync();
        if (!parcels.Ok || parcels.Value is null)
        {
            ShowStatus(parcels.Message, true);
            return;
        }
        using var dialog = new AddLeadDialog();
        dialog.SetParcels(parcels.Value);
        if (_presenter.IsAdmin && person.AssignedAgentName is null)
        {
            var staff = await _presenter.ListStaffAsync();
            if (!staff.Ok || staff.Value is null)
            {
                ShowStatus(staff.Message, true);
                return;
            }
            dialog.ShowAgentPicker = true;
            dialog.SetAgents(staff.Value);
        }
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.SelectedParcel is not { } parcel)
            return;
        var result = await _presenter.AddLeadAsync(person.Id, parcel.Id, dialog.Note, dialog.SelectedAgentId);
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }
        ShowStatus(result.Message, false);
        await OpenDetailAsync(person);
    }

    private async Task SwitchLotAsync(PeopleListItemDto person, ContactLeadCardDto lead)
    {
        if (_presenter is null) return;
        var parcels = await _presenter.ListParcelsAsync();
        if (!parcels.Ok || parcels.Value is null)
        {
            ShowStatus(parcels.Message, true);
            return;
        }
        using var dialog = new SwitchLotDialog(lead.ParcelId, lead.ParcelLabel);
        dialog.SetParcels(parcels.Value);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.SelectedParcel is not { } parcel)
            return;
        var result = await _presenter.SwitchLotAsync(lead.LeadId, parcel.Id, dialog.Reason);
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }
        ShowStatus(result.Message, false);
        await LoadContactsAsync(screen.SearchText);
        await OpenDetailAsync(person);
    }

    private void CloseDetail()
    {
        _detailOpen = false;
        detailPanel.Visible = false;
        root.ColumnStyles[1].Width = 0;
        _selectedPersonId = null;
        _selectedContactId = null;
        _selectedPerson = null;
        _selectedContact = null;
        _detailDeals = [];
        _detailLeads = [];
        _detailParcels = [];
        _detailPayments.Clear();
        _expandedPayments.Clear();
        _requestClosedOptions.Clear();
        clientTagPill.Visible = false;
        ClearDetailContent();
    }

    private void ApplyPreferredDetailWidth() => ApplyDetailState(true);

    private void ApplyDetailState(bool open)
    {
        var minimumDetail = LogicalToDeviceUnits(ContactsDetailPresentation.MinimumDetailLogicalWidth);
        var minimumList = LogicalToDeviceUnits(ContactsDetailPresentation.MinimumListLogicalWidth);
        var width = open
            ? ContactsDetailPresentation.ClampWidth(
                root.ClientSize.Width, minimumDetail, minimumList, _preferredDetailWidth)
            : 0;
        _detailOpen = width > 0;
        root.ColumnStyles[1].Width = width;
        detailPanel.Visible = _detailOpen;
    }

    private static readonly string DetailWidthPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WayPlot",
        ContactsDetailPresentation.SettingsFileName);

    private void LoadDetailWidth()
    {
        _settingsLoaded = true;
        try
        {
            if (File.Exists(DetailWidthPath)
                && int.TryParse(File.ReadAllText(DetailWidthPath), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out var width)
                && width >= LogicalToDeviceUnits(ContactsDetailPresentation.MinimumDetailLogicalWidth))
                _preferredDetailWidth = width;
        }
        catch
        {
            // The default panel width remains usable if settings cannot be read.
        }
    }

    private void SaveDetailWidth()
    {
        if (!_settingsLoaded || !_detailOpen || IsDisposed) return;
        var width = (int)root.ColumnStyles[1].Width;
        if (width < LogicalToDeviceUnits(ContactsDetailPresentation.MinimumDetailLogicalWidth)) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DetailWidthPath)!);
            File.WriteAllText(DetailWidthPath, width.ToString(CultureInfo.InvariantCulture));
        }
        catch
        {
            // Width persistence is best-effort.
        }
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        screen.SubtitleLabel.Text = text;
        screen.SubtitleLabel.ForeColor = isError
            ? Theme.ErrorText
            : Theme.TextMuted;
        if (isError && _loadInProgress)
            screen.SetError(text);
        statusTimer.Stop();
        statusTimer.Start();
    }

    private void RestoreStatus()
    {
        statusTimer.Stop();
        screen.SubtitleLabel.Text = _normalStatus;
        screen.SubtitleLabel.ForeColor = Theme.TextMuted;
    }

    private static string Dash(string? text) =>
        string.IsNullOrWhiteSpace(text) ? "—" : text;

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N0", CultureInfo.InvariantCulture);
}
