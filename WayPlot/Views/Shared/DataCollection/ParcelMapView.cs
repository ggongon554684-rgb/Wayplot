using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Master;
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.Support;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Maps;
using WayPlot.Views.Admin.DataCollection;
using WayPlot.Views.Shared.Common;
using WayPlot.Views.Shared.MainTransaction;
using WayPlot.Views.Staff.DataCollection;
using WayPlot.Views.Staff.MainTransaction;

namespace WayPlot.Views.Shared.DataCollection;

/// <summary>The Parcel map tab: the map on the left, the parcel inspector on the right. Layout is in ParcelMapView.Designer.cs.
/// The fact rows in the inspector are created in code (BuildFacts) because they are a fixed list of captions.</summary>
public partial class ParcelMapView : UserControl, IParcelMapView, IScreenView
{
    private const string ParcelDetailExtensionTag = "parcel-detail-section-extension";
    private const int NativeDetailRows = 7;

    private static readonly string[] FactCaptions =
    [
        "Price", "Per sqm", "Area", "Zoning", "Reservation",
        "Owner", "Owner phone", "Owner email", "Listing agreement",
        "Tax declaration", "Title no.", "Utilities", "Road access"
    ];

    private readonly List<Label> _factValues = [];
    private readonly List<ParcelPhotoThumbnailDto> _parcelPhotos = [];
    private readonly List<Control> _extensionToolbarControls = [];
    private readonly List<Control> _extensionSectionControls = [];
    private IParcelMapControl _map = null!;
    private ParcelMapPresenter? _presenter;
    private ParcelDto? _currentParcel;
    private Guid? _currentParcelId;
    private readonly ToolTip _actionToolTip = new();
    private readonly ToolTip _photoToolTip = new();
    private readonly ToolTip _documentToolTip = new();
    private CancellationTokenSource? _photoLoadCancellation;
    private Guid? _selectedPhotoId;
    private bool _photoOperationInProgress;
    private bool _addPhotoActionVisible;
    private bool _removePhotoActionVisible;
    private bool _documentActionVisible;
    private int _preferredInspectorWidth = 356;
    private bool _settingsLoaded;
    private bool _settingsWarningShown;
    private string _mapMode = "none";
    private int _modeVertexCount;
    private bool _savingGeometry;
    private Guid? _pendingParcelId;
    private Guid? _pendingLeadId;
    private bool _applyingSplitterLayout;
    private string? _archiveNote;
    private bool _promosInPlan = true;
    private readonly DataGridView _archivedGrid = new();
    private readonly Label _archivedEmpty = new();
    private readonly StyledButton _mapTab = new();
    private readonly StyledButton _archivedTab = new();
    private readonly Label _lblBranch = new();
    private readonly ComboBox _cboBranch = new();
    private bool _suppressBranchFilter;
    private Panel _archivedBody = null!;

    private sealed record BranchChoice(Guid? Id, string Label)
    {
        public override string ToString() => Label;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid? PendingParcelId
    {
        get => _pendingParcelId;
        set
        {
            _pendingParcelId = value;
            if (IsHandleCreated && value is { } id && _presenter is not null)
                _ = SelectPendingParcelAsync(id);
        }
    }

    /// <summary>
    /// Set by the shell when another screen hands off one lead (the dashboard's tables do this).
    /// The file opens once the screen has loaded its presenter.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid? PendingLeadId
    {
        get => _pendingLeadId;
        set
        {
            _pendingLeadId = value;
            if (IsHandleCreated && value is { } id && _presenter is not null)
                _ = OpenLeadFileAsync(id);
        }
    }

    public string Title => "Parcel map";

    /// <summary>
    /// The map and the archived lots are two tabs of this screen. A sold and fully paid lot leaves
    /// the map, so this is where it stays readable without plotting it again.
    /// </summary>
    private void BuildLotsTabs()
    {
        Controls.Remove(layoutMain);

        var strip = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.Canvas,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 0, Theme.SpaceSm)
        };
        ConfigureTabButton(_mapTab, "Map", () => ShowLotsTab(false));
        ConfigureTabButton(_archivedTab, "Archived lots", () => ShowLotsTab(true));
        strip.Controls.Add(_mapTab);
        strip.Controls.Add(_archivedTab);

        _lblBranch.Name = "lblBranchFilter";
        _lblBranch.Text = "Branch";
        _lblBranch.AutoSize = true;
        _lblBranch.Font = Theme.Small;
        _lblBranch.ForeColor = Theme.TextMuted;
        _lblBranch.UseMnemonic = false;
        _lblBranch.Margin = new Padding(Theme.SpaceLg, 7, Theme.SpaceXs, 0);
        _lblBranch.Visible = false;

        _cboBranch.Name = "cboBranchFilter";
        _cboBranch.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboBranch.Width = LogicalToDeviceUnits(190);
        _cboBranch.Font = Theme.Body;
        _cboBranch.Margin = new Padding(0, 2, 0, 0);
        _cboBranch.Visible = false;
        _cboBranch.AccessibleName = "Filter parcels by branch";
        _cboBranch.SelectedIndexChanged += (_, _) => OnBranchFilterChanged();

        strip.Controls.Add(_lblBranch);
        strip.Controls.Add(_cboBranch);

        var card = new Card
        {
            Title = "Archived lots",
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BackColor = Theme.Surface
        };
        var hint = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = "Lots that are sold and fully paid leave the map and stay here with their transaction.",
            UseMnemonic = false,
            Padding = new Padding(Theme.SpaceMd, Theme.SpaceSm, Theme.SpaceMd, Theme.SpaceSm)
        };

        _archivedGrid.Name = "gridArchivedLots";
        _archivedGrid.Dock = DockStyle.Fill;
        _archivedGrid.ReadOnly = true;
        _archivedGrid.AllowUserToAddRows = false;
        _archivedGrid.AllowUserToDeleteRows = false;
        _archivedGrid.AllowUserToResizeRows = false;
        _archivedGrid.MultiSelect = false;
        _archivedGrid.RowHeadersVisible = false;
        _archivedGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _archivedGrid.AutoGenerateColumns = false;
        _archivedGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        AddArchivedColumn("Lot", 150);
        AddArchivedColumn("Owner", 180);
        AddArchivedColumn("Area", 90);
        AddArchivedColumn("Price", 110);
        AddArchivedColumn("Title no.", 100);
        AddArchivedColumn("Last updated", 110);
        Theme.StyleGrid(_archivedGrid);

        _archivedEmpty.Name = "lblArchivedEmpty";
        _archivedEmpty.Dock = DockStyle.Fill;
        _archivedEmpty.Font = Theme.Body;
        _archivedEmpty.ForeColor = Theme.TextMuted;
        _archivedEmpty.Text = "No archived lots yet.";
        _archivedEmpty.TextAlign = ContentAlignment.MiddleCenter;

        card.Content.Controls.Add(_archivedGrid);
        card.Content.Controls.Add(_archivedEmpty);
        card.Content.Controls.Add(hint);

        _archivedBody = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Canvas,
            Margin = Padding.Empty,
            Visible = false
        };
        _archivedBody.Controls.Add(card);

        var content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Canvas, Margin = Padding.Empty };
        content.Controls.Add(layoutMain);
        content.Controls.Add(_archivedBody);

        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Canvas,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        host.Controls.Add(strip, 0, 0);
        host.Controls.Add(content, 0, 1);

        Controls.Add(host);
        StyleTab(_mapTab, true);
        StyleTab(_archivedTab, false);
    }

    private void ConfigureTabButton(StyledButton button, string text, Action onClick)
    {
        button.Text = text;
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(0, LogicalToDeviceUnits(Theme.ControlHeight));
        button.Padding = new Padding(Theme.SpaceMd, 0, Theme.SpaceMd, 0);
        button.Margin = new Padding(0, 0, Theme.SpaceSm, 0);
        button.Click += (_, _) => onClick();
    }

    private void AddArchivedColumn(string header, int weight)
    {
        _archivedGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            Name = header,
            ReadOnly = true,
            FillWeight = weight,
            SortMode = DataGridViewColumnSortMode.Automatic
        });
    }

    private static void StyleTab(StyledButton button, bool active) =>
        button.Kind = active ? ButtonKind.Primary : ButtonKind.Secondary;

    private void ShowLotsTab(bool archived)
    {
        layoutMain.Visible = !archived;
        _archivedBody.Visible = archived;
        StyleTab(_mapTab, !archived);
        StyleTab(_archivedTab, archived);
    }

    public void ShowArchivedLots(IReadOnlyList<ParcelDto> lots)
    {
        if (IsDisposed) return;

        _archivedGrid.Rows.Clear();
        foreach (var lot in lots)
        {
            _archivedGrid.Rows.Add(
                lot.Label,
                lot.OwnerName,
                lot.AreaSqm.ToString("N0", CultureInfo.InvariantCulture) + " sqm",
                Peso(lot.Price),
                string.IsNullOrWhiteSpace(lot.TitleNo) ? "—" : lot.TitleNo,
                lot.UpdatedAtUtc == default
                    ? "—"
                    : lot.UpdatedAtUtc.ToLocalTime().ToString("dd MMM yyyy"));
        }

        var any = lots.Count > 0;
        _archivedGrid.Visible = any;
        _archivedEmpty.Visible = !any;
        _archivedTab.Text = any ? $"Archived lots ({lots.Count})" : "Archived lots";
    }

    public ParcelMapView()
    {
        InitializeComponent();
        _map = mapControl;
        BuildLotsTabs();
        BuildFacts();
        ApplyTheme();
        ApplySplitBounds(moveSplitter: false);
        layoutMain.Panel2Collapsed = true;

        transientStatusTimer.Tick += (_, _) => ClearTransientStatus();
        listLeads.Resize += (_, _) => FitLeadColumns();
        // All painting happens in DrawSubItem. A DrawItem background fill is raised spuriously
        // by the native list view on hover and wipes out the already painted row text.
        listLeads.DrawSubItem += DrawLeadSubItem;
        listLeads.ItemActivate += (_, _) => AsyncUiEvent.Run(this, OpenLeadFileAsync, "Could not open the lead. Try again.");
        btnAttachLead.Click += (_, _) => AttachLead();
        btnNewParcel.Click += (_, _) => StartDraw();
        btnUndo.Click += (_, _) => _map.UndoVertex();
        btnFinish.Click += (_, _) => _map.FinishMode();
        btnCancel.Click += (_, _) => _map.CancelMode();
        btnEditDetails.Click += (_, _) => AsyncUiEvent.Run(this, EditDetailsAsync, "Could not edit parcel details. Try again.");
        btnEditOwner.Click += (_, _) => AsyncUiEvent.Run(this, EditOwnerAsync, "Could not edit the owner. Try again.");
        btnArchiveOwner.Click += (_, _) => AsyncUiEvent.Run(this, ArchiveOwnerAsync, "Could not archive the owner. Try again.");
        btnEditShape.Click += (_, _) => StartShapeEdit();
        btnChangePrice.Click += (_, _) => AsyncUiEvent.Run(this, ChangePriceAsync, "Could not change parcel price. Try again.");
        btnReassign.Click += (_, _) => AsyncUiEvent.Run(this, ReassignAsync, "Could not reassign the parcel. Try again.");
        btnArchive.Click += (_, _) => AsyncUiEvent.Run(this, ArchiveAsync, "Could not archive the parcel. Try again.");
        btnAddPhotos.Click += (_, _) => AsyncUiEvent.Run(this, AddPhotosAsync, "Could not add parcel photos. Try again.");
        btnRemovePhoto.Click += (_, _) => AsyncUiEvent.Run(this, RemovePhotoAsync, "Could not remove the photo. Try again.");
        btnDocuments.Click += (_, _) => AsyncUiEvent.Run(this, OpenParcelDocumentsAsync, "Could not load parcel documents. Try again.");
        btnClosePanel.Click += (_, _) => AsyncUiEvent.Run(this, async () =>
        {
            if (_presenter is not null)
                await _presenter.SelectAsync(null);
        }, "Could not close the parcel panel. Try again.");
        _map.ParcelClicked += (_, args) => AsyncUiEvent.Run(this, async () =>
        {
            if (_presenter is not null)
                await _presenter.SelectAsync(args.ParcelId);
        }, "Could not select the parcel. Try again.");
        _map.MapBackgroundClicked += (_, _) => AsyncUiEvent.Run(this, async () =>
        {
            if (_presenter is not null)
                await _presenter.SelectAsync(null);
        }, "Could not clear the parcel selection. Try again.");
        _map.DrawComplete += (_, args) => AsyncUiEvent.Run(this, () => HandleDrawCompleteAsync(args), "Could not save the parcel boundary. Try again.");
        _map.GeometryEditComplete += (_, args) => AsyncUiEvent.Run(this, () => HandleGeometryEditCompleteAsync(args), "Could not save the parcel boundary. Try again.");
        _map.ModeStateChanged += (_, args) =>
        {
            _mapMode = args.Mode;
            _modeVertexCount = args.VertexCount;
            UpdateMapActions();
        };
        _map.ModeCancelled += (_, _) =>
        {
            _mapMode = "none";
            _modeVertexCount = 0;
            UpdateMapActions();
        };
        layoutMain.SplitterMoved += (_, _) => SaveInspectorWidth();
        layoutMain.Resize += (_, _) => ApplySplitBounds(moveSplitter: true);
        DpiChangedAfterParent += (_, _) => ApplySplitBounds(moveSplitter: true);
        btnRetryMap.Click += (_, _) => RetryParcelLoad();

        ClearParcel();
    }

    /// <summary>Set by the code that creates the screen (see Program.cs). The Designer never saves it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ParcelMapPresenter? Presenter
    {
        set
        {
            _presenter = value;
            ApplyExtensionSlots();
            UpdateBranchFilterVisibility();
            UpdateAttachAction();
            UpdateParcelActions();
            UpdatePhotoActions();
            UpdateDocumentActions();
            UpdateMapActions();
        }
    }

    private void UpdateBranchFilterVisibility()
    {
        var show = _presenter is { IsAdmin: true, HasBranching: true };
        _lblBranch.Visible = show;
        _cboBranch.Visible = show;
    }

    private async Task LoadBranchesAsync()
    {
        if (_presenter is not { IsAdmin: true, HasBranching: true })
            return;

        var result = await _presenter.ListBranchesAsync();
        if (IsDisposed || !result.Ok || result.Value is null)
            return;

        var selectedBranchId = _presenter.SelectedBranchId;
        _suppressBranchFilter = true;
        try
        {
            _cboBranch.Items.Clear();
            _cboBranch.Items.Add(new BranchChoice(null, "All branches"));
            var selectedIndex = 0;
            foreach (var branch in result.Value.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var index = _cboBranch.Items.Add(new BranchChoice(branch.Id, branch.Name));
                if (selectedBranchId is { } targetId && branch.Id == targetId)
                    selectedIndex = index;
            }
            _cboBranch.SelectedIndex = selectedIndex;
        }
        finally
        {
            _suppressBranchFilter = false;
        }
    }

    private void OnBranchFilterChanged()
    {
        if (_suppressBranchFilter || _presenter is null)
            return;
        _presenter.SetBranchFilter((_cboBranch.SelectedItem as BranchChoice)?.Id);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DocumentsDialog>? DocumentsDialogFactory { get; set; }

    protected override async void OnLoad(EventArgs e)
    {
        try
        {
            base.OnLoad(e);
            LoadInspectorWidth();
            ApplySplitBounds(moveSplitter: true);
            ApplyExtensionSlots();
            UpdateBranchFilterVisibility();
            UpdateAttachAction();
            UpdateParcelActions();
            UpdateMapActions();
            if (_presenter is not null && !DesignMode)
            {
                await LoadBranchesAsync();
                await _presenter.LoadAsync();
                if (_pendingParcelId is { } parcelId)
                {
                    _pendingParcelId = null;
                    await _presenter.SelectAsync(parcelId);
                }
                if (_pendingLeadId is { } leadId)
                {
                    _pendingLeadId = null;
                    await OpenLeadFileAsync(leadId);
                }
            }
        }
        catch (Exception)
        {
            if (!IsDisposed)
                ShowTransientStatus("Could not load parcels. Try again.");
        }
    }

    public void ConfigureMapTiles(MapTileOptions options) => _map.Configure(options);

    private async Task SelectPendingParcelAsync(Guid parcelId)
    {
        if (_presenter is null) return;
        await _presenter.LoadAsync();
        if (IsDisposed) return;
        await _presenter.SelectAsync(parcelId);
        _pendingParcelId = null;
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Canvas;
        layoutMain.BackColor = Theme.Canvas;
        inspector.BackColor = Theme.Surface;
        inspector.Content.BackColor = Theme.Canvas;
        headerCard.BackColor = Theme.Surface;
        descriptionCard.BackColor = Theme.Surface;
        actionsCard.BackColor = Theme.Surface;
        lblParcelLabel.ForeColor = Theme.TextPrimary;
        lblDescription.ForeColor = Theme.TextMuted;
        lblLastChanged.ForeColor = Theme.TextMuted;
        lblMapStatus.ForeColor = Theme.TextMuted;
        lblMapError.ForeColor = Theme.TextPrimary;
        mapErrorBanner.BackColor = Theme.DangerTint;
        lblLeadsHeader.ForeColor = Theme.TextPrimary;
        lblPhotosHeader.ForeColor = Theme.TextPrimary;
        lblPhotoCount.ForeColor = Theme.TextMuted;
        lblPhotoEmpty.ForeColor = Theme.TextMuted;
        lblPhotoStatus.ForeColor = Theme.TextMuted;
        listLeads.ForeColor = Theme.TextPrimary;
        listLeads.BackColor = Theme.Surface;
        _archivedBody.BackColor = Theme.Canvas;
        _archivedEmpty.ForeColor = Theme.TextMuted;
        _archivedGrid.ForeColor = Theme.TextPrimary;
        flowPhotos.BackColor = Theme.Surface;
        ButtonStyle.Apply(btnClosePanel, primary: false);
    }

    private void BuildFacts()
    {
        factsSection.SuspendLayout();
        factsSection.Clear();
        factsSection.Content.AutoScroll = false;
        factsSection.Content.AutoSize = true;
        _factValues.Clear();

        for (var i = 0; i < FactCaptions.Length; i++)
        {
            var value = new Label
            {
                AutoSize = true,
                Font = Theme.Body,
                ForeColor = Theme.TextPrimary,
                MaximumSize = new Size(LogicalToDeviceUnits(360), 0),
                UseMnemonic = false   // an owner such as "Santos & Sons" must not turn the & into an underline
            };
            factsSection.AddRow(FactCaptions[i], value);
            value.Dock = DockStyle.Top; // let AutoSize measure wrapped text in the value column
            _factValues.Add(value);
        }

        factsSection.ResumeLayout(true);
    }

    private void FitLeadColumns()
    {
        colStage.Width = LogicalToDeviceUnits(100);
        colContact.Width = Math.Max(LogicalToDeviceUnits(60), listLeads.ClientSize.Width - colStage.Width);
    }

    /// <summary>Sizes the leads list to its rows, capped at six. Only the overflowing list scrolls.</summary>
    private void ApplyLeadsHeight(int leadCount)
    {
        var rowHeight = LogicalToDeviceUnits(ParcelMapPresentation.LeadRowLogicalHeight);
        var headerHeight = LogicalToDeviceUnits(ParcelMapPresentation.LeadHeaderLogicalHeight);
        listLeads.Visible = leadCount > 0;
        listLeads.Height = ParcelMapPresentation.LeadsViewportHeight(leadCount, rowHeight, headerHeight);
    }

    private void DrawLeadSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        var selected = e.Item?.Selected == true;
        var text = e.SubItem?.Text ?? string.Empty;
        var background = selected ? Theme.PrimaryTint : Theme.Surface;
        using (var brush = new SolidBrush(background))
            e.Graphics.FillRectangle(brush, e.Bounds);

        if (e.ColumnIndex == 0)
        {
            TextRenderer.DrawText(
                e.Graphics, text, Theme.Body, e.Bounds, Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            return;
        }

        if (e.ColumnIndex != 1 || string.IsNullOrWhiteSpace(text))
            return;

        var height = LogicalToDeviceUnits(22);
        var textWidth = TextRenderer.MeasureText(text, Theme.Small).Width;
        var width = Math.Min(
            Math.Max(0, e.Bounds.Width - UI.Theme.SpaceXs),
            textWidth + LogicalToDeviceUnits(UI.Theme.SpaceLg));
        var bounds = new Rectangle(
            e.Bounds.Left + UI.Theme.SpaceXs / 2,
            e.Bounds.Top + Math.Max(0, (e.Bounds.Height - height) / 2),
            width,
            height);
        StatusPill.DrawStagePill(e.Graphics, bounds, text, Theme.Small, background);
    }

    // ---- IParcelMapView ----

    public void ShowMessage(string? text)
    {
        if (IsDisposed) return;
        _map.SetMessage(text);
    }

    /// <summary>
    /// The archive footnote lives in the status line under the map, where it cannot hide the lots.
    /// A transient message takes the line for a moment and the note comes back when it clears.
    /// </summary>
    public void ShowArchiveNote(string? text)
    {
        if (IsDisposed) return;
        _archiveNote = string.IsNullOrWhiteSpace(text) ? null : text;
        if (transientStatusTimer.Enabled) return;   // the note returns when the timer clears the line
        lblMapStatus.Text = _archiveNote ?? string.Empty;
        lblMapStatus.Visible = _archiveNote is not null;
    }

    public void ShowParcelLoadError(string message)
    {
        if (IsDisposed) return;
        lblMapError.Text = message;
        mapErrorBanner.Visible = true;
        mapErrorBanner.BringToFront();
    }

    public void ClearParcelLoadError()
    {
        if (IsDisposed) return;
        mapErrorBanner.Visible = false;
        lblMapError.Text = string.Empty;
    }

    private void RetryParcelLoad()
    {
        if (_presenter is null) return;
        ClearParcelLoadError();
        var presenter = _presenter;
        AsyncUiEvent.Run(this, () => presenter.LoadAsync(), "Could not retry the parcel map. Try again.");
    }

    public void ShowParcels(string featureCollectionJson, int featureCount, int unplotted)
    {
        if (IsDisposed) return;
        ClearParcelLoadError();
        _map.LoadParcels(featureCollectionJson);
        _map.SetNote(unplotted > 0
            ? $"{unplotted} parcel{(unplotted == 1 ? "" : "s")} not shown (no map position)."
            : null);
    }

    public void ShowParcel(ParcelDto parcel, IReadOnlyList<LeadDto>? leads)
    {
        if (IsDisposed) return;

        var parcelChanged = _currentParcelId != parcel.Id;
        if (parcelChanged)
        {
            ClearTransientStatus();
            CancelPhotoLoad();
            ClearPhotoThumbnails();
            _selectedPhotoId = null;
            ResetPromos();
        }
        _currentParcelId = parcel.Id;
        _currentParcel = parcel;
        var wasCollapsed = layoutMain.Panel2Collapsed;
        layoutMain.Panel2Collapsed = !ParcelMapPresentation.InspectorVisible(_currentParcelId);
        if (wasCollapsed)
            ApplySplitBounds(moveSplitter: true);
        layoutMain.PerformLayout();
        detailsLayout.Visible = true;
        _map.SelectParcel(parcel.Id);
        _map.FitParcel(parcel.Id);

        lblParcelLabel.Text = parcel.Label;
        var statusText = ParcelMapPresentation.StatusText(parcel.Status);
        parcelStatus.SetStatus("ParcelStatus", statusText, statusText);

        SetFact(0, Peso(parcel.Price));
        SetFact(1, Peso(parcel.PricePerSqm) + " / sqm");
        SetFact(2, parcel.AreaSqm.ToString("N0", CultureInfo.InvariantCulture) + " sqm");
        SetFact(3, parcel.Zoning);
        SetFact(4, $"{Peso(parcel.ReservationFee)} ({parcel.ReservationPercent.ToString("0.##", CultureInfo.InvariantCulture)}%)");
        SetFact(5, parcel.OwnerName);
        SetFact(6, parcel.OwnerPhone);
        SetFact(7, parcel.OwnerEmail);
        SetFact(8, parcel.OwnerListingAgreementOnFile ? "On file" : "Not on file");
        SetFact(9, parcel.TaxDeclarationNo);
        SetFact(10, parcel.TitleNo);
        SetFact(11, parcel.Utilities);
        SetFact(12, parcel.RoadAccess);

        lblDescription.Text = string.IsNullOrWhiteSpace(parcel.Description) ? "No description." : parcel.Description;
        lblLastChanged.Text = $"Last changed by {parcel.UpdatedBy} on {parcel.UpdatedAtUtc:g}";
        ApplyDetailExtensionSections(parcel.Id);
        factsSection.PerformLayout();
        detailsLayout.PerformLayout();
        UpdateAttachAction();
        UpdateParcelActions();
        UpdatePhotoActions();
        UpdateDocumentActions();
        if (parcelChanged)
            StartPhotoLoad(parcel.Id);

        listLeads.BeginUpdate();
        listLeads.Items.Clear();
        if (leads is null)
        {
            lblLeadsHeader.Text = "Leads (loading...)";
        }
        else
        {
            lblLeadsHeader.Text = leads.Count == 1 ? "1 lead" : $"{leads.Count} leads";
            foreach (var lead in leads)
            {
                var item = new ListViewItem(lead.ContactName) { Tag = lead.Id };   // Tag: step 5b opens the lead file from it
                item.SubItems.Add(lead.StageName);
                listLeads.Items.Add(item);
            }
        }
        listLeads.EndUpdate();
        FitLeadColumns();
        ApplyLeadsHeight(leads?.Count ?? 0);
    }

    public void ShowLeadsError(string message)
    {
        if (IsDisposed) return;
        listLeads.Items.Clear();
        lblLeadsHeader.Text = message;
        ApplyLeadsHeight(0);
    }

    public void ShowParcelPromos(IReadOnlyList<ParcelCampaign> campaigns)
    {
        if (IsDisposed) return;
        _promosInPlan = true;
        promoSection.Visible = true;
        promoSection.Clear();
        if (campaigns.Count == 0)
        {
            promoSection.AddRow("Promos", "No campaign has included this parcel yet.");
        }
        else
        {
            foreach (var campaign in campaigns)
                promoSection.AddRow(campaign.Name, PromoText(campaign));
        }
        promoSection.PerformLayout();
        detailsLayout.PerformLayout();
    }

    public void ShowParcelPromosError(string message)
    {
        if (IsDisposed) return;
        _promosInPlan = true;
        promoSection.Visible = true;
        promoSection.Clear();
        promoSection.AddRow("Details", message);
        promoSection.PerformLayout();
        detailsLayout.PerformLayout();
    }

    public void HideParcelPromos()
    {
        if (IsDisposed) return;
        _promosInPlan = false;
        promoSection.Clear();
        promoSection.Visible = false;
    }

    /// <summary>Drops the previous lot's promos the moment another lot is selected.</summary>
    private void ResetPromos()
    {
        promoSection.Clear();
        promoSection.Visible = _promosInPlan;
        if (_promosInPlan)
            promoSection.AddRow("Promos", "Checking campaigns...");
    }

    /// <summary>One campaign in the parcel's promo log: what was offered, to whom and for how long.</summary>
    private static string PromoText(ParcelCampaign campaign)
    {
        var role = campaign.IsFeaturedParcel ? "Offer for this lot" : "This lot is in the audience";
        var promotions = campaign.Promotions.Count == 0
            ? "No promotions listed."
            : string.Join(", ", campaign.Promotions);
        var recipients = campaign.RecipientCount switch
        {
            0 => "recipients not counted yet",
            1 => "1 recipient",
            _ => $"{campaign.RecipientCount} recipients"
        };
        var from = campaign.ValidFromUtc.ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture);
        var to = campaign.ValidToUtc.ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture);
        return $"{campaign.StatusText} — {EnumText.Pretty(campaign.Channel)} — {role}\n"
            + $"{promotions}\n"
            + $"Valid {from} to {to} · {recipients}";
    }

    public void ClearParcel()
    {
        if (IsDisposed) return;
        ClearTransientStatus();
        _currentParcelId = null;
        _currentParcel = null;
        CancelPhotoLoad();
        ClearPhotoThumbnails();
        _selectedPhotoId = null;
        RemoveDetailExtensionSections();
        promoSection.Clear();
        promoSection.Visible = false;
        lblPhotoStatus.Text = "Select a parcel to view photos.";
        progressPhotos.Visible = false;
        _map.SelectParcel(null);
        UpdateAttachAction();
        UpdateParcelActions();
        UpdatePhotoActions();
        UpdateDocumentActions();
        layoutMain.Panel2Collapsed = !ParcelMapPresentation.InspectorVisible(_currentParcelId);
    }

    private void ApplyExtensionSlots()
    {
        ClearMapExtensionControls();
        if (_presenter is null) return;

        var user = _presenter.CurrentUser;
        var features = _presenter.Features;
        var index = 0;
        foreach (var item in ScreenExtensions.Resolve(SlotKeys.ParcelMapToolbar, user, features))
        {
            if (item.Factory() is not RecordActionContribution action || action.Click is null) continue;
            index++;
            var button = new StyledButton
            {
                Name = $"extensionMapToolbar{index}",
                Text = action.Text,
                Primary = action.Kind == ButtonKind.Primary,
                Margin = new Padding(Theme.SpaceXs)
            };
            mapToolbar.Controls.Add(button);
            _extensionToolbarControls.Add(button);

            var muted = item.Visibility == ModuleVisibility.Muted;
            var reason = string.IsNullOrWhiteSpace(item.Reason) ? "Not available for this workspace." : item.Reason;
            ButtonStyle.ApplyAvailability([
                new ButtonAvailability(button, true, !muted, muted ? reason : null, action.Kind == ButtonKind.Primary)
            ], _actionToolTip);
            if (muted) _actionToolTip.SetToolTip(button, reason);

            var click = action.Click;
            button.Click += (_, _) =>
            {
                if (!button.Enabled) return;
                AsyncUiEvent.Run(this, () =>
                {
                    click(_currentParcelId ?? Guid.Empty);
                    return Task.CompletedTask;
                }, "Could not complete the map action. Try again.");
            };
        }
        mapToolbar.PerformLayout();
    }

    private void ClearMapExtensionControls()
    {
        foreach (var control in _extensionToolbarControls)
        {
            control.Parent?.Controls.Remove(control);
            control.Dispose();
        }
        _extensionToolbarControls.Clear();
    }

    private void ApplyDetailExtensionSections(Guid parcelId)
    {
        RemoveDetailExtensionSections();
        if (_presenter is null || _currentParcelId is null) return;

        var user = _presenter.CurrentUser;
        var features = _presenter.Features;
        while (detailsLayout.RowStyles.Count > NativeDetailRows)
            detailsLayout.RowStyles.RemoveAt(detailsLayout.RowStyles.Count - 1);
        detailsLayout.RowCount = NativeDetailRows;

        var index = 0;
        foreach (var item in ScreenExtensions.Resolve(SlotKeys.ParcelDetailSections, user, features))
        {
            if (item.Factory() is not SectionContribution section || section.Build is null) continue;
            index++;
            var content = section.Build(parcelId);
            var muted = item.Visibility == ModuleVisibility.Muted;
            var reason = string.IsNullOrWhiteSpace(item.Reason) ? "Not available for this workspace." : item.Reason;
            var host = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Top,
                Margin = new Padding(Theme.SpaceSm, Theme.SpaceXs, Theme.SpaceSm, Theme.SpaceMd),
                BackColor = Theme.Surface,
                Name = $"extensionParcelSection{index}",
                Tag = ParcelDetailExtensionTag,
                Enabled = !muted
            };
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            host.RowCount = muted ? 2 : 1;
            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if (muted)
            {
                host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                host.Controls.Add(new Label
                {
                    AutoSize = true,
                    Text = reason,
                    ForeColor = Theme.DisabledText,
                    Margin = new Padding(Theme.SpaceXs),
                    UseMnemonic = false
                }, 0, 0);
                MuteContribution(content, reason);
            }
            content.Dock = DockStyle.Fill;
            content.Margin = Padding.Empty;
            host.Controls.Add(content, 0, muted ? 1 : 0);
            if (muted) SetExtensionReason(host, reason);

            var row = detailsLayout.RowCount;
            detailsLayout.RowCount = row + 1;
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailsLayout.Controls.Add(host, 0, row);
            _extensionSectionControls.Add(host);
        }
        detailsLayout.PerformLayout();
    }

    private void RemoveDetailExtensionSections()
    {
        foreach (var control in _extensionSectionControls)
        {
            control.Parent?.Controls.Remove(control);
            control.Dispose();
        }
        _extensionSectionControls.Clear();
        while (detailsLayout.RowStyles.Count > NativeDetailRows)
            detailsLayout.RowStyles.RemoveAt(detailsLayout.RowStyles.Count - 1);
        detailsLayout.RowCount = NativeDetailRows;
    }

    private void MuteContribution(Control control, string reason)
    {
        control.Enabled = false;
        if (control is Panel or TableLayoutPanel or FlowLayoutPanel)
            control.BackColor = Theme.DisabledBack;
        SetExtensionReason(control, reason);
    }

    private void SetExtensionReason(Control control, string reason)
    {
        _actionToolTip.SetToolTip(control, reason);
        if (control is Label label) label.ForeColor = Theme.DisabledText;
        foreach (Control child in control.Controls)
            SetExtensionReason(child, reason);
    }

    private void AttachLead()
    {
        if (_presenter is null || _currentParcelId is not { } parcelId) return;

        using var dialog = new AttachLeadDialog
        {
            SearchHandler = _presenter.SearchContactsAsync,
            SaveHandler = contactId => _presenter.AttachLeadAsync(contactId, parcelId)
        };
        dialog.ShowDialog(FindForm());
    }

    private static ParcelActionState ApplyAction(Button button, ParcelActionState state, ToolTip toolTip)
    {
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(
                button, state.Visible, state.Enabled, state.Reason, state.Kind)],
            toolTip);
        return state;
    }

    /// <summary>Rebuilds a two-column grid from the buttons whose applied state is visible. The state
    /// is passed in because Control.Visible also depends on ancestor visibility; reading it here
    /// would keep a hidden action group hidden forever. Hidden role-denied buttons are not placed
    /// in a cell, so there is no empty gap; Danger buttons are supplied last by the caller and
    /// therefore land last in the grid.</summary>
    private static void ArrangeActionGrid(TableLayoutPanel grid, params (Button Button, bool Visible)[] buttons)
    {
        grid.SuspendLayout();
        grid.Controls.Clear();
        grid.RowStyles.Clear();
        var visible = buttons.Where(button => button.Visible).Select(button => button.Button).ToArray();
        grid.RowCount = (visible.Length + 1) / 2;
        for (var row = 0; row < grid.RowCount; row++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            for (var column = 0; column < 2; column++)
            {
                var index = row * 2 + column;
                if (index >= visible.Length) continue;
                var button = visible[index];
                button.Dock = DockStyle.Fill;
                button.AutoSize = false;
                button.Margin = new Padding(UI.Theme.SpaceXs);
                grid.Controls.Add(button, column, row);
            }
        }
        grid.ResumeLayout(true);
    }

    private static void SetActionGroupVisible(TableLayoutPanel group, Label caption, bool visible)
    {
        group.Visible = visible;
        caption.Visible = visible;
    }

    private void UpdateAttachAction()
    {
        var selected = _currentParcelId is not null;
        var state = ParcelMapPresentation.Gate(
            _presenter?.CanShowAttachLead == true,
            ParcelMapPresentation.AttachLead(
                _presenter?.CanAttachLeads == true,
                selected,
                _presenter?.AttachUnavailableReason ?? "Attachments are unavailable for your role."));
        ApplyAction(btnAttachLead, state, _actionToolTip);
    }

    private void UpdateParcelActions()
    {
        var selected = _currentParcelId is not null && _currentParcel is not null;
        var canParcel = _presenter?.CanShowParcelActions == true;
        var canAdminParcel = _presenter?.CanShowAdminParcelActions == true;
        var canReassign = _presenter?.CanShowReassign == true;
        var canOwner = _presenter?.CanShowOwnerActions == true;
        var canOwnerArchive = _presenter?.CanShowOwnerArchive == true;
        var noSelection = RuleResult.Fail(ParcelMapPresentation.SelectParcelReason);
        var editPermission = _presenter?.GetEditPermission(_currentParcelId) ?? noSelection;
        var shapePermission = _presenter?.GetShapeEditPermission(_currentParcelId) ?? noSelection;
        var pricePermission = _presenter?.ChangeParcelPricePermission ?? noSelection;
        var reassignPermission = _presenter?.ReassignParcelPermission ?? noSelection;
        var archivePermission = _presenter?.ArchiveParcelPermission ?? noSelection;
        var ownerEditPermission = _presenter?.OwnerEditPermission ?? noSelection;
        var ownerArchivePermission = _presenter?.OwnerArchivePermission ?? noSelection;

        var editState = ApplyAction(btnEditDetails, ParcelMapPresentation.Gate(
            canParcel, ParcelMapPresentation.EditParcel(selected, editPermission)), _actionToolTip);
        var shapeState = ApplyAction(btnEditShape, ParcelMapPresentation.Gate(
            canParcel, ParcelMapPresentation.EditShape(selected, shapePermission)), _actionToolTip);
        // Price and archive are Tenant Admin oversight, and reassign is Tenant Admin oversight or
        // the Branch Manager's own branch. None of them depend on the Agent-only parcel gate.
        var priceState = ApplyAction(btnChangePrice, ParcelMapPresentation.Gate(
            canAdminParcel, ParcelMapPresentation.ChangePrice(selected, pricePermission)), _actionToolTip);
        var reassignState = ApplyAction(btnReassign, ParcelMapPresentation.Gate(
            canReassign, ParcelMapPresentation.Reassign(selected, reassignPermission)), _actionToolTip);
        // Danger actions are passed last so they occupy the last cells of each group.
        var archiveState = ApplyAction(btnArchive, ParcelMapPresentation.Gate(
            canAdminParcel, ParcelMapPresentation.ArchiveParcel(selected, archivePermission)), _actionToolTip);
        var ownerEditState = ApplyAction(btnEditOwner, ParcelMapPresentation.Gate(
            canOwner, ParcelMapPresentation.EditOwner(selected, ownerEditPermission)), _actionToolTip);
        var ownerArchiveState = ApplyAction(btnArchiveOwner, ParcelMapPresentation.Gate(
            canOwner && canOwnerArchive, ParcelMapPresentation.ArchiveOwner(selected, ownerArchivePermission)), _actionToolTip);

        var parcelButtons = new[]
        {
            (btnEditDetails, editState.Visible), (btnEditShape, shapeState.Visible),
            (btnChangePrice, priceState.Visible), (btnReassign, reassignState.Visible),
            (btnArchive, archiveState.Visible)
        };
        var ownerButtons = new[]
        {
            (btnEditOwner, ownerEditState.Visible), (btnArchiveOwner, ownerArchiveState.Visible)
        };
        var parcelGroupVisible = parcelButtons.Any(button => button.Visible);
        var ownerGroupVisible = ownerButtons.Any(button => button.Visible);
        ArrangeActionGrid(parcelActions, parcelButtons);
        ArrangeActionGrid(ownerActions, ownerButtons);
        SetActionGroupVisible(parcelActionGroup, lblParcelActionsCaption, parcelGroupVisible);
        SetActionGroupVisible(ownerActionGroup, lblOwnerActionsCaption, ownerGroupVisible);
        actionsCard.Visible = parcelGroupVisible || ownerGroupVisible;
    }

    private async Task EditOwnerAsync()
    {
        if (_presenter is null || _currentParcel is not { } parcel)
            return;

        var permission = _presenter.OwnerEditPermission;
        if (!permission.Ok)
        {
            ShowActionMessage(permission.Message);
            return;
        }

        using var dialog = new OwnerDialog(new OwnerDto(
            parcel.OwnerId, parcel.OwnerName, parcel.OwnerPhone, parcel.OwnerEmail,
            parcel.OwnerListingAgreementOnFile))
        {
            UpdateHandler = _presenter.UpdateOwnerAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.UpdatedOwner is not { } saved)
            return;
        ShowServiceResult(saved.Ok, saved.Message);
    }

    private async Task ArchiveOwnerAsync()
    {
        if (_presenter is null || _currentParcel is not { } parcel)
            return;
        if (!_presenter.CanShowOwnerArchive)
        {
            ShowActionMessage("Only the Tenant Admin can archive owners.");
            return;
        }
        if (MessageBox.Show(
                FindForm(),
                $"Archive owner {parcel.OwnerName}? Owners with a non-archived parcel cannot be archived.",
                "Archive owner",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var result = await _presenter.ArchiveOwnerAsync(parcel.OwnerId);
        ShowServiceResult(result.Ok, result.Message);
    }

    private void UpdatePhotoActions()
    {
        var selected = _currentParcelId is not null;
        var canPhotos = _presenter?.CanShowPhotoActions == true;
        var permission = _presenter?.GetPhotoMutationPermission(_currentParcelId)
            ?? RuleResult.Fail("Photo changes are unavailable for your role.");
        var addState = ApplyAction(
            btnAddPhotos,
            ParcelMapPresentation.Gate(canPhotos,
                ParcelMapPresentation.AddPhoto(selected, permission, _photoOperationInProgress)),
            _photoToolTip);
        var removeState = ApplyAction(
            btnRemovePhoto,
            ParcelMapPresentation.Gate(canPhotos,
                ParcelMapPresentation.RemovePhoto(
                    selected, permission, _photoOperationInProgress, _selectedPhotoId is not null)),
            _photoToolTip);
        _addPhotoActionVisible = addState.Visible;
        _removePhotoActionVisible = removeState.Visible;
        photoActions.Visible = _addPhotoActionVisible || _documentActionVisible || _removePhotoActionVisible;
        UpdatePhotoPresentation();
    }

    private void UpdateDocumentActions()
    {
        var selected = _currentParcelId is not null;
        var permission = _presenter?.DocumentReadPermission
            ?? RuleResult.Fail("Documents are unavailable for your role.");
        var documentState = ApplyAction(
            btnDocuments,
            ParcelMapPresentation.Gate(_presenter?.CanShowDocumentActions == true,
                ParcelMapPresentation.Documents(selected, permission)),
            _documentToolTip);
        _documentActionVisible = documentState.Visible;
        photoActions.Visible = _addPhotoActionVisible || _documentActionVisible || _removePhotoActionVisible;
    }

    /// <summary>Keeps the compact photo strip and its inline captions in step with the loaded
    /// thumbnails. This is presentation only; photo loading and mutation logic is unchanged.</summary>
    private void UpdatePhotoPresentation()
    {
        var count = _parcelPhotos.Count;
        lblPhotoCount.Text = count == 1 ? "1 photo" : $"{count} photos";
        lblPhotoEmpty.Visible = count == 0;
        flowPhotos.Visible = count > 0;
        UpdatePhotoStatusVisibility();
    }

    private void UpdatePhotoStatusVisibility()
    {
        var text = lblPhotoStatus.Text;
        var duplicateEmptyMessage = _parcelPhotos.Count == 0 && text == "No photos yet.";
        photoStatusLayout.Visible = progressPhotos.Visible ||
            (!string.IsNullOrWhiteSpace(text) && !duplicateEmptyMessage);
    }

    private void StartPhotoLoad(Guid parcelId)
    {
        CancelPhotoLoad();
        _photoLoadCancellation = new CancellationTokenSource();
        _ = LoadPhotoThumbnailsAsync(parcelId, _photoLoadCancellation.Token);
    }

    private async Task RefreshPhotoThumbnailsAsync(Guid parcelId)
    {
        CancelPhotoLoad();
        _photoLoadCancellation = new CancellationTokenSource();
        await LoadPhotoThumbnailsAsync(parcelId, _photoLoadCancellation.Token);
    }

    private async Task LoadPhotoThumbnailsAsync(Guid parcelId, CancellationToken cancellationToken)
    {
        var presenter = _presenter;
        if (presenter is null || IsDisposed)
            return;

        lblPhotoStatus.Text = "Loading photos...";
        progressPhotos.Visible = true;
        UpdatePhotoStatusVisibility();
        try
        {
            var result = await Task.Run(
                () => presenter.ListPhotosAsync(parcelId, cancellationToken),
                cancellationToken);
            if (cancellationToken.IsCancellationRequested || IsDisposed || _currentParcelId != parcelId)
                return;
            if (!result.Ok || result.Value is null)
            {
                lblPhotoStatus.Text = result.Message;
                UpdatePhotoStatusVisibility();
                return;
            }

            var photos = result.Value;
            var loaded = await Task.Run(
                () => DecodeThumbnails(photos, cancellationToken),
                cancellationToken);
            if (cancellationToken.IsCancellationRequested || IsDisposed || _currentParcelId != parcelId)
            {
                DisposeLoadedThumbnails(loaded);
                return;
            }

            DisplayPhotoThumbnails(loaded);
            lblPhotoStatus.Text = photos.Count == 0
                ? "No photos yet."
                : $"{photos.Count} photo{(photos.Count == 1 ? string.Empty : "s")}.";
            UpdatePhotoStatusVisibility();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            if (!IsDisposed && _currentParcelId == parcelId)
            {
                lblPhotoStatus.Text = $"Could not load parcel photos. {ex.Message}";
                UpdatePhotoStatusVisibility();
            }
        }
        finally
        {
            if (!IsDisposed && _currentParcelId == parcelId)
            {
                progressPhotos.Visible = _photoOperationInProgress;
                UpdatePhotoStatusVisibility();
            }
        }
    }

    private static Image DecodeThumbnail(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var image = Image.FromStream(stream);
        return new Bitmap(image);
    }

    private static List<(ParcelPhotoThumbnailDto Photo, Image Image)> DecodeThumbnails(
        IReadOnlyList<ParcelPhotoThumbnailDto> photos,
        CancellationToken cancellationToken)
    {
        var loaded = new List<(ParcelPhotoThumbnailDto Photo, Image Image)>(photos.Count);
        try
        {
            foreach (var photo in photos)
            {
                cancellationToken.ThrowIfCancellationRequested();
                loaded.Add((photo, DecodeThumbnail(photo.ThumbnailBytes)));
            }
            return loaded;
        }
        catch
        {
            DisposeLoadedThumbnails(loaded);
            throw;
        }
    }

    private void DisplayPhotoThumbnails(
        IReadOnlyList<(ParcelPhotoThumbnailDto Photo, Image Image)> thumbnails)
    {
        ClearPhotoThumbnails();
        _parcelPhotos.Clear();
        foreach (var (photo, image) in thumbnails)
        {
            _parcelPhotos.Add(photo);
            var picture = new PictureBox
            {
                BackColor = Theme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand,
                Image = image,
                Margin = new Padding(ParcelMapPresentation.PhotoStripGapLogical / 2),
                Size = new Size(
                    LogicalToDeviceUnits(ParcelMapPresentation.ThumbnailLogicalSize),
                    LogicalToDeviceUnits(ParcelMapPresentation.ThumbnailLogicalSize)),
                SizeMode = PictureBoxSizeMode.Zoom,
                Tag = photo
            };
            _photoToolTip.SetToolTip(picture, $"{photo.FileName} ({photo.SizeBytes:N0} bytes)");
            picture.Click += (_, _) => SelectPhoto(picture);
            picture.DoubleClick += (_, _) => AsyncUiEvent.Run(this, () => OpenPhotoViewerAsync(photo.Id), "Could not open the photo. Try again.");
            flowPhotos.Controls.Add(picture);
        }
        UpdatePhotoActions();
    }

    private void SelectPhoto(PictureBox picture)
    {
        if (picture.Tag is not ParcelPhotoThumbnailDto photo)
            return;

        _selectedPhotoId = photo.Id;
        foreach (var control in flowPhotos.Controls)
        {
            if (control is PictureBox thumbnail && thumbnail.Tag is ParcelPhotoThumbnailDto item)
                thumbnail.BackColor = item.Id == photo.Id ? Theme.SurfaceHover : Theme.Surface;
        }
        UpdatePhotoActions();
    }

    private void ClearPhotoThumbnails()
    {
        foreach (Control control in flowPhotos.Controls)
        {
            if (control is PictureBox picture)
            {
                _photoToolTip.SetToolTip(picture, string.Empty);
                picture.Image?.Dispose();
                picture.Image = null;
            }
            control.Dispose();
        }
        flowPhotos.Controls.Clear();
        _parcelPhotos.Clear();
    }

    private static void DisposeLoadedThumbnails(IEnumerable<(ParcelPhotoThumbnailDto Photo, Image Image)> thumbnails)
    {
        foreach (var (_, image) in thumbnails)
            image.Dispose();
    }

    private void CancelPhotoLoad()
    {
        _photoLoadCancellation?.Cancel();
        _photoLoadCancellation?.Dispose();
        _photoLoadCancellation = null;
    }

    private void DisposePhotoResources()
    {
        CancelPhotoLoad();
        if (flowPhotos is not null)
            ClearPhotoThumbnails();
        _photoToolTip.Dispose();
        _documentToolTip.Dispose();
        _actionToolTip.Dispose();
    }

    private async Task AddPhotosAsync()
    {
        if (_presenter is null || _currentParcelId is not { } parcelId)
            return;

        var pattern = string.Join(";", ParcelPhotoLimits.SupportedExtensions.Select(extension => "*" + extension));
        using var dialog = new OpenFileDialog
        {
            Filter = $"Image files ({pattern})|{pattern}",
            Multiselect = true,
            Title = "Add parcel photos"
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        _photoOperationInProgress = true;
        progressPhotos.Visible = true;
        UpdatePhotoActions();
        try
        {
            for (var index = 0; index < dialog.FileNames.Length; index++)
            {
                if (IsDisposed || _currentParcelId != parcelId)
                    break;

                var filePath = dialog.FileNames[index];
                lblPhotoStatus.Text = $"Processing {index + 1} of {dialog.FileNames.Length}: {Path.GetFileName(filePath)}";
                UpdatePhotoStatusVisibility();
                try
                {
                    var processed = await Task.Run(() => PhotoProcessor.Process(filePath));
                    if (!processed.Ok || processed.Value is null)
                    {
                        ShowActionMessage($"{Path.GetFileName(filePath)}: {processed.Message}");
                        continue;
                    }

                    var result = await _presenter.AddPhotoAsync(
                        parcelId,
                        Path.GetFileName(filePath),
                        processed.Value.ImageBytes,
                        processed.Value.ThumbnailBytes);
                    if (!result.Ok)
                        ShowActionMessage($"{Path.GetFileName(filePath)}: {result.Message}");
                }
                catch (Exception ex)
                {
                    ShowActionMessage($"{Path.GetFileName(filePath)}: the photo could not be added. {ex.Message}");
                }
            }
        }
        finally
        {
            _photoOperationInProgress = false;
            if (!IsDisposed && _currentParcelId == parcelId)
            {
                progressPhotos.Visible = false;
                await RefreshPhotoThumbnailsAsync(parcelId);
                UpdatePhotoActions();
            }
        }
    }

    private async Task RemovePhotoAsync()
    {
        if (_presenter is null || _currentParcelId is not { } parcelId || _selectedPhotoId is not { } photoId)
            return;

        var photo = _parcelPhotos.FirstOrDefault(item => item.Id == photoId);
        if (photo is null)
            return;
        if (MessageBox.Show(
                FindForm(),
                $"Remove \"{photo.FileName}\" from this parcel?",
                "Remove parcel photo",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        _photoOperationInProgress = true;
        progressPhotos.Visible = true;
        lblPhotoStatus.Text = "Removing photo...";
        UpdatePhotoStatusVisibility();
        UpdatePhotoActions();
        try
        {
            var result = await _presenter.RemovePhotoAsync(parcelId, photoId);
            if (!result.Ok)
            {
                ShowActionMessage(result.Message);
                return;
            }

            _selectedPhotoId = null;
            await RefreshPhotoThumbnailsAsync(parcelId);
        }
        catch (Exception ex)
        {
            ShowActionMessage($"The photo could not be removed. {ex.Message}");
        }
        finally
        {
            _photoOperationInProgress = false;
            if (!IsDisposed && _currentParcelId == parcelId)
            {
                progressPhotos.Visible = false;
                UpdatePhotoActions();
            }
        }
    }

    private async Task OpenParcelDocumentsAsync()
    {
        var presenter = _presenter;
        if (presenter is null || _currentParcelId is not { } parcelId)
            return;

        using var dialog = DocumentsDialogFactory?.Invoke() ?? new DocumentsDialog();
        dialog.Target = DocumentTargetKind.Parcel;
        dialog.LoadHandler = () => presenter.ListDocumentsForParcelAsync(parcelId);
        dialog.AddHandler = (type, fileName, bytes) =>
            presenter.AddDocumentForParcelAsync(new AddParcelDocumentRequest(parcelId, type, fileName, bytes));
        dialog.OpenHandler = presenter.OpenDocumentAsync;
        dialog.RemoveHandler = presenter.RemoveDocumentAsync;

        var addPermission = presenter.GetDocumentAddPermission(parcelId);
        dialog.SetAccess(addPermission.Ok, addPermission.Message, presenter.CanRemoveDocuments);
        await dialog.LoadAsync();
        if (!IsDisposed)
            dialog.ShowDialog(FindForm());
    }

    private Task OpenPhotoViewerAsync(Guid photoId)
    {
        if (_presenter is null)
            return Task.CompletedTask;
        var index = _parcelPhotos.FindIndex(photo => photo.Id == photoId);
        if (index < 0)
            return Task.CompletedTask;

        var presenter = _presenter;
        using var dialog = new PhotoViewerDialog(
            _parcelPhotos.ToArray(),
            index,
            selectedPhotoId => presenter.GetPhotoImageAsync(selectedPhotoId));
        dialog.ShowDialog(FindForm());
        return Task.CompletedTask;
    }

    private void UpdateMapActions()
    {
        // Plotting is Agent work. A role that never plots gets no toolbar at all; a read-only
        // workspace keeps the toolbar and mutes it with the reason.
        var plotRoleAllowed = _presenter?.CanPlotRole == true;
        var wantToolbar = plotRoleAllowed || _extensionToolbarControls.Count > 0;
        if (mapToolbar.Visible != wantToolbar)
        {
            // Toggling a TableLayoutPanel child from hidden to visible before/between layouts can
            // hit a stale cached RowStart (-1) in TableLayout.InflateRows if empty-args layout runs
            // first; suspend and invalidate explicitly with affectedProperty = "Visible".
            mapLayout.SuspendLayout();
            mapToolbar.Visible = wantToolbar;
            mapLayout.SetRow(mapToolbar, 0);
            mapLayout.ResumeLayout(false);
            mapLayout.PerformLayout(mapToolbar, "Visible");
        }
        lblMapHint.Visible = false;
        if (!plotRoleAllowed)
        {
            btnNewParcel.Visible = false;
            btnUndo.Visible = false;
            btnFinish.Visible = false;
            btnCancel.Visible = false;
            return;
        }

        var canPlot = _presenter?.CanPlotParcel == true;
        var plotReason = _presenter?.PlotPermission.Message ?? "Plotting parcels is unavailable for your role.";
        var active = _mapMode != "none";
        var polygon = _mapMode == "polygon";
        var saving = _savingGeometry;
        var vertices = _modeVertexCount;

        ApplyAction(btnNewParcel, ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.NewParcel, canPlot, plotReason, active, saving, polygon, vertices), _actionToolTip);
        ApplyAction(btnUndo, ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.Undo, canPlot, plotReason, active, saving, polygon, vertices), _actionToolTip);
        ApplyAction(btnFinish, ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.Finish, canPlot, plotReason, active, saving, polygon, vertices), _actionToolTip);
        ApplyAction(btnCancel, ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.Cancel, canPlot, plotReason, active, saving, polygon, vertices), _actionToolTip);

        lblMapHint.Visible = canPlot && active;
        lblMapHint.Text = _mapMode switch
        {
            "polygon" => _modeVertexCount < 3
                ? $"Click to add boundary points ({_modeVertexCount}; at least 3). Enter/double-click to finish; Backspace to undo; Esc to cancel."
                : $"Click to add boundary points ({_modeVertexCount}). Enter/double-click to finish; Backspace to undo; Esc to cancel.",
            "editGeometry" => "Drag the vertices. Enter or Finish to save; Esc to cancel.",
            _ => string.Empty
        };
    }

    private void StartDraw()
    {
        if (_presenter is null || _mapMode != "none" || _savingGeometry)
            return;
        var permission = _presenter.PlotPermission;
        if (!permission.Ok)
        {
            ShowActionMessage(permission.Message);
            return;
        }
        try
        {
            _map.StartDraw();
        }
        catch (Exception ex)
        {
            ResetMapModeUi();
            ShowActionMessage($"Parcel drawing could not be started. {ex.Message}");
        }
    }

    private void StartShapeEdit()
    {
        if (_presenter is null || _currentParcelId is not { } parcelId)
            return;
        var permission = _presenter.GetShapeEditPermission(parcelId);
        if (!permission.Ok)
        {
            ShowActionMessage(permission.Message);
            return;
        }
        try
        {
            _map.StartEditGeometry(parcelId);
        }
        catch (Exception ex)
        {
            ResetMapModeUi();
            ShowActionMessage($"Parcel shape editing could not be started. {ex.Message}");
        }
    }

    private async Task HandleDrawCompleteAsync(ParcelGeometryEventArgs args)
    {
        if (_presenter is null)
            return;

        _savingGeometry = true;
        UpdateMapActions();
        try
        {
            if (args.Kind != "polygon")
            {
                ShowActionMessage("New parcels must be drawn as polygons.");
                return;
            }

            var permission = _presenter.PlotPermission;
            if (!permission.Ok)
            {
                ShowActionMessage(permission.Message);
                return;
            }

            var validation = ParcelGeometry.Validate("polygon", args.Points);
            if (!validation.Ok)
            {
                ShowActionMessage(validation.Message);
                return;
            }

            var ownersResult = await _presenter.ListOwnersAsync();
            if (IsDisposed)
                return;
            if (!ownersResult.Ok || ownersResult.Value is null)
            {
                ShowActionMessage(ownersResult.Message);
                return;
            }

            IReadOnlyList<ParcelAgentOption>? agents = null;
            if (_presenter.CanShowAdminParcelActions)
            {
                var agentsResult = await _presenter.ListActiveAgentsAsync();
                if (!agentsResult.Ok || agentsResult.Value is null)
                {
                    ShowActionMessage(agentsResult.Message);
                    return;
                }
                agents = agentsResult.Value;
            }

            var geoJson = ParcelGeometry.BuildPolygonGeoJson(args.Points);
            var areaSqm = ParcelGeometry.ComputeAreaSqm(args.Points);
            using var dialog = new ParcelDialog(
                ownersResult.Value,
                agents,
                null,
                areaSqm,
                geoJson,
                null,
                null)
            {
                CreateOwnerHandler = _presenter.CreateOwnerAsync
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.CreateRequest is not { } request)
                return;

            var result = await _presenter.SaveDrawnParcelAsync(request, "polygon", args.Points);
            ShowServiceResult(result.Ok, result.Message);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowActionMessage($"The parcel could not be created. {ex.Message}");
        }
        finally
        {
            _savingGeometry = false;
            ResetMapModeUi();
        }
    }

    private async Task HandleGeometryEditCompleteAsync(ParcelGeometryEventArgs args)
    {
        if (_presenter is null || args.ParcelId is not { } parcelId)
            return;

        _savingGeometry = true;
        UpdateMapActions();
        try
        {
            var validation = ParcelGeometry.Validate(args.Kind, args.Points);
            if (!validation.Ok)
            {
                ShowActionMessage(validation.Message);
                return;
            }

            var result = await _presenter.SaveEditedGeometryAsync(parcelId, args.Kind, args.Points);
            ShowServiceResult(result.Ok, result.Message);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowActionMessage($"The parcel shape could not be saved. {ex.Message}");
        }
        finally
        {
            _savingGeometry = false;
            ResetMapModeUi();
        }
    }

    private async Task EditDetailsAsync()
    {
        if (_presenter is null || _currentParcel is not { } parcel)
            return;

        var permission = _presenter.GetEditPermission(parcel.Id);
        if (!permission.Ok)
        {
            ShowActionMessage(permission.Message);
            return;
        }

        try
        {
            var ownersResult = await _presenter.ListOwnersAsync();
            if (IsDisposed)
                return;
            if (!ownersResult.Ok || ownersResult.Value is null)
            {
                ShowActionMessage(ownersResult.Message);
                return;
            }

            using var dialog = new ParcelDialog(
                ownersResult.Value, null, parcel, null, null, null, null)
            {
                CreateOwnerHandler = _presenter.CreateOwnerAsync
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.UpdateRequest is not { } request)
                return;

            var result = await _presenter.UpdateParcelAsync(request);
            ShowServiceResult(result.Ok, result.Message);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowActionMessage($"The parcel details could not be saved. {ex.Message}");
        }
    }

    private async Task ChangePriceAsync()
    {
        if (_presenter is null || _currentParcel is not { } parcel)
            return;
        var permission = _presenter.CanShowAdminParcelActions;
        if (!permission)
        {
            ShowActionMessage("Only the Tenant Admin can change parcel prices.");
            return;
        }

        using var dialog = new ChangePriceDialog(parcel.Id, parcel.Price, parcel.ReservationFee);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Request is not { } request)
            return;
        try
        {
            var result = await _presenter.ChangeParcelPriceAsync(request);
            ShowServiceResult(result.Ok, result.Message);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowActionMessage($"The parcel price could not be saved. {ex.Message}");
        }
    }

    private async Task ReassignAsync()
    {
        if (_presenter is null || _currentParcel is not { } parcel)
            return;
        if (!_presenter.CanShowReassign)
        {
            ShowActionMessage("Only a Tenant Admin or Branch Manager can reassign parcels.");
            return;
        }

        try
        {
            var agentsResult = await _presenter.ListActiveAgentsAsync();
            if (IsDisposed)
                return;
            if (!agentsResult.Ok || agentsResult.Value is null)
            {
                ShowActionMessage(agentsResult.Message);
                return;
            }
            if (agentsResult.Value.Count == 0)
            {
                ShowActionMessage("There are no active Agents to assign.");
                return;
            }

            using var dialog = new ReassignDialog(parcel.Id, agentsResult.Value, parcel.AssignedStaffId);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Request is not { } request)
                return;
            var result = await _presenter.ReassignParcelAsync(request);
            ShowServiceResult(result.Ok, result.Message);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowActionMessage($"The parcel could not be reassigned. {ex.Message}");
        }
    }

    private async Task ArchiveAsync()
    {
        if (_presenter is null || _currentParcel is not { } parcel)
            return;
        if (!_presenter.CanShowAdminParcelActions)
        {
            ShowActionMessage("Only the Tenant Admin can archive parcels.");
            return;
        }

        if (MessageBox.Show(
                FindForm(),
                $"Archive \"{parcel.Label}\"? This is a soft delete; its label remains reserved.",
                "Archive parcel",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            var result = await _presenter.ArchiveParcelAsync(parcel.Id);
            ShowServiceResult(result.Ok, result.Message);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowActionMessage($"The parcel could not be archived. {ex.Message}");
        }
    }

    private void ShowServiceResult(bool ok, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;
        if (ok)
            ShowTransientStatus(message);
        else
            ShowActionMessage(message);
    }

    private void ShowTransientStatus(string message)
    {
        if (IsDisposed)
            return;

        lblMapStatus.Text = message;
        lblMapStatus.Visible = true;
        transientStatusTimer.Stop();
        transientStatusTimer.Start();
    }

    private void ClearTransientStatus()
    {
        if (IsDisposed)
            return;

        transientStatusTimer.Stop();
        ShowArchiveNote(_archiveNote);
    }

    private void ResetMapModeUi()
    {
        if (IsDisposed)
            return;

        _mapMode = "none";
        _modeVertexCount = 0;
        UpdateMapActions();
    }

    private void ShowActionMessage(string message)
    {
        if (!IsDisposed)
            MessageBox.Show(FindForm(), message, "WayPlot CRM", MessageBoxButtons.OK,
                MessageBoxIcon.Information);
    }

    private async Task OpenLeadFileAsync()
    {
        if (listLeads.SelectedItems.Count == 0 ||
            listLeads.SelectedItems[0].Tag is not Guid leadId)
            return;

        await OpenLeadFileAsync(leadId);
    }

    /// <summary>Opens one lead's file by id, so a hand-off from another screen needs no selection.</summary>
    public async Task OpenLeadFileAsync(Guid leadId)
    {
        if (_presenter is null) return;

        var result = await _presenter.GetLeadFileAsync(leadId);
        if (IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            MessageBox.Show(FindForm(), result.Message, "WayPlot CRM", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new LeadFileDialog(result.Value)
        {
            MoveHandler = _presenter.MoveStageAsync,
            LoadHandler = _presenter.GetLeadFileAsync,
            LeadSearchHandler = _presenter.SearchLeadsAsync,
            InteractionSaveHandler = _presenter.LogInteractionAsync,
            AllowedMovesHandler = _presenter.GetAllowedMovesAsync,
            DealCandidatesHandler = _presenter.GetDealCandidatesAsync,
            RequestClosedHandler = _presenter.RequestClosedAsync
        };
        dialog.ConfigureMutationActions(
            _presenter.CanMutateLeads,
            _presenter.CanMutateLeads,
            _presenter.MutationUnavailableReason);
        await dialog.ConfigureStageActionsAsync(
            result.Value.Id,
            _presenter.CanMutateLeads,
            _presenter.CurrentUser.ReadOnly,
            _presenter.MutationUnavailableReason);
        if (IsDisposed) return;
        dialog.ShowDialog(FindForm());
    }

    private void SetFact(int index, string? text) =>
        _factValues[index].Text = string.IsNullOrWhiteSpace(text) ? "—" : text;

    private static string Peso(decimal amount) => "₱" + amount.ToString("N0", CultureInfo.InvariantCulture);

    private static string InspectorWidthPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WayPlot",
        "parcel-map.settings");

    private int CurrentDeviceDpi => DeviceDpi > 0 ? DeviceDpi : 96;

    private ParcelSplitMetrics SplitMetrics(int preferredWidth) =>
        ParcelMapPresentation.ClampSplit(
            layoutMain.ClientSize.Width,
            layoutMain.SplitterWidth,
            CurrentDeviceDpi,
            preferredWidth);

    private void LoadInspectorWidth()
    {
        _settingsLoaded = true;
        try
        {
            if (File.Exists(InspectorWidthPath)
                && int.TryParse(File.ReadAllText(InspectorWidthPath), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out var storedWidth))
            {
                // The file remains DEVICE pixels in the original invariant-integer format.
                // It is shared with other panes, so clamp what this screen uses without rewriting it here.
                _preferredInspectorWidth = SplitMetrics(storedWidth).PanelWidth;
            }
        }
        catch (IOException ex)
        {
            ShowSettingsWarning(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowSettingsWarning(ex.Message);
        }
    }

    private void ApplySplitBounds(bool moveSplitter)
    {
        if (IsDisposed)
            return;

        var metrics = SplitMetrics(_preferredInspectorWidth);
        layoutMain.Panel1MinSize = metrics.MinMapWidth;
        layoutMain.Panel2MinSize = metrics.EffectiveMinPanelWidth;

        if (!moveSplitter || layoutMain.Panel2Collapsed || metrics.MaxPanelWidth <= 0)
            return;

        if (layoutMain.SplitterDistance != metrics.SplitterDistance)
            layoutMain.SplitterDistance = metrics.SplitterDistance;
    }

    private void SaveInspectorWidth()
    {
        if (!_settingsLoaded || layoutMain.Panel2Collapsed || IsDisposed || _applyingSplitterLayout)
            return;

        var currentWidth = layoutMain.ClientSize.Width - layoutMain.SplitterDistance - layoutMain.SplitterWidth;
        var metrics = SplitMetrics(currentWidth);
        if (metrics.MaxPanelWidth <= 0)
            return;

        _preferredInspectorWidth = metrics.PanelWidth;
        if (metrics.PanelWidth != currentWidth)
        {
            _applyingSplitterLayout = true;
            try
            {
                layoutMain.SplitterDistance = metrics.SplitterDistance;
            }
            finally
            {
                _applyingSplitterLayout = false;
            }
        }

        try
        {
            var path = InspectorWidthPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, metrics.PanelWidth.ToString(CultureInfo.InvariantCulture));
        }
        catch (IOException ex)
        {
            ShowSettingsWarning(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowSettingsWarning(ex.Message);
        }
    }

    private void ShowSettingsWarning(string reason)
    {
        if (_settingsWarningShown || IsDisposed)
            return;
        _settingsWarningShown = true;
        MessageBox.Show(
            FindForm(),
            $"The parcel map panel width could not be saved or loaded. {reason}",
            "WayPlot CRM",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}
