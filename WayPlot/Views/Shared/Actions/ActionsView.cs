using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.Actions;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Presentation;
using WayPlot.Views.Admin.Actions;

namespace WayPlot.Views.Shared.Actions;

/// <summary>
/// Tier B Actions: the follow-up, viewing and payment reminders the records already imply, grouped so
/// the urgent ones are at the top. The screen never sends a message: it prepares the text and records
/// that you sent it yourself. Apart from that it writes two tenant Settings only: the reminder the user
/// has dismissed, and, for a Tenant Admin, the reminder periods the toolbar editor saves.
/// </summary>
public partial class ActionsView : UserControl, IActionInboxView, IScreenView
{
    private readonly DetailSection _detail = new()
    {
        Dock = DockStyle.Fill,
        Heading = "Selected reminder"
    };

    private ActionInboxPresenter? _presenter;
    private ActionInbox? _inbox;
    private ActionItem? _selected;
    private string? _undoSignature;

    public ActionsView()
    {
        InitializeComponent();
        ApplyTheme();
        StyledButton.AlignWidths(_editRulesButton, _refreshButton, _dismissButton);
        _detailHost.Controls.Add(_detail);
        _refreshButton.Click +=
            (_, _) => AsyncUiEvent.Run(this, RefreshAsync, "Could not refresh the reminders. Try again.");
        _dismissButton.Click +=
            (_, _) => AsyncUiEvent.Run(this, DismissAsync, "Could not dismiss the reminder. Try again.");
        _undoLink.LinkClicked +=
            (_, _) => AsyncUiEvent.Run(this, UndoAsync, "Could not restore the reminder. Try again.");
        _editRulesButton.Click +=
            (_, _) => AsyncUiEvent.Run(this, EditRulesAsync, "Could not open the reminder rules. Try again.");
        _listQueue.SelectedIndexChanged += (_, _) => SelectionChanged();
        // ClientSizeChanged, not Resize: adding rows grows a vertical scrollbar, which narrows the
        // client area and must reclaim that width from the reminder column.
        _listQueue.ClientSizeChanged += (_, _) => FitColumns();
        SelectionChanged();
    }

    public string Title => "Actions";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ActionInboxPresenter? Presenter
    {
        set => _presenter = value;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode || _presenter is null) return;
        AsyncUiEvent.Run(this, RefreshAsync, "The reminders could not be loaded. Try again.");
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Canvas;
        _statusLabel.Font = Theme.Small;
        _statusLabel.ForeColor = Theme.TextMuted;
        _rulesLabel.Font = Theme.Small;
        _rulesLabel.ForeColor = Theme.TextMuted;
        _listQueue.Font = Theme.Body;
        _listQueue.BackColor = Theme.Surface;
        _listQueue.ForeColor = Theme.Text;
        ButtonStyle.Apply(_refreshButton, true);
        ButtonStyle.Apply(_dismissButton, ButtonKind.Secondary);
        ButtonStyle.Apply(_editRulesButton, ButtonKind.Secondary);
    }

    private async Task RefreshAsync()
    {
        if (_presenter is null) return;
        await _presenter.LoadAsync();
    }

    private async Task DismissAsync()
    {
        if (_presenter is null) return;
        await _presenter.DismissAsync();
    }

    /// <summary>Undo, for the reminder the confirmation line is still offering.</summary>
    private async Task UndoAsync()
    {
        if (_presenter is null || _undoSignature is not { } signature) return;
        await _presenter.UndoAsync(signature);
    }

    /// <summary>
    /// Opens the Tenant Admin reminder-rules editor. The save goes straight through the presenter's
    /// service call, and a reload re-derives the list and the rules line, so a shorter period shows its
    /// new reminders without leaving the screen.
    /// </summary>
    private async Task EditRulesAsync()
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

            using var dialog = new ActionRulesDialog
            {
                Rules = result.Value,
                SaveHandler = presenter.SaveRulesAsync
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { Ok: true } saved)
                return;

            await presenter.LoadAsync();
            if (!IsDisposed) ShowStatus(saved.Message, false);
        }
        catch (Exception ex)
        {
            AppLog.Error("ActionsView.EditRules", ex);
            if (!IsDisposed) ShowStatus("The reminder rules could not be opened. Try again.", true);
        }
    }

    // ------------------------------------------------------------ hand-off to the record

    /// <summary>Opens the reminder's contact on the Contacts screen.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowContactRequested { get; set; }

    /// <summary>Opens the reminder's parcel on the map.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowParcelRequested { get; set; }

    /// <summary>Opens the deal behind a payment reminder.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowDealRequested { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedSignature => _selected?.Signature;

    // ---------------------------------------------------------------- binding

    /// <summary>Raised after a load, so the shell's reminder bell can follow a dismissal.</summary>
    public event EventHandler? InboxChanged;

    public void ShowInbox(ActionInbox inbox)
    {
        if (IsDisposed) return;
        _inbox = inbox;
        _rulesLabel.Text = $"Quiet lead after {Days(inbox.Rules.QuietDays)}  ·  " +
                           $"Viewing flagged {Days(inbox.Rules.ViewingLeadDays)} ahead  ·  " +
                           $"Payment flagged {Days(inbox.Rules.PaymentLeadDays)} ahead";

        _listQueue.BeginUpdate();
        _listQueue.Items.Clear();
        _listQueue.Groups.Clear();
        foreach (var kind in GroupOrder)
        {
            var items = inbox.Items.Where(item => item.Kind == kind).ToList();
            if (items.Count == 0) continue;
            var group = new ListViewGroup($"{GroupTitle(kind)} ({items.Count})");
            _listQueue.Groups.Add(group);
            foreach (var item in items)
            {
                var row = new ListViewItem(item.ContactName, group) { Tag = item };
                row.SubItems.Add(ReminderText.When(item));
                _listQueue.Items.Add(row);
            }
        }
        _listQueue.EndUpdate();
        FitColumns();
        ShowStatus(inbox.Caption, false);
        SelectionChanged();
        InboxChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Selects a reminder by signature, so the bell's panel can open the record behind it. False means
    /// the reminder is no longer in the list (it may have been dismissed since the panel was built).
    /// </summary>
    public bool SelectReminder(string signature)
    {
        if (IsDisposed || string.IsNullOrEmpty(signature)) return false;
        foreach (ListViewItem row in _listQueue.Items)
        {
            if (row.Tag is not ActionItem item || item.Signature != signature) continue;
            row.Selected = true;
            row.Focused = true;
            _listQueue.EnsureVisible(row.Index);
            _listQueue.Focus();
            return true;
        }

        return false;
    }

    /// <summary>
    /// One short line after a dismissal, with Undo beside it while the reminder can still be put back.
    /// An empty message only clears the Undo affordance, so it never wipes an error already shown.
    /// </summary>
    public void ShowConfirmation(string message, string? undoSignature)
    {
        if (IsDisposed) return;
        _undoSignature = undoSignature;
        _undoLink.Visible = undoSignature is not null;
        if (!string.IsNullOrWhiteSpace(message)) ShowStatus(message, false);
    }

    /// <summary>
    /// A value that opens its record when the workspace has that screen. Without a target the text is
    /// still readable but muted, with the reason in its tooltip, so nothing looks clickable that is not.
    /// </summary>
    private Control HandOff(string text, Action<Guid>? open, Guid? id, string unavailable)
    {
        var shown = string.IsNullOrWhiteSpace(text) ? "—" : text;
        if (open is not null && id is { } target && target != Guid.Empty)
        {
            var link = new LinkLabel
            {
                AutoSize = true,
                Font = Theme.Body,
                LinkColor = Theme.Primary,
                ActiveLinkColor = Theme.PrimaryDark,
                LinkBehavior = LinkBehavior.HoverUnderline,
                TabStop = true,
                Text = shown,
                AccessibleName = shown,
                AccessibleDescription = "Opens the record behind this reminder."
            };
            link.LinkClicked += (_, _) =>
            {
                try
                {
                    open(target);
                }
                catch (Exception ex)
                {
                    AppLog.Error("ActionsView.HandOff", ex);
                    ShowStatus("That record could not be opened. Try again.", true);
                }
            };
            return link;
        }

        var muted = new Label
        {
            AutoSize = true,
            Font = Theme.Body,
            ForeColor = Theme.TextMuted,
            Text = shown
        };
        _actionToolTip.SetToolTip(muted, open is null ? unavailable : "No record behind this reminder.");
        return muted;
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        _statusLabel.Text = text;
        _statusLabel.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    private static readonly ActionKind[] GroupOrder =
    [
        ActionKind.PaymentOverdue,
        ActionKind.ViewingOutcomeMissing,
        ActionKind.ViewingSoon,
        ActionKind.PaymentDueSoon,
        ActionKind.LeadWentQuiet
    ];

    private static string GroupTitle(ActionKind kind) => kind switch
    {
        ActionKind.PaymentOverdue => "Payments overdue",
        ActionKind.ViewingOutcomeMissing => "Viewings without an outcome",
        ActionKind.ViewingSoon => "Viewings coming up",
        ActionKind.PaymentDueSoon => "Payments due soon",
        _ => "Leads gone quiet"
    };

    private void SelectionChanged()
    {
        _selected = _listQueue.SelectedItems.Count > 0
            ? _listQueue.SelectedItems[0].Tag as ActionItem
            : null;

        _detail.Clear();
        if (_selected is not { } item)
        {
            _detail.AddRow("Reminder", _inbox is null || _inbox.Items.Count == 0
                ? "Nothing needs attention right now."
                : "Select a reminder to see the record behind it.");
            UpdateActions();
            return;
        }

        _detail.AddRow("Type", ReminderText.KindLabel(item.Kind));
        _detail.AddRow("Contact", HandOff(item.ContactName, ShowContactRequested, item.ContactId,
            "Contacts are not part of your workspace."));
        _detail.AddRow("Parcel", HandOff(item.ParcelLabel, ShowParcelRequested, item.ParcelId,
            "The parcel map is not part of your workspace."));
        if (item.DealId is { } dealId)
            _detail.AddRow("Deal", HandOff("Open deal", ShowDealRequested, dealId,
                "Deals & payments are not part of your workspace."));
        _detail.AddRow("Agent", item.AgentName ?? "Unassigned");
        _detail.AddRow("What", item.Detail);
        if (item.DueOn is { } due)
            _detail.AddRow("Date", due.ToString("MMM d, yyyy", CultureInfo.CurrentCulture));
        if (item.Amount is { } amount)
            _detail.AddRow("Amount", "₱" + amount.ToString("N2", CultureInfo.GetCultureInfo("en-PH")));
        if (item.Kind is ActionKind.PaymentDueSoon or ActionKind.PaymentOverdue && item.ContactId is not null)
            _detail.AddRow("Payment reminder", ReminderActions(item));
        UpdateActions();
    }

    /// <summary>
    /// Copy text and Mark as texted. They are muted with the service's own reason when the role or plan
    /// cannot prepare a message; a customer without SMS consent is refused by the service on use.
    /// </summary>
    private Control ReminderActions(ActionItem item)
    {
        var host = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = Padding.Empty
        };

        var copy = new StyledButton
        {
            Text = "Copy text",
            AutoSize = true,
            Kind = ButtonKind.Secondary,
            Margin = new Padding(0, 0, Theme.SpaceSm, 0)
        };
        var mark = new StyledButton
        {
            Text = "Mark as texted",
            AutoSize = true,
            Kind = ButtonKind.Secondary
        };

        var can = _presenter?.CanPrepareReminder ?? false;
        var reason = can ? null : _presenter?.PrepareReminderUnavailableReason;
        ButtonStyle.ApplyAvailability(
            [
                new ButtonAvailability(copy, true, can, reason, ButtonKind.Secondary),
                new ButtonAvailability(mark, true, can, reason, ButtonKind.Secondary)
            ],
            _actionToolTip);

        copy.Click += async (_, _) => await CopyReminderAsync(item.Signature);
        mark.Click += async (_, _) => await MarkReminderTextedAsync(item.Signature);

        host.Controls.Add(copy);
        host.Controls.Add(mark);
        return host;
    }

    /// <summary>Puts the words on the clipboard. Nothing is sent and the reminder stays in the list.</summary>
    private async Task CopyReminderAsync(string signature)
    {
        if (_presenter is null) return;
        var prepared = await _presenter.PrepareReminderAsync(signature);
        if (IsDisposed) return;
        if (!prepared.Ok || prepared.Value is null)
        {
            ShowStatus(prepared.Message, true);
            return;
        }

        Clipboard.SetText(prepared.Value.Text);
        ShowStatus("Reminder text copied. Send it yourself, then mark it as texted.", false);
    }

    /// <summary>Records the message without dismissing the reminder.</summary>
    private async Task MarkReminderTextedAsync(string signature)
    {
        if (_presenter is null) return;
        var marked = await _presenter.MarkReminderTextedAsync(signature);
        if (IsDisposed) return;
        ShowStatus(marked.Message, !marked.Ok);
    }

    /// <summary>
    /// A role that can never dismiss or edit rules does not get the control at all; only a control
    /// that is momentarily inapplicable (nothing selected) stays visible and muted. The service
    /// refuses the same cases, so the screen is a courtesy only.
    /// </summary>
    private void UpdateActions()
    {
        var canDismiss = _presenter?.CanDismiss ?? false;
        string? reason;
        if (!canDismiss)
            reason = _presenter?.DismissUnavailableReason;
        else
            reason = _selected is null ? "Select a reminder to dismiss it." : null;

        // The rules editor follows the same courtesy rule as Dismiss: visible but muted for a role or
        // plan that cannot save, with the service's own reason in the tooltip.
        var canEditRules = _presenter?.CanEditRules ?? false;
        ButtonStyle.ApplyAvailability(
        [
            new(_dismissButton, canDismiss, canDismiss && _selected is not null, reason, ButtonKind.Secondary),
            new(_editRulesButton, canEditRules, canEditRules, null, ButtonKind.Secondary)
        ], _actionToolTip);

        // ApplyCore turns AutoSize back on, so the one-width row is restored after every pass.
        StyledButton.AlignWidths(_editRulesButton, _refreshButton, _dismissButton);
    }

    /// <summary>The reminder column fills the list; the "When" column is sized to its content.</summary>
    private void FitColumns()
    {
        if (_listQueue.ClientSize.Width <= 0) return;
        var whenWidth = Math.Max(
            TextRenderer.MeasureText("When", _listQueue.Font).Width + Theme.SpaceLg * 2,
            _listQueue.Items.Count == 0
                ? 0
                : _listQueue.Items.Cast<ListViewItem>().Max(item => TextRenderer.MeasureText(
                    item.SubItems.Count > 1 ? item.SubItems[1].Text : string.Empty,
                    _listQueue.Font).Width) + Theme.SpaceLg * 2);
        colWhen.Width = whenWidth;
        // The client width includes the vertical scrollbar's lane only while the list actually scrolls;
        // leave that lane out when it exists, or the columns end past the edge and Windows turns on a
        // horizontal bar for nothing. An empty queue has no lane, and the reminder column takes exactly
        // the width that is left: a 200px floor there was what raised a horizontal bar over an empty list.
        var lane = _listQueue.Items.Count == 0 ? 0 : SystemInformation.VerticalScrollBarWidth;
        var available = _listQueue.ClientSize.Width - whenWidth - lane - LogicalToDeviceUnits(Theme.SpaceSm);
        colReminder.Width = _listQueue.Items.Count == 0
            ? Math.Max(0, available)
            : Math.Max(LogicalToDeviceUnits(200), available);
    }

    private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";
}
