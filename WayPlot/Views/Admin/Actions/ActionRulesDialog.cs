using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.Actions;

/// <summary>
/// Tenant Admin editor for the reminder periods. The three numbers are the whole contract: they are the
/// only thing <see cref="ActionRulesJson"/> stores, and the Actions screen and the shell's bell both read
/// them on their next load, so saving here changes every inbox without a restart.
/// </summary>
public partial class ActionRulesDialog : DialogBase
{
    private int _expectedVersion;
    private readonly FieldRow _quietRow;

    public ActionRulesDialog()
    {
        Heading = "Reminder rules";
        Text = "Reminder rules";

        lblInstructions = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(520), 0),
            Text = "These periods decide when a reminder appears. They apply to every inbox in the workspace.",
            UseMnemonic = false
        };
        lblVersion = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = "No saved rules yet (version 0).",
            UseMnemonic = false
        };
        lblHelp = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(520), 0),
            Text = "A quiet lead is flagged after at least 1 day without activity. A viewing or a payment can be " +
                   "flagged on its own day (0) up to 60 days ahead.",
            UseMnemonic = false
        };
        lblStatus = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            UseMnemonic = false
        };

        nudQuietDays = NewDaysInput(1, 90);
        nudViewingLeadDays = NewDaysInput(0, 60);
        nudPaymentLeadDays = NewDaysInput(0, 60);

        _quietRow = new FieldRow(nudQuietDays) { LabelText = "Quiet lead after (days)", Required = true };
        var section = new FormSection("Reminder periods");
        section.AddRows([
            new FieldRow(lblInstructions) { LabelText = string.Empty },
            new FieldRow(lblVersion) { LabelText = "Saved rules" },
            _quietRow,
            new FieldRow(nudViewingLeadDays) { LabelText = "Flag a viewing this many days ahead" },
            new FieldRow(nudPaymentLeadDays) { LabelText = "Flag a payment this many days ahead" },
            new FieldRow(lblHelp) { LabelText = string.Empty },
            new FieldRow(lblStatus) { LabelText = "Status" }
        ]);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // DialogResult.None: SaveAsync sets OK itself only after the service answers.
        btnSave = AddFooterButton("Save rules", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = cancel;

        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save the reminder rules. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ActionRulesSnapshot Rules
    {
        set
        {
            _expectedVersion = value.Version;
            nudQuietDays.Value = Clamp(nudQuietDays, value.Rules.QuietDays);
            nudViewingLeadDays.Value = Clamp(nudViewingLeadDays, value.Rules.ViewingLeadDays);
            nudPaymentLeadDays.Value = Clamp(nudPaymentLeadDays, value.Rules.PaymentLeadDays);
            lblVersion.Text = value.Version == 0
                ? "Defaults (version 0). Saving keeps these periods for the workspace."
                : $"Current version {value.Version}; last changed by {value.ChangedBy} " +
                  $"on {value.ChangedAtUtc?.ToLocalTime():g}.";
        }
    }

    /// <summary>The service call, supplied by the screen so the dialog holds no service reference.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ActionRulesRequest, Task<ServiceResult<ActionRulesSnapshot>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<ActionRulesSnapshot>? Result { get; private set; }

    private static NumericUpDown NewDaysInput(int minimum, int maximum) => new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 0,
        Minimum = minimum,
        Maximum = maximum,
        Increment = 1
    };

    private async Task SaveAsync()
    {
        if (SaveHandler is null) return;

        _quietRow.ClearError();
        lblStatus.Text = string.Empty;
        btnSave.Enabled = false;
        try
        {
            var request = new ActionRulesRequest(
                (int)nudQuietDays.Value,
                (int)nudViewingLeadDays.Value,
                (int)nudPaymentLeadDays.Value,
                _expectedVersion);
            var result = await SaveHandler(request);
            if (IsDisposed) return;
            if (!result.Ok)
            {
                ShowError(result.Message);
                return;
            }

            Result = result;
            DialogResult = DialogResult.OK;
        }
        catch (Exception)
        {
            if (!IsDisposed) ShowError("The reminder rules could not be saved. Reload and try again.");
        }
        finally
        {
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }

    private void ShowError(string message)
    {
        lblStatus.Text = message;
        lblStatus.ForeColor = Theme.ErrorText;
        _quietRow.SetError(message);
    }

    private static decimal Clamp(NumericUpDown control, decimal value) =>
        Math.Clamp(value, control.Minimum, control.Maximum);
}
