using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.Presenters.Shell;
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.Branching;

/// <summary>
/// Modal dialog for moving a parcel (and its open leads) to another branch in Tier C, optionally
/// assigning an active Agent in the target branch.
/// </summary>
public sealed class TransferParcelBranchDialog : DialogBase
{
    private readonly ComboBox _branch = new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.Body,
        AccessibleName = "Target branch"
    };
    private readonly ComboBox _agent = new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.Body,
        AccessibleName = "Target branch agent"
    };
    private readonly Label _hint = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        UseMnemonic = false
    };
    private readonly StyledButton _transfer;
    private readonly StyledButton _cancel;
    private readonly ToolTip _toolTip = new();
    private readonly Func<Guid, Task<ServiceResult<BranchDetailDto>>>? _loadBranchDetail;

    public TransferParcelBranchDialog(
        string parcelLabel = "",
        string sourceBranchName = "",
        IReadOnlyList<BranchSummaryItem>? targetBranches = null,
        Func<Guid, Task<ServiceResult<BranchDetailDto>>>? loadBranchDetail = null)
    {
        _loadBranchDetail = loadBranchDetail;
        Heading = "Transfer parcel to another branch";
        Text = Heading;

        var targets = targetBranches ?? [];
        foreach (var branch in targets)
            _branch.Items.Add(new BranchOption(branch.Id, branch.Name));
        if (_branch.Items.Count > 0)
            _branch.SelectedIndex = 0;

        _agent.Items.Add(new AgentOption(null, "(Unassigned)"));
        _agent.SelectedIndex = 0;

        _hint.MaximumSize = new Size(LogicalToDeviceUnits(420), 0);
        _hint.Text = "Any open leads on this parcel will move with it. Parcels with active or pending deals cannot be transferred.";

        var section = new FormSection("Transfer details");
        section.AddRows([
            new FieldRow(new Label { AutoSize = true, Text = string.IsNullOrWhiteSpace(parcelLabel) ? "Parcel" : parcelLabel, UseMnemonic = false })
                { LabelText = "Parcel" },
            new FieldRow(new Label { AutoSize = true, Text = string.IsNullOrWhiteSpace(sourceBranchName) ? "Current branch" : sourceBranchName, UseMnemonic = false })
                { LabelText = "From branch" },
            new FieldRow(_branch) { LabelText = "To branch", Required = true },
            new FieldRow(_agent) { LabelText = "Assign agent" },
            new FieldRow(_hint)
        ]);
        AddSection(section);

        _cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _transfer = AddFooterButton("Transfer parcel", true, DialogResult.OK);
        AcceptButton = _transfer;
        CancelButton = _cancel;

        _branch.SelectedIndexChanged += (_, _) =>
        {
            UpdateAvailability();
            AsyncUiEvent.Run(this, LoadTargetAgentsAsync, "Could not load agents for the target branch.");
        };

        UpdateAvailability();
        FitToContent();
    }

    public Guid? TargetBranchId => (_branch.SelectedItem as BranchOption)?.Id;
    public Guid? TargetAgentStaffId => (_agent.SelectedItem as AgentOption)?.Id;

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode || _loadBranchDetail is null || TargetBranchId is null) return;
        AsyncUiEvent.Run(this, LoadTargetAgentsAsync, "Could not load agents for the target branch.");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _toolTip.Dispose();
        base.Dispose(disposing);
    }

    private async Task LoadTargetAgentsAsync()
    {
        if (_loadBranchDetail is null || TargetBranchId is not { } branchId) return;
        var result = await _loadBranchDetail(branchId);
        if (IsDisposed || TargetBranchId != branchId) return;

        _agent.Items.Clear();
        _agent.Items.Add(new AgentOption(null, "(Unassigned)"));
        if (result.Ok && result.Value is not null)
        {
            foreach (var member in result.Value.Agents
                         .Where(a => a.IsActive && StaffRolePolicy.IsAssignableAgentRole(a.Role))
                         .OrderBy(a => a.FullName, StringComparer.OrdinalIgnoreCase))
            {
                _agent.Items.Add(new AgentOption(member.Id, $"{member.FullName} ({member.Username})"));
            }
        }
        _agent.SelectedIndex = 0;
    }

    private void UpdateAvailability()
    {
        var hasTarget = TargetBranchId is not null;
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(_transfer, true, hasTarget,
                hasTarget ? null : "Create another branch before transferring parcels.", ButtonKind.Primary)],
            _toolTip);
    }

    private sealed record BranchOption(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record AgentOption(Guid? Id, string Name)
    {
        public override string ToString() => Name;
    }
}
