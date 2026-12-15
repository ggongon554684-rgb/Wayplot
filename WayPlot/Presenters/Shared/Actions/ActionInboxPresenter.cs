using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.Campaigns;

namespace WayPlot.Presenters.Shared.Actions;

public interface IActionInboxView
{
    bool IsDisposed { get; }

    /// <summary>The reminder the user has selected, or null. Used to dismiss it.</summary>
    string? SelectedSignature { get; }

    void ShowInbox(ActionInbox inbox);
    void ShowStatus(string text, bool isError);

    /// <summary>
    /// One short line about a dismissal, with the reminder's signature when Undo is still possible and
    /// null when it is not. The view keeps the Undo affordance; the presenter keeps no state.
    /// </summary>
    void ShowConfirmation(string message, string? undoSignature);
}

/// <summary>
/// Drives the Tier B Actions screen. All reminders come from ActionInboxService; the presenter only
/// guards against out-of-order loads and reports a failure in one short sentence. The reminder periods
/// are edited through ActionRulesService, which holds the role and range rules.
/// </summary>
public sealed class ActionInboxPresenter(
    IActionInboxView view,
    IActionInboxService service,
    IActionRulesService rules,
    IMessageService messages)
{
    private int _latest;

    /// <summary>Whether this session may open the reminder-rules editor. The service still refuses every save.</summary>
    public bool CanEditRules => rules.CanEdit;

    /// <summary>Why editing the rules is refused here, or null when it is allowed.</summary>
    public string? EditRulesUnavailableReason => rules.EditUnavailableReason;

    public Task<ServiceResult<ActionRulesSnapshot>> GetRulesAsync() => rules.GetAsync();

    public Task<ServiceResult<ActionRulesSnapshot>> SaveRulesAsync(ActionRulesRequest request) =>
        rules.SaveAsync(request);

    /// <summary>Whether this session can dismiss a reminder at all. The service still refuses each dismissal.</summary>
    public bool CanDismiss => service.DismissPermission().Ok;

    /// <summary>
    /// Whether this session may prepare a payment reminder text. The service refuses every call, so a
    /// missing consent shows its own sentence when the button is used.
    /// </summary>
    public bool CanPrepareReminder => messages.TextPermission().Ok;

    public string? PrepareReminderUnavailableReason
    {
        get
        {
            var permission = messages.TextPermission();
            return permission.Ok ? null : permission.Message;
        }
    }

    public Task<ServiceResult<PaymentReminderText>> PrepareReminderAsync(string signature) =>
        messages.PreparePaymentReminderAsync(signature);

    public Task<ServiceResult<bool>> MarkReminderTextedAsync(string signature) =>
        messages.MarkPaymentReminderTextedAsync(signature);

    /// <summary>Why dismissing is refused for this session, or null when it is allowed.</summary>
    public string? DismissUnavailableReason
    {
        get
        {
            RuleResult permission = service.DismissPermission();
            return permission.Ok ? null : permission.Message;
        }
    }

    public async Task LoadAsync()
    {
        if (view.IsDisposed) return;
        var ticket = ++_latest;
        view.ShowStatus("Loading reminders...", false);
        try
        {
            var result = await service.LoadAsync();
            if (ticket != _latest || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowStatus(result.Message, true);
                return;
            }

            view.ShowInbox(result.Value);
        }
        catch (Exception)
        {
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not load the reminders. Try again.", true);
        }
    }

    /// <summary>
    /// Clears the selected reminder. The row leaves the list and the reload shows the new count; a
    /// refusal is reported in place, without clearing the selection.
    /// </summary>
    public async Task DismissAsync()
    {
        if (view.IsDisposed) return;
        if (string.IsNullOrWhiteSpace(view.SelectedSignature))
        {
            view.ShowStatus("Select a reminder to dismiss.", true);
            return;
        }

        var signature = view.SelectedSignature;
        var ticket = ++_latest;
        view.ShowStatus("Dismissing the reminder...", false);
        try
        {
            var result = await service.DismissAsync(signature);
            if (ticket != _latest || view.IsDisposed) return;
            if (!result.Ok)
            {
                view.ShowStatus(result.Message, true);
                return;
            }

            await LoadAsync();
            if (!view.IsDisposed)
                view.ShowConfirmation(result.Message, signature);
        }
        catch (Exception)
        {
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not dismiss the reminder. Try again.", true);
        }
    }

    /// <summary>
    /// Undo: puts back the reminder the confirmation line is still offering. The service removes only
    /// this person's own dismissal, so a stale Undo is refused rather than reopening somebody else's.
    /// </summary>
    public async Task UndoAsync(string signature)
    {
        if (view.IsDisposed) return;

        var ticket = ++_latest;
        view.ShowStatus("Restoring the reminder...", false);
        try
        {
            var result = await service.RestoreAsync(signature);
            if (ticket != _latest || view.IsDisposed) return;
            if (!result.Ok)
            {
                view.ShowStatus(result.Message, true);
                view.ShowConfirmation(string.Empty, null);
                return;
            }

            await LoadAsync();
            if (!view.IsDisposed)
                view.ShowConfirmation(result.Message, null);
        }
        catch (Exception)
        {
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not restore the reminder. Try again.", true);
        }
    }
}
