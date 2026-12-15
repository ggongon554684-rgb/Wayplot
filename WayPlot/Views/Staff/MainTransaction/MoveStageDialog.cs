using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Staff.MainTransaction;

public sealed record MoveStageDialogResult(LeadStage TargetStage, string? Note, string? LostReason);

public partial class MoveStageDialog : DialogBase
{
    private IReadOnlyList<PipelineStageInfo> _stages = [];
    private readonly FieldRow _stageRow;
    private readonly FieldRow _noteRow;
    private sealed record StageChoice(LeadStage Stage, string Name);

    public MoveStageDialog() : this(new DefaultPipelineStageProvider().GetStages()) { }

    public MoveStageDialog(IReadOnlyList<PipelineStageInfo> stages)
    {
        _stages = stages;
        Heading = "Move lead stage";
        Text = "Move lead stage";

        cboStage = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        foreach (var stage in stages)
        {
            if (Enum.TryParse<LeadStage>(stage.Key, out var leadStage))
                cboStage.Items.Add(new StageChoice(leadStage, stage.Name));
        }
        cboStage.DisplayMember = nameof(StageChoice.Name);

        txtNote = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MaxLength = 0,
            MinimumSize = new Size(0, LogicalToDeviceUnits(88))
        };
        lblHelp = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = "Add an optional note to the stage history.",
            UseMnemonic = false
        };

        _stageRow = new FieldRow(cboStage) { LabelText = "Target stage", Required = true };
        _noteRow = new FieldRow(txtNote) { LabelText = "Notes (optional)" };
        var helpRow = new FieldRow(lblHelp) { LabelText = string.Empty };
        var section = new FormSection("Stage change");
        section.AddRows([_stageRow, _noteRow, helpRow]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        btnSave = AddFooterButton("Move stage", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        cboStage.SelectedIndexChanged += (_, _) => UpdateNotePrompt();
        btnSave.Click += (_, _) => Save();
        btnCancel.Click += (_, _) => Close();
        UpdateNotePrompt();
        FitToContent();
    }

    public MoveStageDialogResult? Result { get; private set; }

    public void SelectStage(LeadStage stage)
    {
        for (var index = 0; index < cboStage.Items.Count; index++)
        {
            if (cboStage.Items[index] is StageChoice choice && choice.Stage == stage)
            {
                cboStage.SelectedIndex = index;
                return;
            }
        }
    }

    private void UpdateNotePrompt()
    {
        var lost = cboStage.SelectedItem is StageChoice choice
            && choice.Stage == LeadStage.Lost;
        _noteRow.LabelText = lost ? "Notes / lost reason" : "Notes (optional)";
        _noteRow.Required = lost;
        lblHelp.Text = lost
            ? "Enter the reason for marking this lead Lost."
            : "Add an optional note to the stage history.";
    }

    private void Save()
    {
        _stageRow.ClearError();
        _noteRow.ClearError();
        if (cboStage.SelectedIndex < 0)
        {
            _stageRow.SetError("Select a target stage.");
            return;
        }

        if (cboStage.SelectedItem is not StageChoice choice)
        {
            _stageRow.SetError("Select a target stage.");
            return;
        }
        var targetStage = choice.Stage;
        var note = string.IsNullOrWhiteSpace(txtNote.Text) ? null : txtNote.Text.Trim();
        if (targetStage == LeadStage.Lost && note is null)
        {
            _noteRow.SetError("Enter the reason for marking this lead Lost.");
            return;
        }

        Result = new MoveStageDialogResult(
            targetStage,
            note,
            targetStage == LeadStage.Lost ? note : null);
        DialogResult = DialogResult.OK;
        Close();
    }
}
