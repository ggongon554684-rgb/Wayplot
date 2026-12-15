using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Shared.Campaigns;

/// <summary>
/// Asks why a campaign is being deleted. A reason is required, and the "Other" reason needs a short
/// note, so the dashboard can always report why a campaign stopped. The dialog decides nothing else:
/// who may delete what is the service's rule.
/// </summary>
public sealed class CampaignDeletionDialog : DialogBase
{
    private readonly Label _message = new()
    {
        AutoSize = true,
        Font = Theme.Body,
        ForeColor = Theme.TextPrimary
    };

    private readonly ComboBox _reason = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 420
    };

    private readonly Label _noteLabel = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        Text = "Note (needed for \"Other reason\")"
    };

    private readonly TextBox _note = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        Font = Theme.Body,
        ForeColor = Theme.TextPrimary,
        BackColor = Theme.Surface
    };

    private readonly Label _validation = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.ErrorText
    };

    private readonly StyledButton _confirm;
    private readonly StyledButton _cancel;
    private readonly ToolTip _tip = new();

    private readonly Label _basis = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted
    };

    public CampaignDeletionDialog(string campaignName, CampaignDeletionBasis? basis = null)
    {
        Heading = "Delete campaign";
        _message.Text = $"Delete '{campaignName}'? The row is kept with its reason, so the "
            + "dashboard can still report why the campaign stopped.";
        _message.MaximumSize = new Size(LogicalToDeviceUnits(460), 0);

        // The numbers BI computed for this campaign, and the reason they suggest. The person still
        // chooses; a suggestion is only a preselection they can change.
        _basis.Text = basis is null
            ? string.Empty
            : $"BI now: {basis.MetricsSnapshot}";
        _basis.MaximumSize = new Size(LogicalToDeviceUnits(460), 0);
        _basis.Visible = basis is not null;

        foreach (var reason in Enum.GetValues<CampaignDeletionReason>())
            _reason.Items.Add(new ReasonChoice(reason, CampaignService.DeletionReasonText(reason)));
        _reason.SelectedIndex = 0;
        if (basis?.SuggestedReason is { } suggested)
        {
            for (var index = 0; index < _reason.Items.Count; index++)
            {
                if (_reason.Items[index] is ReasonChoice choice && choice.Reason == suggested)
                {
                    _reason.SelectedIndex = index;
                    break;
                }
            }
        }

        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Theme.Surface
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.Controls.Add(_message, 0, 0);
        host.Controls.Add(_basis, 0, 1);
        host.Controls.Add(_reason, 0, 2);
        host.Controls.Add(_noteLabel, 0, 3);
        host.Controls.Add(_note, 0, 4);
        host.Controls.Add(_validation, 0, 5);
        ContentPanel.Controls.Add(host);

        _cancel = AddFooterButton("Keep", false, DialogResult.Cancel);
        _confirm = AddFooterButton("Delete", true, DialogResult.None);
        _confirm.Kind = ButtonKind.Danger;
        _confirm.Click += (_, _) => Confirm();
        _reason.SelectedIndexChanged += (_, _) => UpdateValidation();
        _note.TextChanged += (_, _) => UpdateValidation();
        UpdateValidation();
    }

    /// <summary>The reason the person chose.</summary>
    public CampaignDeletionReason Reason =>
        _reason.SelectedItem is ReasonChoice choice ? choice.Reason : CampaignDeletionReason.Other;

    /// <summary>The note typed for the reason, or null when the box is empty.</summary>
    public string? Note => string.IsNullOrWhiteSpace(_note.Text) ? null : _note.Text.Trim();

    private void Confirm()
    {
        if (Reason == CampaignDeletionReason.Other && Note is null)
        {
            _validation.Text = "Write a short note that explains the deletion.";
            _note.Focus();
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private void UpdateValidation()
    {
        var needsNote = Reason == CampaignDeletionReason.Other && Note is null;
        _validation.Text = needsNote ? "A note is needed for \"Other reason\"." : string.Empty;
        ButtonStyle.ApplyAvailability(
        [
            new ButtonAvailability(_confirm, true, !needsNote, "A note is needed for \"Other reason\".", true),
            new ButtonAvailability(_cancel, true, true, null, false)
        ], _tip);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tip.Dispose();
        base.Dispose(disposing);
    }

    private sealed record ReasonChoice(CampaignDeletionReason Reason, string Text)
    {
        public override string ToString() => Text;
    }
}
