using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.DealsPayments;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;
using WayPlot.Views.Admin.DealsPayments;
using WayPlot.Views.Shared.Common;
using WayPlot.Views.Staff.DealsPayments;

namespace WayPlot.Views.Shared.DealsPayments;

/// <summary>
/// Deals and payments as one bento page: derived summary tiles, a styled list, and a detail card
/// with the existing payment history. All permission decisions still come from DealsPresenter.
/// </summary>
public partial class DealsView : UserControl, IDealsView, IScreenView
{
    private const string DetailSectionTag = "deal-detail-section-extension";
    private static readonly CultureInfo PesoCulture = CultureInfo.GetCultureInfo("en-PH");

    private readonly List<Control> _extensionControls = [];
    private readonly List<Control> _detailExtensionControls = [];
    private DealsPresenter? _presenter;
    private IReadOnlyList<DealListItem> _deals = Array.Empty<DealListItem>();
    private IReadOnlyList<PaymentListItem> _payments = Array.Empty<PaymentListItem>();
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
        AccessibleName = "Filter deals by branch",
        Visible = false
    };
    private bool _suppressBranchChange;
    private Guid? _renderedDealId;
    private bool _hasRenderedDeal;

    public DealsView()
    {
        InitializeComponent();
        ApplyTheme();
        ConfigureDealsGrid();

        btnRequestClosed.Click += (_, _) => AsyncUiEvent.Run(this, RequestClosedAsync, "Could not submit the Closed request. Try again.");
        btnConfirmClosed.Click += (_, _) => AsyncUiEvent.Run(this, ConfirmClosedAsync, "Could not confirm the deal. Try again.");
        btnReturnRequest.Click += (_, _) => AsyncUiEvent.Run(this, ReturnRequestAsync, "Could not return the request. Try again.");
        btnCancelDeal.Click += (_, _) => AsyncUiEvent.Run(this, CancelDealAsync, "Could not cancel the deal. Try again.");
        btnDefaultDeal.Click += (_, _) => AsyncUiEvent.Run(this, DefaultDealAsync, "Could not default the deal. Try again.");
        btnRecordPayment.Click += (_, _) => AsyncUiEvent.Run(this, RecordPaymentAsync, "Could not record the payment. Try again.");
        btnLandownerPayouts.Click += (_, _) => AsyncUiEvent.Run(this, OpenLandownerPayoutsAsync, "Could not load landowner payouts. Try again.");
        btnDocuments.Click += (_, _) => AsyncUiEvent.Run(this, OpenDocumentsAsync, "Could not load deal documents. Try again.");
        btnStatementOfAccount.Click += (_, _) => AsyncUiEvent.Run(this, ExportStatementOfAccountAsync, "Could not export the statement of account. Try again.");
        btnConfirmPayment.Click += (_, _) => AsyncUiEvent.Run(this, ConfirmPaymentAsync, "Could not confirm the payment. Try again.");
        btnReturnPayment.Click += (_, _) => AsyncUiEvent.Run(this, ReturnPaymentAsync, "Could not return the payment. Try again.");

        // SelectionChanged fires before CurrentRow is updated; CurrentCellChanged and RowEnter
        // fire once the row is settled. All three use the same idempotent render.
        screen.Grid.SelectionChanged += (_, _) => AsyncUiEvent.Run(this, DealSelectionChangedAsync, "Could not load the deal. Try again.");
        screen.Grid.CurrentCellChanged += (_, _) => AsyncUiEvent.Run(this, DealSelectionChangedAsync, "Could not load the deal. Try again.");
        screen.Grid.RowEnter += (_, _) => AsyncUiEvent.Run(this, DealSelectionChangedAsync, "Could not load the deal. Try again.");
        paymentGrid.SelectionChanged += (_, _) => UpdateActionButtons();
        screen.Grid.CellPainting += DealGridCellPainting;
        paymentGrid.CellPainting += PaymentGridCellPainting;
        screen.SearchChanged += (_, _) => BindDeals();
        _cboBranch.SelectedIndexChanged += (_, _) =>
        {
            if (!_suppressBranchChange) BindDeals();
        };
        screen.FiltersPanel.Controls.Add(_lblBranch);
        screen.FiltersPanel.Controls.Add(_cboBranch);
        screen.ErrorRetry = () => AsyncUiEvent.Run(this, ReloadAsync, "Could not load deals. Try again.");
        screen.SetEmptyAction("Refresh", () => AsyncUiEvent.Run(this, ReloadAsync, "Could not load deals. Try again."));

        FitColumns();
        FitPaymentColumns();
        RefreshTileLayout();
        leftPane.SizeChanged += (_, _) => RefreshTileLayout();
    }

    public string Title => "Deals & payments";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DealsPresenter? Presenter
    {
        set
        {
            _presenter = value;
            ConfigureBranchFilterVisibility();
            BindDeals();
            BindPayments();
            ApplyExtensionSlots();
            UpdateActionButtons();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DocumentsDialog>? DocumentsDialogFactory { get; set; }

    /// <summary>
    /// A deal the shell wants opened on arrival, from a payment reminder. It is consumed by the first
    /// bind that has rows: the presenter binds once before the deals load, and that pass must not eat it.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid? ShowDealSelection { get; set; }

    protected override async void OnLoad(EventArgs e)
    {
        try
        {
            base.OnLoad(e);
            if (DesignMode || _presenter is null) return;
            await LoadBranchesAsync();
            await _presenter.LoadAsync();
        }
        catch (Exception)
        {
            if (!IsDisposed)
                ShowStatus("Could not load deals. Try again.", true);
        }
    }

    private Task ReloadAsync() => _presenter?.LoadAsync() ?? Task.CompletedTask;

    private void ApplyTheme()
    {
        BackColor = Theme.Canvas;
        lblPayments.Font = Theme.BodyBold;
        lblPayments.ForeColor = Theme.TextPrimary;
        lblPaymentSummary.Font = Theme.Small;
        lblPaymentSummary.ForeColor = Theme.TextMuted;
        screen.SubtitleLabel.Font = Theme.Small;
        screen.SubtitleLabel.ForeColor = Theme.TextMuted;
        Theme.StyleGrid(screen.Grid);
        Theme.StyleGrid(paymentGrid);
        UpdateActionButtons();
    }

    /// <summary>The deals list is a read-only, full-row selector; no cell editing or row header.</summary>
    private void ConfigureDealsGrid()
    {
        var grid = screen.Grid;
        grid.AutoGenerateColumns = false;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
    }

    // ------------------------------------------------------------------ loading and binding

    private async Task RequestClosedAsync()
    {
        if (_presenter is null) return;
        var candidates = await _presenter.GetCandidatesAsync();
        if (IsDisposed) return;
        if (!candidates.Ok || candidates.Value is null)
        {
            ShowStatus(candidates.Message, true);
            return;
        }
        if (candidates.Value.Count == 0)
        {
            ShowStatus("No leads are currently eligible for a Closed request.", false);
            return;
        }

        using var dialog = new CreateDealDialog
        {
            Candidates = candidates.Value,
            SaveHandler = _presenter.RequestClosedAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } result || !result.Ok)
            return;

        await _presenter.LoadAsync(result.Message);
    }

    private async Task ConfirmClosedAsync()
    {
        if (_presenter is null || SelectedDealId is not { } dealId) return;
        var (dealDocs, parcelDocs) = await _presenter.LoadClosingDocumentsAsync(dealId);
        if (IsDisposed) return;

        using var dialog = new ConfirmClosedDialog();
        dialog.SetClosingDocuments(dealDocs, parcelDocs);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        var result = await _presenter.ConfirmClosedAsync(dealId, dialog.SelectedStatus);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }
        await _presenter.LoadAsync(result.Message);
    }

    private async Task ReturnRequestAsync()
    {
        if (_presenter is null || SelectedDealId is not { } dealId) return;
        var (dialogResult, reason) = ReasonDialog.Show(
            FindForm(),
            "Return Closed request",
            "Return this pending Closed request? The parcel will become Available. Say what the agent should fix.",
            true,
            "Return request",
            "Cancel");
        if (dialogResult != DialogResult.OK)
            return;

        var result = await _presenter.ReturnRequestAsync(dealId, reason);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }
        await _presenter.LoadAsync(result.Message);
    }

    private async Task CancelDealAsync() => await TerminateDealAsync(defaulted: false);

    private async Task DefaultDealAsync() => await TerminateDealAsync(defaulted: true);

    private async Task TerminateDealAsync(bool defaulted)
    {
        var presenter = _presenter;
        if (presenter is null || SelectedDealId is not { } dealId) return;

        var summary = await presenter.GetTerminationSummaryAsync(dealId);
        if (IsDisposed) return;
        if (!summary.Ok || summary.Value is null)
        {
            ShowStatus(summary.Message, true);
            return;
        }

        using var dialog = new TerminateDealDialog(defaulted, summary.Value);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } input)
            return;

        var result = defaulted
            ? await presenter.DefaultDealAsync(dealId, input.Reason, input.MoneyOutcome, input.RefundedAmount)
            : await presenter.CancelDealAsync(dealId, input.Reason, input.MoneyOutcome, input.RefundedAmount);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }
        await presenter.LoadAsync(result.Message);
    }

    private async Task DealSelectionChangedAsync()
    {
        if (IsDisposed) return;
        var selectedId = SelectedDealId;
        if (_hasRenderedDeal && _renderedDealId == selectedId) return;

        // The same guarded render serves the detail pane and the payments panel, so a deal whose
        // detail says "Payment activity: Yes" always lists its payments, even when the grid
        // settles a row without raising a selection event.
        _hasRenderedDeal = true;
        _renderedDealId = selectedId;
        RenderDetail();
        UpdateActionButtons();
        ApplyExtensionSlots();

        if (_presenter is null) return;
        if (selectedId is not { } dealId)
        {
            _presenter.ClearPayments("Select a deal to see its payments.");
            return;
        }
        await _presenter.LoadPaymentsAsync(dealId);
    }

    private async Task RecordPaymentAsync()
    {
        var presenter = _presenter;
        if (presenter is null || SelectedDeal is not { } deal) return;
        using var dialog = new RecordPaymentDialog
        {
            Deal = deal,
            SaveHandler = presenter.RecordPaymentAsync,
            AttachProofHandler = presenter.AddDocumentForDealAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } result || !result.Ok)
            return;

        var status = string.IsNullOrWhiteSpace(dialog.ProofAttachmentNote)
            ? result.Message
            : $"{result.Message} {dialog.ProofAttachmentNote}";
        await presenter.LoadAsync(status);
        await presenter.LoadPaymentsAsync(deal.Id);
    }

    private async Task OpenLandownerPayoutsAsync()
    {
        var presenter = _presenter;
        if (presenter is null || SelectedDeal is not { } deal) return;

        using var dialog = new LandownerPayoutsDialog
        {
            Deal = deal,
            LoadHandler = presenter.ListPayoutsForDealAsync,
            RecordHandler = presenter.RecordLandownerPayoutAsync
        };
        await dialog.LoadAsync();
        if (!IsDisposed)
            dialog.ShowDialog(FindForm());
    }

    private async Task OpenDocumentsAsync()
    {
        var presenter = _presenter;
        if (presenter is null || SelectedDeal is not { } deal) return;

        using var dialog = DocumentsDialogFactory?.Invoke() ?? new DocumentsDialog();
        dialog.Target = DocumentTargetKind.Deal;
        dialog.LoadHandler = () => presenter.ListDocumentsForDealAsync(deal.Id);
        dialog.AddHandler = (type, fileName, bytes) =>
            presenter.AddDocumentForDealAsync(new AddDealDocumentRequest(deal.Id, type, fileName, bytes));
        dialog.OpenHandler = presenter.OpenDocumentAsync;
        dialog.RemoveHandler = presenter.RemoveDocumentAsync;
        dialog.SetAccess(canAdd: true, addUnavailableReason: null, canRemove: true);
        await dialog.LoadAsync();
        if (!IsDisposed)
            dialog.ShowDialog(FindForm());
    }

    private async Task ConfirmPaymentAsync()
    {
        if (_presenter is null || SelectedPaymentId is not { } paymentId || SelectedDealId is not { } dealId)
            return;
        var result = await _presenter.ConfirmPaymentAsync(paymentId);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowPaymentStatus(result.Message, true);
            return;
        }
        await _presenter.LoadAsync(result.Message);
        await _presenter.LoadPaymentsAsync(dealId);
    }

    private async Task ReturnPaymentAsync()
    {
        var presenter = _presenter;
        if (presenter is null || SelectedPaymentId is not { } paymentId || SelectedDealId is not { } dealId)
            return;
        var isReversal = _payments.FirstOrDefault(item => item.Id == paymentId)?.Status == PaymentStatus.Confirmed;
        using var dialog = new ReturnPaymentDialog(isReversal)
        {
            SaveHandler = note => presenter.ReturnPaymentAsync(paymentId, note)
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } result)
            return;

        await presenter.LoadAsync(result.Message);
        await presenter.LoadPaymentsAsync(dealId);
    }

    public void ShowDeals(IReadOnlyList<DealListItem> deals)
    {
        if (IsDisposed) return;
        _deals = deals;
        BindDeals();
        UpdateTiles(deals);
        screen.SetState(deals.Count == 0 ? ViewState.Empty : ViewState.Content,
            deals.Count == 0 ? "No deals yet." : null);
    }

    public void ShowPayments(IReadOnlyList<PaymentListItem> payments)
    {
        if (IsDisposed) return;
        _payments = payments;
        BindPayments();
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
        if (text.StartsWith("No ", StringComparison.Ordinal) && _deals.Count == 0)
            screen.SetState(ViewState.Empty, text);
        else if (screen.State == ViewState.Loading)
            screen.SetState(ViewState.Content);
    }

    public void ShowPaymentStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblPaymentSummary.Text = text;
        lblPaymentSummary.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    private void BindDeals()
    {
        if (IsDisposed) return;
        var requested = _deals.Count > 0 ? ShowDealSelection : null;
        if (requested is not null) ShowDealSelection = null;
        var selectedId = requested ?? SelectedDealId;
        var selectedBranchId = SelectedBranchId;
        var search = screen.SearchText;
        var branchFiltered = selectedBranchId is null
            ? _deals
            : _deals.Where(deal => deal.BranchId == selectedBranchId).ToList();
        UpdateTiles(branchFiltered);
        var shown = string.IsNullOrWhiteSpace(search)
            ? branchFiltered
            : branchFiltered.Where(deal => deal.ContactName.Contains(search, StringComparison.OrdinalIgnoreCase)
                                   || deal.ParcelLabel.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

        screen.Grid.Rows.Clear();
        foreach (var deal in shown)
        {
            var row = screen.Grid.Rows.Add(
                deal.ContactName,
                deal.ParcelLabel,
                Peso(deal.Price),
                Peso(deal.DownPayment),
                ReservationText(deal),
                deal.Status == DealStatus.Cancelled ? "—" : Peso(deal.RemainingBalance),
                StatusText(deal),
                deal.CreatedAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture));
            screen.Grid.Rows[row].Tag = deal;
            if (selectedId == deal.Id)
                screen.Grid.Rows[row].Selected = true;
        }

        // Selecting a row does not move the current cell, and only the current row is rendered in the
        // detail pane. A deal the shell asked for has to become current, or the pane shows another one.
        if (requested is { } wanted)
        {
            foreach (DataGridViewRow row in screen.Grid.Rows)
            {
                if (row.Tag is not DealListItem deal || deal.Id != wanted) continue;
                screen.Grid.CurrentCell = row.Cells[0];
                break;
            }
        }

        UpdateTiles(_deals);
        // A rebuilt grid can settle its current row without raising a selection event, so the
        // detail pane and payments are re-rendered here through the same guarded handler every
        // other grid event uses.
        _hasRenderedDeal = false;
        AsyncUiEvent.Run(this, DealSelectionChangedAsync,
            "Could not load the deal's payments. Try again.");
    }

    private void BindPayments()
    {
        if (IsDisposed) return;
        var selectedId = SelectedPaymentId;
        paymentGrid.Rows.Clear();
        foreach (var payment in _payments)
        {
            var row = paymentGrid.Rows.Add(
                payment.PaidAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                payment.ReceiptNo,
                Peso(payment.Amount),
                EnumText.Pretty(payment.Method),
                EnumText.Pretty(payment.Status),
                string.IsNullOrWhiteSpace(payment.ReviewNote) ? "—" : payment.ReviewNote);
            paymentGrid.Rows[row].Tag = payment;
            if (selectedId == payment.Id)
                paymentGrid.Rows[row].Selected = true;
        }
        UpdateActionButtons();
    }

    private static string ReservationText(DealListItem deal) =>
        deal.Status == DealStatus.Cancelled || deal.ReservationFee == 0
            ? "—"
            : deal.ReservationFeeDue == 0 ? "Paid" : Peso(deal.ReservationFeeDue);

    private static string StatusText(DealListItem deal) => IsPendingConfirmation(deal)
        ? "Pending confirmation"
        : deal.Status == DealStatus.Current ? "Current — confirmed" : EnumText.Pretty(deal.Status);

    private static bool IsPendingConfirmation(DealListItem deal) =>
        deal.Status == DealStatus.Current && !deal.IsConfirmed;

    private static string DealStatusPillValue(DealListItem deal) =>
        IsPendingConfirmation(deal) ? "PendingConfirmation" : deal.Status.ToString();

    private void UpdateTiles(IReadOnlyList<DealListItem> deals)
    {
        tileOpen.Value = deals.Count(deal => deal.Status is DealStatus.Current or DealStatus.Overdue).ToString(CultureInfo.InvariantCulture);
        tileOverdue.Value = deals.Count(deal => deal.Status == DealStatus.Overdue).ToString(CultureInfo.InvariantCulture);
        tilePaid.Value = deals.Count(deal => deal.Status == DealStatus.FullyPaid).ToString(CultureInfo.InvariantCulture);
    }

    private void RenderDetail()
    {
        detailSection.Clear();
        ClearDetailExtensionControls();
        if (SelectedDeal is not { } deal)
        {
            detailSection.AddRow("Details", "Select a deal to see its details.");
            tileBalance.Value = "—";
            tileNext.Value = "—";
            return;
        }

        var status = new StatusPill();
        status.SetStatus("DealStatus", DealStatusPillValue(deal), StatusText(deal));
        detailSection.AddRow("Contact", deal.ContactName);
        detailSection.AddRow("Parcel", deal.ParcelLabel);
        if (_presenter?.HasBranching == true)
            detailSection.AddRow("Branch", BranchNameFor(deal.BranchId));
        detailSection.AddRow("Status", status);
        detailSection.AddRow("Deal price", Peso(deal.Price));
        detailSection.AddRow("Discount", Peso(deal.Discount));
        detailSection.AddRow("Down payment", Peso(deal.DownPayment));
        detailSection.AddRow("Reservation fee", Peso(deal.ReservationFee));
        detailSection.AddRow("Reservation due", ReservationText(deal));
        detailSection.AddRow("Parcel status", EnumText.Pretty(deal.ParcelStatus));
        detailSection.AddRow("Closed request", deal.CloseRequested ? "Requested" : "None");
        detailSection.AddRow("Payment activity", deal.HasPaymentActivity ? "Yes" : "No");
        detailSection.AddRow("Created", deal.CreatedAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture));

        tileBalance.Value = deal.Status == DealStatus.Cancelled ? "—" : Peso(deal.RemainingBalance);
        tileBalance.Secondary = "Remaining balance";
        tileNext.Value = ReservationText(deal);
        tileNext.Secondary = deal.HasAwaitingPayment
            ? "Awaiting admin confirmation"
            : deal.ReservationFeeDue > 0 ? "Reservation fee" : "No amount due";

        ApplyDetailExtensionSections(deal.Id);
    }

    // --------------------------------------------------------- status pill grid rendering

    private void DealGridCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != screen.Grid.Columns.IndexOf(colStatus)) return;
        if (screen.Grid.Rows[e.RowIndex].Tag is not DealListItem deal || e.Graphics is not { } graphics) return;

        e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground);
        var bounds = new Rectangle(e.CellBounds.Left + Theme.SpaceXs, e.CellBounds.Top + 3,
            e.CellBounds.Width - Theme.SpaceXs * 2, LogicalToDeviceUnits(22));
        StatusPill.DrawStatusPill(graphics, bounds, "DealStatus", DealStatusPillValue(deal),
            StatusText(deal), Theme.Small);
        e.Handled = true;
    }

    private void PaymentGridCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != paymentGrid.Columns.IndexOf(colPaymentStatus)) return;
        if (paymentGrid.Rows[e.RowIndex].Tag is not PaymentListItem payment || e.Graphics is not { } graphics) return;

        e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground);
        var bounds = new Rectangle(e.CellBounds.Left + Theme.SpaceXs, e.CellBounds.Top + 3,
            e.CellBounds.Width - Theme.SpaceXs * 2, LogicalToDeviceUnits(22));
        StatusPill.DrawStatusPill(graphics, bounds, "PaymentStatus", payment.Status.ToString(),
            EnumText.Pretty(payment.Status), Theme.Small);
        e.Handled = true;
    }

    // ------------------------------------------------------------------ action availability

    private Guid? SelectedDealId => SelectedDeal?.Id;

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

    private string BranchNameFor(Guid? branchId) =>
        branchId is { } id
            ? _branches.FirstOrDefault(branch => branch.Id == id)?.Name ?? "Assigned branch"
            : "Unassigned";

    private sealed record BranchChoice(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }

    private DealListItem? SelectedDeal =>
        screen.Grid.CurrentRow?.Tag as DealListItem
        ?? (screen.Grid.SelectedRows.Count > 0 ? screen.Grid.SelectedRows[0].Tag as DealListItem : null);

    private Guid? SelectedPaymentId => SelectedPayment?.Id;

    private PaymentListItem? SelectedPayment =>
        paymentGrid.CurrentRow?.Tag as PaymentListItem;

    private void UpdateActionButtons()
    {
        var hidden = new ActionAvailability(false, false, null);
        var actions = _presenter?.GetActionStates(SelectedDeal, SelectedPayment)
            ?? new DealActionStates(hidden, hidden, hidden, hidden, hidden,
                hidden, hidden, hidden, hidden, hidden);
        var readOnly = _presenter?.IsWorkspaceReadOnly ?? false;

        Apply(btnRequestClosed, DealActionPresentation.RequestClosed(actions.RequestClosed.Visible,
            actions.RequestClosed.Enabled, actions.RequestClosed.DisabledReason, readOnly));
        Apply(btnConfirmClosed, DealActionPresentation.ConfirmClosed(actions.ConfirmClosed.Visible,
            actions.ConfirmClosed.Enabled, actions.ConfirmClosed.DisabledReason, readOnly));
        Apply(btnReturnRequest, DealActionPresentation.ReturnRequest(actions.ReturnRequest.Visible,
            actions.ReturnRequest.Enabled, actions.ReturnRequest.DisabledReason, readOnly));
        Apply(btnCancelDeal, DealActionPresentation.CancelDeal(actions.CancelDeal.Visible,
            actions.CancelDeal.Enabled, actions.CancelDeal.DisabledReason, readOnly));
        Apply(btnDefaultDeal, DealActionPresentation.DefaultDeal(actions.DefaultDeal.Visible,
            actions.DefaultDeal.Enabled, actions.DefaultDeal.DisabledReason, readOnly));
        Apply(btnRecordPayment, DealActionPresentation.RecordPayment(actions.RecordPayment.Visible,
            actions.RecordPayment.Enabled, actions.RecordPayment.DisabledReason, readOnly));
        Apply(btnConfirmPayment, DealActionPresentation.ConfirmPayment(actions.ConfirmPayment.Visible,
            actions.ConfirmPayment.Enabled, actions.ConfirmPayment.DisabledReason, readOnly));
        Apply(btnReturnPayment, DealActionPresentation.ReturnPayment(actions.ReturnPayment.Visible,
            actions.ReturnPayment.Enabled, actions.ReturnPayment.DisabledReason, readOnly));
        Apply(btnLandownerPayouts, DealActionPresentation.LandownerPayouts(actions.LandownerPayouts.Visible,
            actions.LandownerPayouts.Enabled, actions.LandownerPayouts.DisabledReason, readOnly));
        Apply(btnDocuments, DealActionPresentation.Documents(actions.Documents.Visible,
            actions.Documents.Enabled, actions.Documents.DisabledReason, readOnly));
        var selected = SelectedDeal;
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(btnStatementOfAccount, _presenter is not null, selected is { IsConfirmed: true },
                selected is null ? "Select a confirmed deal first."
                    : !selected.IsConfirmed ? "Confirm the Closed request before exporting a statement of account."
                    : null,
                ButtonKind.Secondary)],
            actionToolTip);
        ApplyCompactActionPadding();
        screen.RefreshFilterLayout();
    }

    private async Task ExportStatementOfAccountAsync()
    {
        if (_presenter is null || SelectedDeal is not { } deal) return;
        var built = await _presenter.BuildStatementOfAccountAsync(deal);
        if (IsDisposed) return;
        if (!built.Ok || string.IsNullOrWhiteSpace(built.Value))
        {
            ShowStatus(built.Message, true);
            return;
        }

        using var save = new SaveFileDialog
        {
            Title = "Save Statement of Account",
            Filter = "HTML file (*.html)|*.html",
            FileName = $"SOA_{SafeFileNamePart(deal.ContactName)}_{SafeFileNamePart(deal.ParcelLabel)}.html"
        };
        if (save.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        await File.WriteAllTextAsync(save.FileName, built.Value);
        if (IsDisposed) return;
        ShowStatus($"Saved Statement of Account to {Path.GetFileName(save.FileName)}.", false);
        if (MessageBox.Show(
                FindForm(),
                "Statement of Account saved. Open it in your browser so you can print or save as PDF?",
                "Statement of Account",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo(save.FileName) { UseShellExecute = true });
            }
            catch (Exception)
            {
                if (!IsDisposed)
                    ShowStatus($"Saved to {save.FileName}. Open it from File Explorer to print.", false);
            }
        }
    }

    private static string SafeFileNamePart(string text)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat((text ?? string.Empty).Trim().Select(ch => invalid.Contains(ch) ? '_' : ch))
            .Replace(' ', '_');
    }

    /// <summary>
    /// Deals carries the widest action toolbar in the app: its eight visible actions are about
    /// 30 px too wide for one row at the standard button padding, which left "Documents" alone on
    /// a line of its own. The compact padding is applied here, for this screen only, so no other
    /// toolbar changes. ButtonStyle resets padding on every availability pass, hence a re-run.
    /// </summary>
    private void ApplyCompactActionPadding()
    {
        var pad = LogicalToDeviceUnits(Theme.ToolbarButtonPad);
        foreach (Control control in screen.ActionsPanel.Controls)
        {
            if (control is not Button button) continue;
            if (button.Padding.Left == pad && button.Padding.Right == pad) continue;
            button.Padding = new Padding(pad, button.Padding.Top, pad, button.Padding.Bottom);
        }
    }

    private void Apply(Button button, DealActionView view)
    {
        // A disabled button receives no mouse events, so its reason is shown by the parent's
        // disabled-button tooltip tracker that ApplyAvailability registers.
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(button, view.Visible, view.Enabled, view.Reason, view.Kind)],
            actionToolTip);
    }

    // ----------------------------------------------------------------- extension slots

    private void ApplyExtensionSlots()
    {
        ClearExtensionControls();
        if (_presenter?.CurrentUser is not { } user || _presenter.Features is not { } features) return;

        foreach (var item in ScreenExtensions.Resolve(SlotKeys.DealsFilters, user, features))
        {
            var contribution = item.Factory();
            if (contribution is not FilterContribution filter) continue;
            var button = new StyledButton
            {
                Text = filter.Text,
                Kind = filter.Kind,
                Margin = Padding.Empty
            };
            button.Click += (_, _) => filter.Click();
            screen.FiltersPanel.Controls.Add(button);
            _extensionControls.Add(button);
            MuteButton(button, item);
        }

        var dealId = SelectedDealId ?? Guid.Empty;
        foreach (var item in ScreenExtensions.Resolve(SlotKeys.DealsActions, user, features))
        {
            var contribution = item.Factory();
            if (contribution is not RecordActionContribution action) continue;
            var button = new StyledButton
            {
                Text = action.Text,
                Kind = action.Kind,
                Margin = Padding.Empty
            };
            button.Click += (_, _) => action.Click(dealId);
            screen.ActionsPanel.Controls.Add(button);
            _extensionControls.Add(button);
            MuteButton(button, item);
        }

        ApplyDetailExtensionSections(dealId);
    }

    private void ApplyDetailExtensionSections(Guid dealId)
    {
        ClearDetailExtensionControls();
        if (_presenter?.CurrentUser is not { } user || _presenter.Features is not { } features) return;

        var index = 0;
        foreach (var item in ScreenExtensions.Resolve(SlotKeys.DealDetailSections, user, features))
        {
            if (item.Factory() is not SectionContribution section) continue;
            var content = section.Build(dealId);
            if (content is null) continue;
            var muted = item.Visibility == ModuleVisibility.Muted;
            var reason = string.IsNullOrWhiteSpace(item.Reason)
                ? "Not available for this workspace."
                : item.Reason;
            var host = new Panel
            {
                AutoSize = true,
                Dock = DockStyle.Top,
                Name = $"extensionDealSection{index++}",
                Tag = DetailSectionTag,
                Enabled = !muted
            };
            content.Dock = DockStyle.Fill;
            host.Controls.Add(content);
            if (muted)
            {
                actionToolTip.SetToolTip(host, reason);
                foreach (Control child in host.Controls)
                    actionToolTip.SetToolTip(child, reason);
            }
            detailHost.Controls.Add(host);
            _detailExtensionControls.Add(host);
        }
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
    }

    private void ClearDetailExtensionControls()
    {
        foreach (var control in _detailExtensionControls)
        {
            control.Parent?.Controls.Remove(control);
            control.Dispose();
        }
        _detailExtensionControls.Clear();
    }

    // ---------------------------------------------------------------------------- helpers

    private void FitColumns()
    {
        colContact.Width = LogicalToDeviceUnits(140);
        colParcel.Width = LogicalToDeviceUnits(120);
        // Money cells are wider than the header: "₱2,500,000.00" was rendering as "₱2,500,000....".
        colPrice.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        colPrice.Width = LogicalToDeviceUnits(110);
        // "Down payment" is the widest header on this grid; sizing to the header and cells keeps
        // it from rendering as "Down .".
        colDownPayment.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        colReservationDue.Width = LogicalToDeviceUnits(120);
        colRemaining.Width = LogicalToDeviceUnits(150);
        colStatus.Width = LogicalToDeviceUnits(140);
        colCreated.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
    }

    /// <summary>
    /// Three tiles each need the 180 px card minimum, which the 1100x700 minimum window cannot
    /// give three tiles inside the left pane. The tiles keep their one row and let their minimum
    /// width shrink to a share of the pane, so no tile is clipped and the list keeps its height.
    /// </summary>
    private void RefreshTileLayout()
    {
        if (IsDisposed) return;
        var available = leftPane.ClientSize.Width;
        if (available <= 0) return;
        var width = Math.Max(LogicalToDeviceUnits(96), available / 3 - tileOpen.Margin.Horizontal);
        var minimum = new Size(width, LogicalToDeviceUnits(96));
        // Assigning the MinimumSize a tile already has is a no-op, so a layout this triggers
        // cannot recurse into another resize.
        foreach (var tile in new[] { tileOpen, tileOverdue, tilePaid })
            tile.MinimumSize = minimum;
    }

    private void FitPaymentColumns()
    {
        colPaymentDate.Width = LogicalToDeviceUnits(135);
        colReceipt.Width = LogicalToDeviceUnits(150);
        colAmount.Width = LogicalToDeviceUnits(110);
        colMethod.Width = LogicalToDeviceUnits(110);
        colPaymentStatus.Width = LogicalToDeviceUnits(110);
        colReviewNote.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
    }

    private static string Peso(decimal amount) => "₱" + amount.ToString("N2", PesoCulture);
}
