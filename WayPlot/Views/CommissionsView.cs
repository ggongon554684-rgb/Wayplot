using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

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
    private string _selectedRecipientName = CommissionPresentation.AllRecipientsName;

    public CommissionsView()
    {
        InitializeComponent();
        ApplyTheme();

        btnRules.Click += (_, _) => AsyncUiEvent.Run(this, OpenRulesAsync, "Could not open commission rules. Try again.");
        btnCompanyProfile.Click += (_, _) => AsyncUiEvent.Run(this, OpenCompanyProfileAsync, "Could not open the company profile. Try again.");
        btnApprove.Click += (_, _) => AsyncUiEvent.Run(this, ApproveAsync, "Could not approve the payout. Try again.");
        btnMarkPaid.Click += (_, _) => AsyncUiEvent.Run(this, MarkPaidAsync, "Could not mark the payout as paid. Try again.");
        screen.Grid.SelectionChanged += (_, _) => UpdateActions();
        screen.Grid.CellPainting += StatusCellPainting;
        screen.Grid.Resize += (_, _) => FitColumns();
        screen.SearchChanged += (_, _) => BindGrid();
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
            ApplyPermissionState();
            ApplyExtensionSlots(Guid.Empty);
            RenderCards();
            RenderDetail();
            UpdateActions();
        }
    }

    protected override async void OnLoad(EventArgs e)
    {
        try
        {
            base.OnLoad(e);
            if (DesignMode || _presenter is null) return;
            await _presenter.LoadAsync();
        }
        catch (Exception)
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
        actionToolTip.SetToolTip(tilePending, CommissionFigures.PendingTooltip);
        actionToolTip.SetToolTip(tileCurrent, CommissionFigures.CurrentTooltip);
        actionToolTip.SetToolTip(tilePaid, CommissionFigures.PaidTooltip);
        actionToolTip.SetToolTip(tileDetailCurrent, CommissionFigures.CurrentTooltip);
        actionToolTip.SetToolTip(tileDetailPending, CommissionFigures.PendingTooltip);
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

    private void RenderTiles()
    {
        var figures = CommissionPresentation.Figures(_payouts);
        tilePending.Value = Peso(figures.PendingSum);
        tilePending.Secondary = $"{figures.PendingCount} pending";
        tileCurrent.Value = Peso(figures.CurrentSum);
        tileCurrent.Secondary = "Approved + Paid";
        tilePaid.Value = Peso(figures.PaidSum);
        tilePaid.Secondary = $"{figures.PaidNeedsReviewCount} paid — review";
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

        _cardData = CommissionPresentation.Cards(_payouts);
        for (var index = 0; index < _cardData.Count; index++)
        {
            var data = _cardData[index];
            var card = new RecipientCardControl
            {
                PersonName = data.Name,
                Caption = data.Caption,
                CurrentValue = Peso(data.Figures.CurrentSum),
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

    private void RenderDetail()
    {
        detailSection.Clear();
        var selected = SelectedRecipient;
        if (selected is null)
        {
            tileDetailCurrent.Value = "—";
            tileDetailPending.Value = "—";
            return;
        }

        detailSection.AddRow("Recipient", selected.Name);
        detailSection.AddRow("Recipient type", selected.Caption);
        detailSection.AddRow("Payouts", selected.Rows.Count.ToString(CultureInfo.InvariantCulture));
        detailSection.AddRow("Pending payouts", selected.Figures.PendingCount.ToString(CultureInfo.InvariantCulture));
        if (selected.Figures.PaidNeedsReviewCount > 0)
        {
            var pill = new StatusPill();
            pill.SetStatus("CommissionStatus", "PaidNeedsReview",
                $"{selected.Figures.PaidNeedsReviewCount} paid — review");
            detailSection.AddRow("Needs review", pill);
        }
        tileDetailCurrent.Value = Peso(selected.Figures.CurrentSum);
        tileDetailPending.Value = Peso(selected.Figures.PendingSum);
    }

    private void BindGrid()
    {
        if (IsDisposed) return;
        var rows = SelectedRecipient?.Rows ?? _payouts;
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

    // --------------------------------------------------------------- action availability

    private PayoutListItem? SelectedPayout =>
        screen.Grid.CurrentRow?.Tag as PayoutListItem;

    private void UpdateActions()
    {
        var hidden = new CommissionActionAvailability(false, false, null);
        var actions = _presenter?.GetActionStates(SelectedPayout)
            ?? new CommissionActionStates(hidden, hidden, hidden);
        var readOnly = _presenter?.IsWorkspaceReadOnly ?? false;
        var companyAllowed = _presenter?.CanReadCompanyProfile == true;

        Apply(btnRules, CommissionActionPresentation.ManageRules(
            actions.ManageRules.Visible, actions.ManageRules.Enabled,
            actions.ManageRules.DisabledReason, readOnly));
        Apply(btnCompanyProfile, CommissionActionPresentation.CompanyProfile(
            companyAllowed, companyAllowed, null, readOnly));
        Apply(btnApprove, CommissionActionPresentation.Approve(
            actions.Approve.Visible, actions.Approve.Enabled,
            actions.Approve.DisabledReason, readOnly));
        Apply(btnMarkPaid, CommissionActionPresentation.MarkPaid(
            actions.MarkPaid.Visible, actions.MarkPaid.Enabled,
            actions.MarkPaid.DisabledReason, readOnly));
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
                Dock = DockStyle.Fill,
                MaximumSize = new Size(0, LogicalToDeviceUnits(96))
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
    /// Rebuilds the single tiles row. With no registered contribution the row holds only the two
    /// or three native tiles, so an empty slot adds no control, column or gap (S15).
    /// </summary>
    private void LayoutTiles()
    {
        if (IsDisposed) return;
        tiles.SuspendLayout();
        tiles.Controls.Clear();
        var admin = IsTenantAdmin;
        var count = (admin ? 3 : 2) + _extensionTiles.Count;
        tilePaid.Visible = admin;
        tiles.ColumnCount = count;
        tiles.ColumnStyles.Clear();
        for (var index = 0; index < count; index++)
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / count));
        tiles.Controls.Add(tilePending, 0, 0);
        tiles.Controls.Add(tileCurrent, 1, 0);
        var next = 2;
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
        // Date columns size to their full short-form text so they are never truncated.
        colCreated.AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
        colPaid.AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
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

    private async Task ApproveAsync()
    {
        var presenter = _presenter;
        if (presenter is null || SelectedPayout is not { } payout) return;
        try
        {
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
        catch (Exception)
        {
            if (!IsDisposed) ShowStatus("The payout could not be approved. Reload and try again.", true);
        }
    }

    private async Task MarkPaidAsync()
    {
        var presenter = _presenter;
        if (presenter is null || SelectedPayout is not { } payout) return;
        try
        {
            if (MessageBox.Show(FindForm(), "Record this payout as Paid today?", "Mark payout Paid",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            var result = await presenter.MarkPaidAsync(payout);
            if (IsDisposed) return;
            if (!result.Ok)
            {
                ShowStatus(result.Message, true);
                return;
            }
            await presenter.LoadAsync(result.Message);
        }
        catch (Exception)
        {
            if (!IsDisposed) ShowStatus("The payout could not be marked Paid. Reload and try again.", true);
        }
    }

    // ---------------------------------------------------------------------------- helpers

    private static string ShortDate(DateTime value) =>
        value.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture);

    private static string Peso(decimal amount) => "₱" + amount.ToString("N2", PesoCulture);
}
