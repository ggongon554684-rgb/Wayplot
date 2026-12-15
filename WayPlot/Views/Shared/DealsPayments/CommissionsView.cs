using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.DealsPayments;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;
using WayPlot.Views.Admin.DealsPayments;
using WayPlot.Views.Shared.Common;

namespace WayPlot.Views.Shared.DealsPayments;

/// <summary>
/// Commissions as one bento page: tenant tiles, one card per recipient for the Tenant Admin, a
/// selected-recipient detail card and a styled payout grid. All role and permission decisions come
/// from CommissionsPresenter; this view only turns them into visible/muted controls (S6).
/// </summary>
public partial class CommissionsView : UserControl, ICommissionsView, IScreenView
{
    private static readonly CultureInfo PesoCulture = CultureInfo.GetCultureInfo("en-PH");

    private readonly List<Control> _extensionControls = [];
    private readonly List<SummaryTile> _extensionTiles = [];
    private readonly List<RecipientCardControl> _recipientCards = [];
    private CommissionsPresenter? _presenter;
    private IReadOnlyList<PayoutListItem> _payouts = Array.Empty<PayoutListItem>();
    private IReadOnlyList<CommissionRecipient> _cardData = Array.Empty<CommissionRecipient>();
    private IReadOnlyList<BranchListItem> _branches = Array.Empty<BranchListItem>();
    private readonly Label _lblBranch = new()
    {
        AutoSize = true,
        Text = "Branch",
        Font = Theme.Small,
        ForeColor = Theme.Muted,
        Margin = new Padding(Theme.SpaceSm, Theme.SpaceXs, Theme.SpaceXs, 0),
        UseMnemonic = false,
        Visible = false
    };
    private readonly ComboBox _cboBranch = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.Body,
        Width = 150,
        Margin = new Padding(0, 0, Theme.SpaceSm, 0),
        AccessibleName = "Filter commissions by branch",
        Visible = false
    };
    private bool _suppressBranchChange;
    private string _selectedRecipientName = CommissionPresentation.AllRecipientsName;
    private bool _onLoadFired;
    private bool _initialLoadStarted;

    public CommissionsView()
    {
        InitializeComponent();
        ApplyTheme();

        btnRules.Click += (_, _) => AsyncUiEvent.Run(this, OpenRulesAsync, "Could not open commission rules. Try again.");
        btnCompanyProfile.Click += (_, _) => AsyncUiEvent.Run(this, OpenCompanyProfileAsync, "Could not open the company profile. Try again.");
        // Approvals for individual payouts happen in the grid's Action column; the Review screen
        // remains the queue that also marks approved payouts as paid.
        screen.Grid.CellPainting += StatusCellPainting;
        screen.Grid.CellPainting += ActionCellPainting;
        screen.Grid.CellClick += ActionCellClick;
        screen.Grid.Resize += (_, _) => FitColumns();
        screen.SearchChanged += (_, _) => BindGrid();
        _cboBranch.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressBranchChange) return;
            RenderTiles();
            RenderCards();
            RenderDetail();
            BindGrid();
        };
        screen.FiltersPanel.Controls.Add(_lblBranch);
        screen.FiltersPanel.Controls.Add(_cboBranch);
        screen.ErrorRetry = () => AsyncUiEvent.Run(this, ReloadAsync, "Could not load commissions. Try again.");
        screen.SetEmptyAction("Refresh", () => AsyncUiEvent.Run(this, ReloadAsync, "Could not load commissions. Try again."));

        LayoutTiles();
        FitColumns();
    }

    /// <summary>The shell shows this in the top bar; the page itself has no title label.</summary>
    public string Title => "Commissions & referral bonuses";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CommissionsPresenter? Presenter
    {
        set
        {
            _presenter = value;
            ConfigureBranchFilterVisibility();
            ApplyPermissionState();
            ApplyExtensionSlots(Guid.Empty);
            RenderCards();
            RenderDetail();
            UpdateActions();
            // OnLoad can run before the presenter is handed over; start the one-time load either way.
            if (_onLoadFired && value is not null)
                _ = EnsureInitialLoadAsync();
        }
    }

    protected override async void OnLoad(EventArgs e)
    {
        try
        {
            _onLoadFired = true;
            base.OnLoad(e);
            if (DesignMode) return;
            await EnsureInitialLoadAsync();
        }
        catch (Exception)
        {
            if (!IsDisposed) ShowStatus("Could not load commissions. Try again.", true);
        }
    }

    /// <summary>
    /// Runs the first load once, whether the presenter arrived before or after this view's handle
    /// was created. WinsForms raises OnLoad on handle creation, which can precede the setter.
    /// </summary>
    private async Task EnsureInitialLoadAsync()
    {
        if (_initialLoadStarted || _presenter is null || DesignMode || IsDisposed) return;
        _initialLoadStarted = true;
        try
        {
            await LoadBranchesAsync();
            await _presenter.LoadAsync();
        }
        catch
        {
            if (!IsDisposed) ShowStatus("Could not load commissions. Try again.", true);
        }
    }

    private Task ReloadAsync() => _presenter?.LoadAsync() ?? Task.CompletedTask;

    /// <summary>
    /// Derived from the existing presenter action map. No new role comparison is made in the view.
    /// </summary>
    private bool IsTenantAdmin => _presenter?.GetActionStates(null).ManageRules.Visible == true;

    private void ApplyTheme()
    {
        BackColor = Theme.Canvas;
        screen.SubtitleLabel.Font = Theme.Small;
        screen.SubtitleLabel.ForeColor = Theme.TextMuted;
        Theme.StyleGrid(screen.Grid);
        screen.Grid.ReadOnly = true;
        screen.Grid.RowHeadersVisible = false;
        screen.Grid.MultiSelect = false;
        screen.Grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        actionToolTip.SetToolTip(tilePending, CommissionFigures.PendingTooltip);
        actionToolTip.SetToolTip(tilePaid, CommissionFigures.PaidTooltip);
        UpdateActions();
    }

    // --------------------------------------------------------------- data and states

    public void ShowPayouts(IReadOnlyList<PayoutListItem> payouts)
    {
        if (IsDisposed) return;
        _payouts = payouts;
        RenderTiles();
        RenderCards();
        RenderDetail();
        BindGrid();
        ApplyExtensionSlots(Guid.Empty);
        screen.SetState(payouts.Count == 0 ? ViewState.Empty : ViewState.Content,
            payouts.Count == 0 ? "No commissions or referral bonuses yet." : null);
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        screen.SubtitleLabel.Text = text;
        screen.SubtitleLabel.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
        if (isError)
        {
            screen.SetError(text);
            return;
        }
        if (text.StartsWith("Loading", StringComparison.OrdinalIgnoreCase))
        {
            screen.SetState(ViewState.Loading, text);
            return;
        }
        if (text.StartsWith("No ", StringComparison.Ordinal) && _payouts.Count == 0)
            screen.SetState(ViewState.Empty, text);
        else if (screen.State == ViewState.Loading)
            screen.SetState(ViewState.Content);
    }

    private IReadOnlyList<PayoutListItem> BranchScopedPayouts()
    {
        var branchId = SelectedBranchId;
        return branchId is null
            ? _payouts
            : _payouts.Where(item => item.BranchId == branchId).ToList();
    }

    private void RenderTiles()
    {
        var figures = CommissionPresentation.Figures(BranchScopedPayouts());
        tilePending.Value = Peso(figures.PendingSum);
        tilePending.Secondary = $"{figures.PendingCount} pending";
        tilePaid.Value = Peso(figures.PaidSum);
        tilePaid.Secondary = figures.PaidNeedsReviewCount == 0
            ? $"{figures.PaidCount} paid"
            : $"{figures.PaidCount} paid · {figures.PaidNeedsReviewCount} paid — review";
    }

    /// <summary>
    /// Agents receive only their own rows from the service, so their screen shows no recipient
    /// cards at all. The Tenant Admin gets one card per name plus the "All recipients" total.
    /// </summary>
    private void RenderCards()
    {
        recipientGrid.Clear();
        _recipientCards.Clear();
        _cardData = Array.Empty<CommissionRecipient>();
        recipientGrid.Visible = IsTenantAdmin;
        if (!IsTenantAdmin)
        {
            _selectedRecipientName = CommissionPresentation.AllRecipientsName;
            RenderDetail();
            BindGrid();
            return;
        }

        _cardData = CommissionPresentation.Cards(BranchScopedPayouts());
        for (var index = 0; index < _cardData.Count; index++)
        {
            var data = _cardData[index];
            var card = new RecipientCardControl
            {
                PersonName = data.Name,
                Caption = data.Caption,
                PaidValue = Peso(data.Figures.PaidSum),
                PendingValue = Peso(data.Figures.PendingSum),
                CountsText = $"{data.Rows.Count} payouts · {data.Figures.PendingCount} pending",
                WarningCount = data.Figures.PaidNeedsReviewCount,
                Tag = data.Name
            };
            var cardIndex = index;
            card.Activated += (_, _) => SelectRecipient(data.Name);
            card.KeyDown += (_, e) => NavigateCards(cardIndex, e);
            recipientGrid.AddCard(card);
            _recipientCards.Add(card);
        }

        if (_cardData.All(item => item.Name != _selectedRecipientName))
            _selectedRecipientName = CommissionPresentation.AllRecipientsName;
        UpdateCardSelection();
    }

    private void UpdateCardSelection()
    {
        foreach (var card in _recipientCards)
            card.Selected = Equals(card.Tag, _selectedRecipientName);
    }

    /// <summary>Clicking the selected card returns to "All recipients".</summary>
    private void SelectRecipient(string name)
    {
        _selectedRecipientName = Equals(_selectedRecipientName, name)
            ? CommissionPresentation.AllRecipientsName
            : name;
        UpdateCardSelection();
        RenderDetail();
        BindGrid();
        UpdateActions();
    }

    private void NavigateCards(int index, KeyEventArgs e)
    {
        if (_recipientCards.Count == 0) return;
        var delta = e.KeyCode switch
        {
            Keys.Left or Keys.Up => -1,
            Keys.Right or Keys.Down => 1,
            _ => 0
        };
        if (delta == 0) return;
        var next = (index + delta + _recipientCards.Count) % _recipientCards.Count;
        _recipientCards[next].Focus();
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private CommissionRecipient? SelectedRecipient =>
        _cardData.FirstOrDefault(item => item.Name == _selectedRecipientName);

    /// <summary>
    /// One compact card replaces the old card plus two duplicate figure tiles. The recipient name,
    /// its role caption and the payout counts already sit on the selected card, so this card only
    /// repeats the two totals the cards show in smaller type.
    /// </summary>
    private void RenderDetail()
    {
        detailSection.Clear();
        var selected = SelectedRecipient;
        if (selected is null)
        {
            detailSection.AddRow("Recipient", "Select a recipient card to see its figures.");
            return;
        }

        detailSection.AddRow("Recipient", $"{selected.Name} · {selected.Caption}");
        detailSection.AddRow("Pending",
            $"{Peso(selected.Figures.PendingSum)} · {selected.Figures.PendingCount} pending");
        detailSection.AddRow("Paid",
            $"{Peso(selected.Figures.PaidSum)} · {selected.Figures.PaidCount} paid");
        if (selected.Figures.PaidNeedsReviewCount > 0)
        {
            var pill = new StatusPill();
            pill.SetStatus("CommissionStatus", "PaidNeedsReview",
                $"{selected.Figures.PaidNeedsReviewCount} paid — review");
            detailSection.AddRow("Needs review", pill);
        }
    }


    private void BindGrid()
    {
        if (IsDisposed) return;
        var rows = SelectedRecipient?.Rows ?? BranchScopedPayouts();
        var search = screen.SearchText;
        var shown = string.IsNullOrWhiteSpace(search)
            ? rows
            : rows.Where(item => item.ContactName.Contains(search, StringComparison.OrdinalIgnoreCase)
                                 || item.ParcelLabel.Contains(search, StringComparison.OrdinalIgnoreCase)
                                 || item.RecipientName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

        screen.Grid.Rows.Clear();
        foreach (var payout in shown)
        {
            var row = screen.Grid.Rows.Add(
                EnumText.Pretty(payout.Kind),
                payout.ContactName,
                payout.ParcelLabel,
                Peso(payout.Amount),
                StatusText(payout),
                ShortDate(payout.CreatedAtUtc),
                payout.PaidAtUtc is { } paid ? ShortDate(paid) : "—");
            screen.Grid.Rows[row].Tag = payout;
            var actionCell = screen.Grid.Rows[row].Cells[screen.Grid.Columns.IndexOf(colAction)];
            var approve = _presenter?.GetActionStates(payout).Approve;
            actionCell.Value = payout.Status == CommissionStatus.Pending ? "Approve" : string.Empty;
            actionCell.ToolTipText = payout.Status != CommissionStatus.Pending
                ? "Only a pending payout can be approved."
                : approve?.DisabledReason ?? "Approve this payout.";
        }
        FitColumns();
        UpdateActions();
    }

    private static string StatusText(PayoutListItem payout) =>
        payout.Status == CommissionStatus.PaidNeedsReview
            ? "Paid — review"
            : EnumText.Pretty(payout.Status);

    private void StatusCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != screen.Grid.Columns.IndexOf(colStatus)) return;
        if (screen.Grid.Rows[e.RowIndex].Tag is not PayoutListItem payout || e.Graphics is not { } graphics) return;

        e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground);
        var bounds = new Rectangle(e.CellBounds.Left + Theme.SpaceXs, e.CellBounds.Top + 3,
            e.CellBounds.Width - Theme.SpaceXs * 2, LogicalToDeviceUnits(22));
        StatusPill.DrawStatusPill(graphics, bounds, "CommissionStatus", payout.Status.ToString(),
            StatusText(payout), Theme.Small);
        e.Handled = true;
    }

    private void ActionCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != screen.Grid.Columns.IndexOf(colAction)) return;
        if (e.Graphics is not { } graphics) return;

        e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground);
        if (screen.Grid.Rows[e.RowIndex].Tag is PayoutListItem payout &&
            payout.Status == CommissionStatus.Pending)
        {
            var enabled = _presenter?.GetActionStates(payout).Approve.Enabled == true;
            var bounds = new Rectangle(
                e.CellBounds.Left + LogicalToDeviceUnits(Theme.SpaceSm), e.CellBounds.Top,
                e.CellBounds.Width - LogicalToDeviceUnits(Theme.SpaceSm), e.CellBounds.Height);
            TextRenderer.DrawText(graphics, "Approve", Theme.BodyBold, bounds,
                enabled ? Theme.Primary : Theme.DisabledText,
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        e.Handled = true;
    }

    /// <summary>
    /// Approves one pending payout from its row. The same presenter action and the same availability
    /// rules as the Review screen are used, so a blocked payout explains itself instead of opening a
    /// dialog that would fail.
    /// </summary>
    private void ActionCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != screen.Grid.Columns.IndexOf(colAction)) return;
        if (screen.Grid.Rows[e.RowIndex].Tag is not PayoutListItem payout) return;
        if (payout.Status != CommissionStatus.Pending) return;

        var approve = _presenter?.GetActionStates(payout).Approve;
        if (approve?.Enabled != true)
        {
            if (!string.IsNullOrWhiteSpace(approve?.DisabledReason))
                ShowStatus(approve!.DisabledReason!, true);
            return;
        }
        AsyncUiEvent.Run(this, () => ApproveAsync(payout), "Could not approve the payout. Try again.");
    }

    private async Task ApproveAsync(PayoutListItem payout)
    {
        var presenter = _presenter;
        if (presenter is null) return;

        if (MessageBox.Show(FindForm(), "Approve this payout?", "Approve payout",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var result = await presenter.ApproveAsync(payout);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }
        await presenter.LoadAsync(result.Message);
    }

    // --------------------------------------------------------------- action availability

    private void UpdateActions()
    {
        colAction.Visible = IsTenantAdmin;
        var hidden = new CommissionActionAvailability(false, false, null);
        var actions = _presenter?.GetActionStates(null)
            ?? new CommissionActionStates(hidden, hidden, hidden);
        var readOnly = _presenter?.IsWorkspaceReadOnly ?? false;
        var companyAllowed = _presenter?.CanReadCompanyProfile == true;

        Apply(btnRules, CommissionActionPresentation.ManageRules(
            actions.ManageRules.Visible, actions.ManageRules.Enabled,
            actions.ManageRules.DisabledReason, readOnly));
        Apply(btnCompanyProfile, CommissionActionPresentation.CompanyProfile(
            companyAllowed, companyAllowed, null, readOnly));
        screen.RefreshFilterLayout();
    }

    private void Apply(System.Windows.Forms.Button button, CommissionActionView view)
    {
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(button, view.Visible, view.Enabled, view.Reason, ButtonKind.Secondary)],
            actionToolTip);
    }

    private void ApplyPermissionState()
    {
        LayoutTiles();
    }

    // ---------------------------------------------------------------- extension slots

    /// <summary>
    /// Commissions have no single selected record id: the payout grid is a tenant- or agent-scoped
    /// list. Both hosted slots therefore receive the Guid.Empty sentinel, which is stamped on each
    /// contributed control's Tag and documented in UI_EXTENSION_GUIDE.md.
    /// </summary>
    private void ApplyExtensionSlots(Guid recordId)
    {
        ClearExtensionControls();
        if (_presenter?.CurrentUser is not { } user || _presenter.Features is not { } features)
        {
            LayoutTiles();
            return;
        }

        foreach (var item in ScreenExtensions.Resolve(SlotKeys.CommissionsFilters, user, features))
        {
            if (item.Factory() is not FilterContribution filter) continue;
            var button = new StyledButton
            {
                Text = filter.Text,
                Kind = filter.Kind,
                Margin = Padding.Empty,
                Tag = recordId
            };
            button.Click += (_, _) => filter.Click();
            screen.FiltersPanel.Controls.Add(button);
            _extensionControls.Add(button);
            MuteButton(button, item);
        }

        foreach (var item in ScreenExtensions.Resolve(SlotKeys.CommissionsTiles, user, features))
        {
            if (item.Factory() is not TileContribution tile) continue;
            var muted = item.Visibility == ModuleVisibility.Muted;
            var reason = string.IsNullOrWhiteSpace(item.Reason)
                ? "Not available for this workspace."
                : item.Reason;
            var summary = new SummaryTile
            {
                Label = tile.Label,
                Value = muted ? "—" : tile.Value(),
                Tag = recordId,
                Dock = DockStyle.Fill
            };
            if (muted)
            {
                summary.Secondary = reason;
                summary.Enabled = false;
                summary.AccessibleName = $"{tile.Label}: {reason}";
                actionToolTip.SetToolTip(summary, reason);
            }
            _extensionTiles.Add(summary);
        }

        LayoutTiles();
    }

    private void MuteButton(StyledButton button, ResolvedScreenExtension item)
    {
        if (item.Visibility == ModuleVisibility.Visible) return;
        button.Enabled = false;
        button.BackColor = Theme.DisabledBack;
        button.ForeColor = Theme.DisabledText;
        var reason = string.IsNullOrWhiteSpace(item.Reason)
            ? "Not available for this workspace."
            : item.Reason;
        actionToolTip.SetToolTip(button, reason);
    }

    private void ClearExtensionControls()
    {
        foreach (var control in _extensionControls)
        {
            control.Parent?.Controls.Remove(control);
            control.Dispose();
        }
        _extensionControls.Clear();
        foreach (var tile in _extensionTiles)
        {
            tile.Parent?.Controls.Remove(tile);
            tile.Dispose();
        }
        _extensionTiles.Clear();
    }

    /// <summary>
    /// Rebuilds the single tiles row. With no registered contribution the row holds only the
    /// native Pending tile or Pending and Paid tiles for the Tenant Admin,
    /// so an empty slot adds no control, column or gap (S15).
    /// </summary>
    private void LayoutTiles()
    {
        if (IsDisposed) return;
        tiles.SuspendLayout();
        tiles.Controls.Clear();
        var admin = IsTenantAdmin;
        var count = (admin ? 2 : 1) + _extensionTiles.Count;
        tilePaid.Visible = admin;
        tiles.ColumnCount = count;
        tiles.ColumnStyles.Clear();
        for (var index = 0; index < count; index++)
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / count));
        tiles.Controls.Add(tilePending, 0, 0);
        var next = 1;
        if (admin)
        {
            tiles.Controls.Add(tilePaid, next, 0);
            next++;
        }
        foreach (var tile in _extensionTiles)
            tiles.Controls.Add(tile, next++, 0);
        tiles.ResumeLayout(true);
    }

    private void FitColumns()
    {
        colPayout.Width = LogicalToDeviceUnits(120);
        colContact.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        colParcel.Width = LogicalToDeviceUnits(120);
        colAmount.Width = LogicalToDeviceUnits(110);
        colAmount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        colAmount.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        colStatus.Width = LogicalToDeviceUnits(120);
        // A date is wider than its header ("Nov 24, 2026 5:00 PM" vs "Created"). DisplayedCells
        // measured only the header while the grid was hidden, so both columns elided to
        // "Nov 24, …"; AllCells measures every cell and needs no visible grid.
        colCreated.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        colPaid.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        colAction.Width = LogicalToDeviceUnits(96);
    }

    // ------------------------------------------------------------------- dialog handlers

    private async Task OpenRulesAsync()
    {
        var presenter = _presenter;
        if (presenter is null) return;
        try
        {
            var result = await presenter.GetRulesAsync();
            if (IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                ShowStatus(result.Message, true);
                return;
            }
            var targetResult = await presenter.GetOverrideTargetsAsync();
            if (IsDisposed) return;
            if (!targetResult.Ok || targetResult.Value is null)
            {
                ShowStatus(targetResult.Message, true);
                return;
            }

            using var dialog = new CommissionRulesDialog
            {
                Targets = targetResult.Value,
                Rules = result.Value,
                HasBranching = presenter.HasBranching,
                SaveHandler = presenter.SaveRulesAsync
            };
            if (dialog.ShowDialog(FindForm()) == DialogResult.OK && dialog.Result is { } saved && saved.Ok)
                await presenter.LoadAsync(saved.Message);
        }
        catch (Exception)
        {
            if (!IsDisposed) ShowStatus("Commission rules could not be opened. Try again.", true);
        }
    }

    private async Task OpenCompanyProfileAsync()
    {
        var presenter = _presenter;
        if (presenter is null) return;
        try
        {
            var result = await presenter.GetCompanyProfileAsync();
            if (IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                ShowStatus(result.Message, true);
                return;
            }

            using var dialog = new CompanyProfileDialog
            {
                Profile = result.Value,
                IsReadOnly = !presenter.CanEditCompanyProfile,
                SaveHandler = presenter.SaveCompanyProfileAsync
            };
            if (dialog.ShowDialog(FindForm()) == DialogResult.OK && dialog.Result is { Ok: true } saved)
                ShowStatus(saved.Message, false);
        }
        catch (Exception)
        {
            if (!IsDisposed) ShowStatus("The company profile could not be opened. Try again.", true);
        }
    }

    // ---------------------------------------------------------------------------- helpers

    private Guid? SelectedBranchId =>
        _cboBranch.Visible && _cboBranch.SelectedItem is BranchChoice choice && choice.Id != Guid.Empty
            ? choice.Id : null;

    private void ConfigureBranchFilterVisibility()
    {
        var show = _presenter is { IsAdmin: true, HasBranching: true };
        _lblBranch.Visible = show;
        _cboBranch.Visible = show;
        screen.RefreshFilterLayout();
    }

    private async Task LoadBranchesAsync()
    {
        if (_presenter is not { IsAdmin: true, HasBranching: true }) return;
        var result = await _presenter.ListBranchesAsync();
        if (IsDisposed || !result.Ok || result.Value is null) return;
        _branches = result.Value;
        _suppressBranchChange = true;
        try
        {
            _cboBranch.Items.Clear();
            _cboBranch.Items.Add(new BranchChoice(Guid.Empty, "All branches"));
            foreach (var branch in _branches)
                _cboBranch.Items.Add(new BranchChoice(branch.Id, branch.Name));
            _cboBranch.SelectedIndex = 0;
        }
        finally
        {
            _suppressBranchChange = false;
        }
        ConfigureBranchFilterVisibility();
    }

    private sealed record BranchChoice(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }

    private static string ShortDate(DateTime value) =>
        value.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture);

    private static string Peso(decimal amount) => "₱" + amount.ToString("N2", PesoCulture);
}
