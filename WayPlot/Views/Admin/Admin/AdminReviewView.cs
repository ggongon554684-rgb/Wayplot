using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Admin.Admin;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.Views.Admin.DealsPayments;
using WayPlot.Views.Shared.Common;

namespace WayPlot.Views.Admin.Admin;

public partial class AdminReviewView : UserControl
{
    private AdminReviewPresenter? _presenter;
    private ReviewEntry? _selectedEntry;
    private readonly MenuHost _staffMenu = new();
    private readonly DetailSection _selectedItemSection = new()
    {
        Dock = DockStyle.Fill,
        Heading = "Summary"
    };

    private abstract record ReviewEntry(string Display);
    private sealed record ClosedEntry(DealListItem Deal, DealSummaryDto Summary)
        : ReviewEntry($"{Deal.ContactName} — {Deal.ParcelLabel}");
    private sealed record PaymentEntry(ReviewPaymentListItem Item)
        : ReviewEntry($"{Item.ContactName} — {Item.ParcelLabel} — {Item.Payment.ReceiptNo}");
    private sealed record PayoutEntry(PayoutListItem Item)
        : ReviewEntry($"{EnumText.Pretty(Item.Kind)} — {Item.ContactName} — {Item.ParcelLabel} — {Item.RecipientName}");
    private sealed record ComplaintEntry(ServiceCaseListItem Item)
        : ReviewEntry($"{Item.ContactName ?? Item.OwnerName ?? "Landowner"} — {Item.Summary}");
    private sealed record ArchivedEntry(ServiceCaseListItem Item)
        : ReviewEntry($"{Item.ContactName ?? Item.OwnerName ?? "Landowner"} — {Item.Summary}");

    public AdminReviewView()
    {
        InitializeComponent();
        ApplyTheme();
        detailHost.Controls.Add(_selectedItemSection);
        listQueue.Resize += (_, _) => FitReviewColumns();
        btnRefresh.Click += (_, _) => AsyncUiEvent.Run(this, () => LoadAsync(), "Could not refresh the review queue. Try again.");
        btnConfirmClosed.Click += (_, _) => AsyncUiEvent.Run(this, ConfirmClosedAsync, "Could not confirm the request. Try again.");
        btnReturnClosed.Click += (_, _) => AsyncUiEvent.Run(this, ReturnClosedAsync, "Could not return the request. Try again.");
        btnConfirmPayment.Click += (_, _) => AsyncUiEvent.Run(this, ConfirmPaymentAsync, "Could not confirm the payment. Try again.");
        btnReturnPayment.Click += (_, _) => AsyncUiEvent.Run(this, ReturnPaymentAsync, "Could not return the payment. Try again.");
        btnApprove.Click += (_, _) => AsyncUiEvent.Run(this, ApproveAsync, "Could not approve the payout. Try again.");
        btnMarkPaid.Click += (_, _) => AsyncUiEvent.Run(this, MarkPaidAsync, "Could not mark the payout as paid. Try again.");
        btnStartComplaintReview.Click += (_, _) => AsyncUiEvent.Run(
            this, StartComplaintReviewAsync, "Could not start complaint review. Try again.");
        btnAssignComplaint.Click += (_, _) => AsyncUiEvent.Run(
            this, AssignComplaintAsync, "Could not assign the complaint. Try again.");
        btnResolveComplaint.Click += (_, _) => AsyncUiEvent.Run(
            this, ResolveComplaintAsync, "Could not resolve the complaint. Try again.");
        btnViewDocuments.Click += (_, _) => AsyncUiEvent.Run(
            this, OpenDocumentsAsync, "Could not load deal documents. Try again.");
        listQueue.SelectedIndexChanged += (_, _) => SelectionChanged();
        FitReviewColumns();
        SelectionChanged();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public AdminReviewPresenter? Presenter
    {
        set => _presenter = value;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DocumentsDialog>? DocumentsDialogFactory { get; set; }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode || _presenter is null) return;
        AsyncUiEvent.Run(this, () => LoadAsync(), "The review queue could not be loaded. Try again.");
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Canvas;
        lblStatus.Font = Theme.Small;
        lblStatus.ForeColor = Theme.Muted;
        listQueue.Font = Theme.Body;
        listQueue.BackColor = Theme.Surface;
        listQueue.ForeColor = Theme.Text;
        foreach (var button in new[] { btnRefresh, btnConfirmClosed, btnReturnClosed, btnConfirmPayment,
                     btnReturnPayment, btnApprove, btnMarkPaid, btnStartComplaintReview,
                     btnAssignComplaint, btnResolveComplaint, btnViewDocuments })
            ButtonStyle.Apply(button, button == btnRefresh || button == btnConfirmClosed || button == btnMarkPaid);
        UpdateActions();
    }

    private async Task LoadAsync(string? notice = null)
    {
        if (_presenter is null) return;
        ShowStatus("Loading review queue...", false);
        var result = await _presenter.LoadAsync();
        if (IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            return;
        }

        listQueue.BeginUpdate();
        listQueue.Items.Clear();
        listQueue.Groups.Clear();
        var closedGroup = new ListViewGroup($"Closed requests waiting for confirmation ({result.Value.ClosedRequests.Count})");
        var paymentGroup = new ListViewGroup($"Payments waiting for confirmation ({result.Value.PendingPayments.Count})");
        var payoutGroup = new ListViewGroup($"Commissions and referral bonuses pending or approved ({result.Value.UnpaidPayouts.Count})");
        var complaintGroup = new ListViewGroup($"Open cases ({result.Value.OpenComplaints.Count})");
        var archivedGroup = new ListViewGroup($"Archived cases ({result.Value.ArchivedCases.Count})");
        // Complaints come first: an unhappy customer is the item that waits longest for a person.
        listQueue.Groups.AddRange(
            [complaintGroup, closedGroup, paymentGroup, payoutGroup, archivedGroup]);
        foreach (var closed in result.Value.ClosedRequests)
            AddRow(new ClosedEntry(closed.Deal, closed.Summary), closedGroup, "Closed request");
        foreach (var payment in result.Value.PendingPayments)
            AddRow(new PaymentEntry(payment), paymentGroup,
                $"{payment.Payment.ReceiptNo} — {payment.Payment.Amount.ToString("N2")} — {payment.Payment.Status}");
        foreach (var payout in result.Value.UnpaidPayouts)
            AddRow(new PayoutEntry(payout), payoutGroup,
                $"{EnumText.Pretty(payout.Kind)} — {payout.Amount.ToString("N2")} — {EnumText.Pretty(payout.Status)}");
        foreach (var complaint in result.Value.OpenComplaints)
            AddRow(new ComplaintEntry(complaint), complaintGroup,
                $"{EnumText.Pretty(complaint.Status)} — {complaint.AgeInDays} days");
        // The archived rows are hidden from every working list; the reason is read back here.
        foreach (var archivedCase in result.Value.ArchivedCases)
            AddRow(new ArchivedEntry(archivedCase), archivedGroup,
                $"{archivedCase.ArchiveReason ?? "No reason recorded"} — "
                + $"{(archivedCase.ArchivedAtUtc is { } archivedAt ? ShortDate(archivedAt) : "date not recorded")}");
        listQueue.EndUpdate();
        FitReviewColumns();
        ShowStatus(notice ?? Summary(result.Value), false);
        SelectionChanged();
    }

    private void AddRow(ReviewEntry entry, ListViewGroup group, string status)
    {
        var item = new ListViewItem(entry.Display, group) { Tag = entry };
        item.SubItems.Add(status);
        listQueue.Items.Add(item);
    }

    /// <summary>
    /// Renders the selected queue entry in the "Selected item" card. The section itself is never
    /// removed, so an unselected or unsupported entry still shows a short explainer.
    /// </summary>
    private void SelectionChanged()
    {
        _selectedEntry = listQueue.SelectedItems.Count > 0
            ? listQueue.SelectedItems[0].Tag as ReviewEntry
            : null;
        _selectedItemSection.Clear();
        switch (_selectedEntry)
        {
            case ClosedEntry closed:
                _selectedItemSection.AddRow("Item type", "Closed request");
                _selectedItemSection.AddRow("Contact", closed.Deal.ContactName);
                _selectedItemSection.AddRow("Parcel", closed.Deal.ParcelLabel);
                _selectedItemSection.AddRow("Amount", Peso(closed.Summary.NetPrice));
                _selectedItemSection.AddRow("Status", Pill("DealStatus",
                    closed.Deal.Status.ToString(), EnumText.Pretty(closed.Deal.Status)));
                _selectedItemSection.AddRow("Created", ShortDate(closed.Deal.CreatedAtUtc));
                break;
            case PaymentEntry payment:
                _selectedItemSection.AddRow("Item type", "Payment");
                _selectedItemSection.AddRow("Contact", payment.Item.ContactName);
                _selectedItemSection.AddRow("Parcel", payment.Item.ParcelLabel);
                _selectedItemSection.AddRow("Amount", Peso(payment.Item.Payment.Amount));
                _selectedItemSection.AddRow("Status", Pill("PaymentStatus",
                    payment.Item.Payment.Status.ToString(), EnumText.Pretty(payment.Item.Payment.Status)));
                _selectedItemSection.AddRow("Payment date", ShortDate(payment.Item.Payment.PaidAtUtc));
                break;
            case PayoutEntry payout:
                _selectedItemSection.AddRow("Item type", EnumText.Pretty(payout.Item.Kind));
                _selectedItemSection.AddRow("Contact", payout.Item.ContactName);
                _selectedItemSection.AddRow("Parcel", payout.Item.ParcelLabel);
                _selectedItemSection.AddRow("Recipient", payout.Item.RecipientName);
                _selectedItemSection.AddRow("Amount", Peso(payout.Item.Amount));
                _selectedItemSection.AddRow("Status", Pill("CommissionStatus",
                    payout.Item.Status.ToString(), EnumText.Pretty(payout.Item.Status)));
                _selectedItemSection.AddRow("Created", ShortDate(payout.Item.CreatedAtUtc));
                break;
            case ArchivedEntry archived:
                _selectedItemSection.AddRow("Item type", "Archived case");
                _selectedItemSection.AddRow("Kind", EnumText.Pretty(archived.Item.Kind));
                _selectedItemSection.AddRow(
                    archived.Item.ContactName is not null ? "Contact" : "Landowner",
                    archived.Item.ContactName ?? archived.Item.OwnerName ?? "Unknown");
                _selectedItemSection.AddRow("Summary", archived.Item.Summary);
                _selectedItemSection.AddRow("Reason", archived.Item.ArchiveReason ?? "Not recorded.");
                _selectedItemSection.AddRow("Archived by", archived.Item.ArchivedByStaffName ?? "Not recorded.");
                _selectedItemSection.AddRow("Archived on", archived.Item.ArchivedAtUtc is { } archivedAt
                    ? ShortDate(archivedAt)
                    : "Not recorded.");
                break;
            case ComplaintEntry complaint:
                _selectedItemSection.AddRow("Item type", "Complaint");
                _selectedItemSection.AddRow(
                    complaint.Item.ContactName is not null ? "Contact" : "Landowner",
                    complaint.Item.ContactName ?? complaint.Item.OwnerName ?? "Unknown");
                _selectedItemSection.AddRow("Summary", complaint.Item.Summary);
                _selectedItemSection.AddRow("Details", complaint.Item.Details ?? "Not available.");
                _selectedItemSection.AddRow("Status", EnumText.Pretty(complaint.Item.Status));
                _selectedItemSection.AddRow("Occurred", ShortDate(complaint.Item.OccurredAtUtc));
                _selectedItemSection.AddRow("Assigned to", complaint.Item.AssignedToStaffId?.ToString() ?? "Unassigned");
                break;
            default:
                _selectedItemSection.AddRow("Item", "Select an item to see its details.");
                break;
        }
        UpdateActions();
    }

    private static StatusPill Pill(string category, string value, string text)
    {
        var pill = new StatusPill();
        pill.SetStatus(category, value, text);
        return pill;
    }

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", CultureInfo.GetCultureInfo("en-PH"));

    private static string ShortDate(DateTime value) =>
        value.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture);

    /// <summary>The item column fills the list; the status column is sized to its content.</summary>
    private void FitReviewColumns()
    {
        if (listQueue.ClientSize.Width <= 0) return;
        var statusWidth = Math.Max(
            TextRenderer.MeasureText("Status", listQueue.Font).Width + Theme.SpaceLg * 2,
            listQueue.Items.Count == 0
                ? 0
                : listQueue.Items.Cast<ListViewItem>().Max(item => TextRenderer.MeasureText(
                    item.SubItems.Count > 1 ? item.SubItems[1].Text : string.Empty,
                    listQueue.Font).Width) + Theme.SpaceLg * 2);
        colStatus.Width = statusWidth;
        // Leave room for the vertical scrollbar; without it the item column overflowed and the
        // list drew a second, horizontal scrollbar over empty space.
        var scrollBar = listQueue.Items.Count > 0 ? SystemInformation.VerticalScrollBarWidth : 0;
        colItem.Width = Math.Max(LogicalToDeviceUnits(160),
            listQueue.ClientSize.Width - statusWidth - scrollBar - LogicalToDeviceUnits(Theme.SpaceSm));
    }

    private void UpdateActions()
    {
        var closed = _selectedEntry is ClosedEntry;
        var payment = _selectedEntry is PaymentEntry;
        var payout = (_selectedEntry as PayoutEntry)?.Item;
        var complaint = (_selectedEntry as ComplaintEntry)?.Item;
        ButtonStyle.ApplyAvailability(
        [
            new(btnConfirmClosed, true, closed,
                closed ? null : "Select a Closed request waiting for confirmation.", true),
            new(btnReturnClosed, true, closed,
                closed ? null : "Select a Closed request waiting for confirmation.", false),
            new(btnConfirmPayment, true, payment,
                payment ? null : "Select a payment waiting for confirmation.", false),
            new(btnReturnPayment, true, payment,
                payment ? null : "Select a payment waiting for confirmation.", false),
            new(btnApprove, true, payout?.Status == CommissionStatus.Pending && payout.CanApprove,
                payout is null ? "Select a commission or referral bonus."
                    : payout.Status != CommissionStatus.Pending ? "Only a pending payout can be approved."
                    : payout.ApprovalBlockedReason, false),
            new(btnMarkPaid, true, payout?.Status == CommissionStatus.Approved && payout.CanMarkPaid,
                payout is null ? "Select a commission or referral bonus."
                    : payout.Status != CommissionStatus.Approved ? "Only an approved payout can be marked Paid."
                    : payout.PaidBlockedReason, true),
            new(btnStartComplaintReview, true,
                complaint?.Status == ServiceCaseStatus.Open,
                complaint is null ? "Select an open complaint."
                    : complaint.Status != ServiceCaseStatus.Open ? "Only an open complaint can start review." : null, false),
            new(btnAssignComplaint, true,
                complaint?.Status is ServiceCaseStatus.Open or ServiceCaseStatus.InReview,
                complaint is null ? "Select an open complaint."
                    : complaint.Status == ServiceCaseStatus.Resolved ? "Resolved complaints cannot be assigned." : null, false),
            new(btnResolveComplaint, true,
                complaint?.Status == ServiceCaseStatus.InReview,
                complaint is null ? "Select a complaint in review."
                    : complaint.Status != ServiceCaseStatus.InReview ? "Start review before resolving." : null, true),
            new(btnViewDocuments, closed || payment, closed || payment,
                closed || payment ? null : "Select a Closed request or payment to inspect attached files.", false)
        ], actionToolTip);
    }

    private async Task OpenDocumentsAsync()
    {
        if (_presenter is null) return;
        var dealId = _selectedEntry switch
        {
            ClosedEntry closed => closed.Deal.Id,
            PaymentEntry payment => payment.Item.Payment.DealId,
            _ => (Guid?)null
        };
        if (dealId is not { } targetDealId) return;

        using var dialog = DocumentsDialogFactory?.Invoke() ?? new DocumentsDialog();
        dialog.Target = DocumentTargetKind.Deal;
        dialog.LoadHandler = () => _presenter.ListDocumentsForDealAsync(targetDealId);
        dialog.OpenHandler = _presenter.OpenDocumentAsync;
        dialog.SetAccess(canAdd: false,
            addUnavailableReason: "Review documents in read-only mode here. Agents attach files on Deals & payments.",
            canRemove: false);
        await dialog.LoadAsync();
        if (!IsDisposed)
            dialog.ShowDialog(FindForm());
    }

    private async Task StartComplaintReviewAsync()
    {
        if (_presenter is null || _selectedEntry is not ComplaintEntry entry) return;
        var result = await _presenter.StartComplaintReviewAsync(entry.Item.Id);
        if (!result.Ok) { ShowStatus(result.Message, true); return; }
        await LoadAsync(result.Message);
    }

    private async Task AssignComplaintAsync()
    {
        if (_presenter is null || _selectedEntry is not ComplaintEntry entry) return;
        var staff = await _presenter.ListStaffAsync();
        if (!staff.Ok || staff.Value is null) { ShowStatus(staff.Message, true); return; }
        var eligible = staff.Value.Where(item => AdminReviewPresenter.CanAssignComplaintTo(item)
            && item.Id != entry.Item.SubjectStaffId).ToArray();
        if (eligible.Length == 0) { ShowStatus("No eligible active staff member is available.", true); return; }
        var menu = _staffMenu.Reset();
        foreach (var member in eligible)
        {
            var item = new ToolStripMenuItem(member.DisplayName) { Tag = member.Id };
            item.Click += (_, _) =>
            {
                if (item.Tag is not Guid staffId) return;
                AsyncUiEvent.Run(this, async () =>
                {
                    var result = await _presenter.AssignComplaintAsync(entry.Item.Id, staffId);
                    if (!result.Ok) ShowStatus(result.Message, true);
                    else await LoadAsync(result.Message);
                }, "Could not assign the complaint. Try again.");
            };
            menu.Items.Add(item);
        }
        menu.Show(Cursor.Position);
    }

    private async Task ResolveComplaintAsync()
    {
        if (_presenter is null || _selectedEntry is not ComplaintEntry entry) return;
        var (dialogResult, note) = ReasonDialog.Show(
            FindForm(), "Resolve complaint", "Add a resolution note.", true, "Resolve", "Cancel");
        if (dialogResult != DialogResult.OK) return;
        var result = await _presenter.ResolveComplaintAsync(entry.Item.Id, note);
        if (!result.Ok) { ShowStatus(result.Message, true); return; }
        await LoadAsync(result.Message);
    }

    private async Task ConfirmClosedAsync()
    {
        if (_presenter is null || _selectedEntry is not ClosedEntry entry) return;
        try
        {
            var dealDocs = await _presenter.ListDocumentsForDealAsync(entry.Deal.Id);
            var parcelDocs = await _presenter.ListDocumentsForParcelAsync(entry.Summary.ParcelId);
            if (IsDisposed) return;

            using var dialog = new ConfirmClosedDialog();
            dialog.SetClosingDocuments(
                dealDocs.Ok && dealDocs.Value is not null ? dealDocs.Value : [],
                parcelDocs.Ok && parcelDocs.Value is not null ? parcelDocs.Value : []);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            var result = await _presenter.ConfirmClosedAsync(entry.Deal.Id, dialog.SelectedStatus);
            if (IsDisposed) return;
            if (!result.Ok) { ShowStatus(result.Message, true); return; }
            await LoadAsync(result.Message);
        }
        catch (Exception) { if (!IsDisposed) ShowStatus("The request could not be confirmed. Reload and try again.", true); }
    }

    private async Task ReturnClosedAsync()
    {
        if (_presenter is null || _selectedEntry is not ClosedEntry entry) return;
        try
        {
            var (dialogResult, reason) = ReasonDialog.Show(
                FindForm(),
                "Return Closed request",
                $"Return this Closed request to {_presenter.StageDisplayName(entry.Deal.LeadStage)}? Say what the agent should fix.",
                true, "Return request", "Cancel");
            if (dialogResult != DialogResult.OK)
                return;
            var result = await _presenter.ReturnClosedAsync(entry.Deal.Id, reason);
            if (IsDisposed) return;
            if (!result.Ok) { ShowStatus(result.Message, true); return; }
            await LoadAsync(result.Message);
        }
        catch (Exception) { if (!IsDisposed) ShowStatus("The request could not be returned. Reload and try again.", true); }
    }

    private async Task ConfirmPaymentAsync()
    {
        if (_presenter is null || _selectedEntry is not PaymentEntry entry) return;
        try
        {
            var result = await _presenter.ConfirmPaymentAsync(entry.Item.Payment.Id);
            if (IsDisposed) return;
            if (!result.Ok) { ShowStatus(result.Message, true); return; }
            await LoadAsync(result.Message);
        }
        catch (Exception) { if (!IsDisposed) ShowStatus("The payment could not be confirmed. Reload and try again.", true); }
    }

    private async Task ReturnPaymentAsync()
    {
        if (_presenter is null || _selectedEntry is not PaymentEntry entry) return;
        try
        {
            using var dialog = new ReturnPaymentDialog
            {
                SaveHandler = note => _presenter.ReturnPaymentAsync(entry.Item.Payment.Id, note)
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { Ok: true } result)
            {
                if (dialog.Result is { Ok: false } failed) ShowStatus(failed.Message, true);
                return;
            }
            await LoadAsync(result.Message);
        }
        catch (Exception) { if (!IsDisposed) ShowStatus("The payment could not be returned. Reload and try again.", true); }
    }

    private async Task ApproveAsync()
    {
        if (_presenter is null || _selectedEntry is not PayoutEntry entry) return;
        try
        {
            if (MessageBox.Show(FindForm(), "Approve this payout?", "Approve payout",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            var result = await _presenter.ApproveAsync(entry.Item);
            if (IsDisposed) return;
            if (!result.Ok) { ShowStatus(result.Message, true); return; }
            await LoadAsync(result.Message);
        }
        catch (Exception) { if (!IsDisposed) ShowStatus("The payout could not be approved. Reload and try again.", true); }
    }

    private async Task MarkPaidAsync()
    {
        if (_presenter is null || _selectedEntry is not PayoutEntry entry) return;
        try
        {
            if (MessageBox.Show(FindForm(), "Record this payout as Paid today?", "Mark payout Paid",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            var result = await _presenter.MarkPaidAsync(entry.Item);
            if (IsDisposed) return;
            if (!result.Ok) { ShowStatus(result.Message, true); return; }
            await LoadAsync(result.Message);
        }
        catch (Exception) { if (!IsDisposed) ShowStatus("The payout could not be marked Paid. Reload and try again.", true); }
    }

    private void ShowStatus(string message, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = message;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.Muted;
    }

    private static string Summary(AdminReviewData data) =>
        $"{data.ClosedRequests.Count} Closed request(s), {data.PendingPayments.Count} payment(s), " +
        $"{data.UnpaidPayouts.Count} unpaid payout(s), {data.OpenComplaints.Count} open complaint(s), " +
        $"{data.ArchivedCases.Count} archived case(s).";
}
