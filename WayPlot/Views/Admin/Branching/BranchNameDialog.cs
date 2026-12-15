using WayPlot.domain.Services.Admin.Admin;
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Admin.Branching;

/// <summary>Modal dialog for creating or renaming a Tier C branch.</summary>
public sealed class BranchNameDialog : DialogBase
{
    private readonly TextBox _name = new()
    {
        Dock = DockStyle.Fill,
        Font = Theme.Body,
        MaxLength = BranchService.NameMaxLength,
        AccessibleName = "Branch name"
    };
    private readonly StyledButton _save;
    private readonly StyledButton _cancel;
    private readonly ToolTip _toolTip = new();

    public BranchNameDialog(string heading = "New branch", string? initialName = null, string saveText = "Save")
    {
        Heading = string.IsNullOrWhiteSpace(heading) ? "Branch" : heading;
        Text = Heading;
        _name.Text = initialName ?? string.Empty;

        var section = new FormSection("Branch details");
        section.AddRow(new FieldRow(_name) { LabelText = "Branch name", Required = true });
        AddSection(section);

        _cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _save = AddFooterButton(string.IsNullOrWhiteSpace(saveText) ? "Save" : saveText, true, DialogResult.OK);
        AcceptButton = _save;
        CancelButton = _cancel;

        _name.TextChanged += (_, _) => UpdateAvailability();
        UpdateAvailability();
        FitToContent();
    }

    public string BranchName => _name.Text.Trim();

    protected override void Dispose(bool disposing)
    {
        if (disposing) _toolTip.Dispose();
        base.Dispose(disposing);
    }

    private void UpdateAvailability()
    {
        var valid = !string.IsNullOrWhiteSpace(_name.Text);
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(_save, true, valid, valid ? null : "Enter a branch name first.", ButtonKind.Primary)],
            _toolTip);
    }
}
