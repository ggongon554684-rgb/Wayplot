using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.BusinessIntelligence;

/// <summary>
/// Tenant Admin editor for the documented scoring table: six point values, the inactive period and the two
/// band edges. Scores are computed on read, so a save changes the very next pipeline load, including the
/// Cold/Warm/Hot pills on the cards.
/// </summary>
public partial class LeadScoringRulesDialog : DialogBase
{
    private int _expectedVersion;
    private readonly FieldRow _capturedRow;

    public LeadScoringRulesDialog()
    {
        Heading = "Lead scoring rules";
        Text = "Lead scoring rules";

        lblInstructions = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(540), 0),
            Text = "Points are added as staff log customer activity, and the total sets the temperature. " +
                   "Scores are worked out when a lead is read, so a change applies immediately.",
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
        lblReplyHelp = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(540), 0),
            Text = "A reply is a logged call, text or email conversation. Messages the app sends are not " +
                   "logged as interactions, so they never add points.",
            UseMnemonic = false
        };
        lblStatus = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            UseMnemonic = false
        };

        nudCaptured = NewNumber(0, 100);
        nudReplied = NewNumber(0, 100);
        nudMultipleParcels = NewNumber(0, 100);
        nudViewingRequested = NewNumber(0, 100);
        nudViewingAttended = NewNumber(0, 100);
        nudInactivityPenalty = NewNumber(0, 100);
        nudInactivityDays = NewNumber(1, 365);
        nudWarmAt = NewNumber(1, 10000);
        nudHotAt = NewNumber(1, 10000);

        _capturedRow = new FieldRow(nudCaptured) { LabelText = "Lead captured", Required = true };

        var points = new FormSection("Points");
        points.AddRows([
            new FieldRow(lblInstructions) { LabelText = string.Empty },
            new FieldRow(lblVersion) { LabelText = "Saved rules" },
            _capturedRow,
            new FieldRow(nudReplied) { LabelText = "Customer replies" },
            new FieldRow(nudMultipleParcels) { LabelText = "More than one parcel" },
            new FieldRow(nudViewingRequested) { LabelText = "Requests a viewing" },
            new FieldRow(nudViewingAttended) { LabelText = "Attends a viewing" },
            new FieldRow(nudInactivityPenalty) { LabelText = "Penalty per inactive period" },
            new FieldRow(nudInactivityDays) { LabelText = "Inactive period (days)" },
            new FieldRow(lblReplyHelp) { LabelText = string.Empty }
        ]);
        AddSection(points);

        var bands = new FormSection("Temperature bands");
        bands.AddRows([
            new FieldRow(nudWarmAt) { LabelText = "Warm from this score" },
            new FieldRow(nudHotAt) { LabelText = "Hot from this score" },
            new FieldRow(lblStatus) { LabelText = "Status" }
        ]);
        AddSection(bands);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // DialogResult.None: SaveAsync sets OK itself only after the service answers.
        btnSave = AddFooterButton("Save rules", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = cancel;

        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save the lead scoring rules. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LeadScoringRulesSnapshot Rules
    {
        set
        {
            _expectedVersion = value.Version;
            var rules = value.Rules;
            nudCaptured.Value = Clamp(nudCaptured, rules.Captured);
            nudReplied.Value = Clamp(nudReplied, rules.Replied);
            nudMultipleParcels.Value = Clamp(nudMultipleParcels, rules.MultipleParcels);
            nudViewingRequested.Value = Clamp(nudViewingRequested, rules.ViewingRequested);
            nudViewingAttended.Value = Clamp(nudViewingAttended, rules.ViewingAttended);
            nudInactivityPenalty.Value = Clamp(nudInactivityPenalty, rules.InactivityPenalty);
            nudInactivityDays.Value = Clamp(nudInactivityDays, rules.InactivityDays);
            nudWarmAt.Value = Clamp(nudWarmAt, rules.WarmAt);
            nudHotAt.Value = Clamp(nudHotAt, rules.HotAt);
            lblVersion.Text = value.Version == 0
                ? "Documented defaults (version 0). Saving keeps these rules for the workspace."
                : $"Current version {value.Version}; last changed by {value.ChangedBy} " +
                  $"on {value.ChangedAtUtc?.ToLocalTime():g}.";
        }
    }

    /// <summary>The service call, supplied by the screen so the dialog holds no service reference.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<LeadScoringRulesRequest, Task<ServiceResult<LeadScoringRulesSnapshot>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<LeadScoringRulesSnapshot>? Result { get; private set; }

    private static NumericUpDown NewNumber(int minimum, int maximum) => new()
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

        _capturedRow.ClearError();
        lblStatus.Text = string.Empty;
        btnSave.Enabled = false;
        try
        {
            var request = new LeadScoringRulesRequest(
                (int)nudCaptured.Value,
                (int)nudReplied.Value,
                (int)nudMultipleParcels.Value,
                (int)nudViewingRequested.Value,
                (int)nudViewingAttended.Value,
                (int)nudInactivityPenalty.Value,
                (int)nudInactivityDays.Value,
                (int)nudWarmAt.Value,
                (int)nudHotAt.Value,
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
            if (!IsDisposed) ShowError("The lead scoring rules could not be saved. Reload and try again.");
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
        _capturedRow.SetError(message);
    }

    private static decimal Clamp(NumericUpDown control, decimal value) =>
        Math.Clamp(value, control.Minimum, control.Maximum);
}
