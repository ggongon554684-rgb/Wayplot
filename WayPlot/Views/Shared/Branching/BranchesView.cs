using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.Presenters.Shared.Branching;
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.Views.Admin.Branching;

namespace WayPlot.Views.Shared.Branching;

/// <summary>
/// Tier C Branches & commission splits screen. Tenant Admins create, rename, deactivate branches
/// and configure per-branch Company / Branch / Agent commission splits; Branch Managers view their
/// own branch's agents, parcels, and split read-only with owner actions muted and explained.
/// </summary>
public partial class BranchesView : UserControl, IBranchesView, IScreenView
{
    private static readonly CultureInfo PesoCulture = CultureInfo.GetCultureInfo("en-PH");

    private BranchesPresenter? _presenter;
    private IReadOnlyList<BranchSummaryItem> _allBranches = [];
    private IReadOnlyList<BranchSummaryItem> _visibleBranches = [];
    private BranchDetailDto? _detail;
    private bool _suppressSelection;
    private bool _suppressSplitEvents;

    public BranchesView()
    {
        InitializeComponent();
        AddColumns();
        WireEvents();
        UpdateAvailability();
    }

    public string Title => "Branches & splits";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BranchesPresenter? Presenter
    {
        get => _presenter;
        set
        {
            _presenter = value;
            UpdateAvailability();
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode || _presenter is null) return;
        AsyncUiEvent.Run(this, () => _presenter.LoadAsync(), "Could not load branches.");
    }

    public void ShowBranches(IReadOnlyList<BranchSummaryItem> branches, Guid? selectBranchId = null)
    {
        if (IsDisposed) return;
        _allBranches = branches;
        ApplyFilter(selectBranchId ?? SelectedBranch()?.Id);
    }

    public void ShowDetail(BranchDetailDto? detail)
    {
        if (IsDisposed) return;
        _detail = detail;
        RenderDetail();
        UpdateAvailability();
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    private void AddColumns()
    {
        AddTextColumn(gridBranches, "Branch", 3);
        AddTextColumn(gridBranches, "Manager", 2);
        AddTextColumn(gridBranches, "Agents", 1, rightAlign: true);
        AddTextColumn(gridBranches, "Parcels", 1, rightAlign: true);
        AddTextColumn(gridBranches, "Split (C/B/A)", 2);

        AddTextColumn(gridAgents, "Name", 3);
        AddTextColumn(gridAgents, "Username", 2);
        AddTextColumn(gridAgents, "Role", 2);
        AddTextColumn(gridAgents, "Open leads", 1, rightAlign: true);
        AddTextColumn(gridAgents, "Parcels", 1, rightAlign: true);
        AddTextColumn(gridAgents, "Status", 1);

        AddTextColumn(gridParcels, "Label", 2);
        AddTextColumn(gridParcels, "Status", 2);
        AddTextColumn(gridParcels, "Assigned agent", 3);
        AddTextColumn(gridParcels, "Price", 2, rightAlign: true);
    }

    private static void AddTextColumn(DataGridView grid, string header, float fillWeight, bool rightAlign = false)
    {
        var column = new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            FillWeight = fillWeight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (rightAlign)
        {
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        grid.Columns.Add(column);
    }

    private void WireEvents()
    {
        btnRefresh.Click += (_, _) =>
        {
            if (_presenter is null) return;
            AsyncUiEvent.Run(this, () => _presenter.LoadAsync(SelectedBranch()?.Id), "Could not refresh branches.");
        };
        btnNewBranch.Click += (_, _) => AsyncUiEvent.Run(this, NewBranchAsync, "Could not create the branch.");
        btnRename.Click += (_, _) => AsyncUiEvent.Run(this, RenameBranchAsync, "Could not rename the branch.");
        btnDeactivate.Click += (_, _) => AsyncUiEvent.Run(this, DeactivateBranchAsync, "Could not deactivate the branch.");
        btnSaveSplit.Click += (_, _) => AsyncUiEvent.Run(this, SaveSplitAsync, "Could not save the commission split.");
        btnTransferParcel.Click += (_, _) => AsyncUiEvent.Run(this, TransferParcelAsync, "Could not transfer the parcel.");
        gridParcels.SelectionChanged += (_, _) => UpdateAvailability();
        txtSearch.TextChanged += (_, _) => ApplyFilter(SelectedBranch()?.Id);
        gridBranches.SelectionChanged += (_, _) =>
        {
            if (_suppressSelection || _presenter is null) return;
            UpdateAvailability();
            if (SelectedBranch() is { } branch)
                AsyncUiEvent.Run(this, () => _presenter.LoadDetailAsync(branch.Id), "Could not load branch details.");
        };
        nudCompany.ValueChanged += (_, _) => SplitInputChanged();
        nudBranchShare.ValueChanged += (_, _) => SplitInputChanged();
        nudAgentShare.ValueChanged += (_, _) => SplitInputChanged();
    }

    private void ApplyFilter(Guid? preferBranchId)
    {
        var term = txtSearch.Text.Trim();
        _visibleBranches = string.IsNullOrEmpty(term)
            ? _allBranches
            : _allBranches.Where(branch =>
                branch.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (branch.ManagerName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();

        _suppressSelection = true;
        try
        {
            gridBranches.Rows.Clear();
            foreach (var branch in _visibleBranches)
            {
                gridBranches.Rows.Add(
                    branch.Name,
                    branch.ManagerName ?? "Unassigned",
                    branch.ActiveAgentCount.ToString("N0", CultureInfo.CurrentCulture),
                    branch.ParcelCount.ToString("N0", CultureInfo.CurrentCulture),
                    FormatSplit(branch));
            }

            if (_visibleBranches.Count > 0)
            {
                var targetIndex = preferBranchId is { } id
                    ? _visibleBranches.ToList().FindIndex(branch => branch.Id == id)
                    : 0;
                if (targetIndex < 0) targetIndex = 0;
                gridBranches.Rows[targetIndex].Selected = true;
            }
        }
        finally
        {
            _suppressSelection = false;
        }

        UpdateAvailability();
        if (SelectedBranch() is { } selected && _presenter is not null)
            AsyncUiEvent.Run(this, () => _presenter.LoadDetailAsync(selected.Id), "Could not load branch details.");
        else
            ShowDetail(null);
    }

    private void RenderDetail()
    {
        summarySection.Clear();
        gridAgents.Rows.Clear();
        gridParcels.Rows.Clear();

        if (_detail is null)
        {
            summarySection.Heading = "Branch overview";
            summarySection.AddRow("Status", "Select a branch to inspect its agents, parcels, and commission split.");
            SetSplitInputs(0, 0, 0);
            return;
        }

        var s = _detail.Summary;
        summarySection.Heading = s.Name;
        summarySection.AddRow("Manager", s.ManagerName ?? "No active Branch Manager assigned");
        summarySection.AddRow("Agents", $"{s.ActiveAgentCount} active");
        summarySection.AddRow("Parcels", $"{s.ParcelCount} in this branch");
        summarySection.AddRow("Open leads", s.OpenLeadCount.ToString("N0", CultureInfo.CurrentCulture));
        summarySection.AddRow("Commission split", s.CompanyPercent is null
            ? "Uses workspace default commission rules"
            : $"{s.CompanyPercent:0.##}% Company / {s.BranchPercent:0.##}% Branch / {s.AgentPercent:0.##}% Agent");

        SetSplitInputs(
            s.CompanyPercent ?? 50m,
            s.BranchPercent ?? 20m,
            s.AgentPercent ?? 30m);

        foreach (var agent in _detail.Agents)
        {
            gridAgents.Rows.Add(
                agent.FullName,
                agent.Username,
                agent.Role,
                agent.OpenLeadCount.ToString("N0", CultureInfo.CurrentCulture),
                agent.ParcelCount.ToString("N0", CultureInfo.CurrentCulture),
                agent.IsActive ? "Active" : "Inactive");
        }

        foreach (var parcel in _detail.Parcels)
        {
            gridParcels.Rows.Add(
                parcel.Label,
                parcel.Status.ToString(),
                parcel.AssignedAgentName ?? "Unassigned",
                "₱" + parcel.Price.ToString("N2", PesoCulture));
        }
    }

    private void SetSplitInputs(decimal company, decimal branch, decimal agent)
    {
        _suppressSplitEvents = true;
        try
        {
            nudCompany.Value = Math.Clamp(company, 0m, 100m);
            nudBranchShare.Value = Math.Clamp(branch, 0m, 100m);
            nudAgentShare.Value = Math.Clamp(agent, 0m, 100m);
        }
        finally
        {
            _suppressSplitEvents = false;
        }
        UpdateSplitTotalLabel();
    }

    private void SplitInputChanged()
    {
        if (_suppressSplitEvents) return;
        UpdateSplitTotalLabel();
        UpdateAvailability();
    }

    private void UpdateSplitTotalLabel()
    {
        var total = nudCompany.Value + nudBranchShare.Value + nudAgentShare.Value;
        var check = BranchService.ValidateSplit(nudCompany.Value, nudBranchShare.Value, nudAgentShare.Value);
        lblSplitTotal.Text = check.Ok ? $"Total: {total:0.##}% (valid)" : check.Message;
        lblSplitTotal.ForeColor = check.Ok ? Theme.Positive : Theme.ErrorText;
    }

    private async Task NewBranchAsync()
    {
        if (_presenter is null || !_presenter.CanManageBranches) return;
        using var dialog = new BranchNameDialog("New branch", null, "Create");
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        var result = await _presenter.CreateAsync(dialog.BranchName);
        if (IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            return;
        }

        await _presenter.LoadAsync(result.Value.Id, result.Message);
    }

    private async Task RenameBranchAsync()
    {
        if (_presenter is null || !_presenter.CanManageBranches || SelectedBranch() is not { } branch) return;
        using var dialog = new BranchNameDialog("Rename branch", branch.Name, "Save");
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        var result = await _presenter.RenameAsync(branch.Id, dialog.BranchName, branch.BranchVersion);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }

        await _presenter.LoadAsync(branch.Id, result.Message);
    }

    private async Task DeactivateBranchAsync()
    {
        if (_presenter is null || !_presenter.CanManageBranches || SelectedBranch() is not { } branch) return;
        var confirmed = ConfirmationDialog.Show(
            FindForm(),
            "Deactivate branch",
            $"Deactivate {branch.Name}? Active staff, parcels, open leads, and active deals must be moved first.",
            "Deactivate",
            "Cancel",
            ButtonKind.Danger);
        if (confirmed != DialogResult.OK) return;

        var result = await _presenter.DeactivateAsync(branch.Id, branch.BranchVersion);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }

        await _presenter.LoadAsync(null, result.Message);
    }

    private async Task SaveSplitAsync()
    {
        if (_presenter is null || !_presenter.CanManageBranches || _detail is null) return;
        var summary = _detail.Summary;
        var result = await _presenter.SaveSplitAsync(
            summary.Id, nudCompany.Value, nudBranchShare.Value, nudAgentShare.Value, summary.SplitVersion);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }

        await _presenter.LoadAsync(summary.Id, result.Message);
    }

    /// <summary>
    /// Moves the selected parcel (and its open leads) to another active branch. This is how a
    /// Tenant Admin empties a branch before Deactivate, without editing parcels one by one.
    /// </summary>
    private async Task TransferParcelAsync()
    {
        if (_presenter is null || !_presenter.CanManageBranches
            || SelectedBranch() is not { } branch || SelectedParcel() is not { } parcel)
            return;

        var targets = _allBranches.Where(candidate => candidate.Id != branch.Id).ToList();
        if (targets.Count == 0)
        {
            ShowStatus("Create another branch first: there is nowhere to move this parcel.", true);
            return;
        }

        using var dialog = new TransferParcelBranchDialog(parcel.Label, branch.Name, targets, _presenter.GetDetailAsync);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.TargetBranchId is not { } targetBranchId)
            return;

        var result = await _presenter.TransferParcelBranchAsync(
            branch.Id, parcel.Id, targetBranchId, dialog.TargetAgentStaffId);
        if (IsDisposed) return;
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return;
        }

        await _presenter.LoadAsync(branch.Id, result.Message);
    }

    private BranchParcelItem? SelectedParcel() =>
        _detail is not null
            && gridParcels.SelectedRows.Count > 0
            && gridParcels.SelectedRows[0].Index >= 0
            && gridParcels.SelectedRows[0].Index < _detail.Parcels.Count
            ? _detail.Parcels[gridParcels.SelectedRows[0].Index]
            : null;

    private BranchSummaryItem? SelectedBranch() =>
        gridBranches.SelectedRows.Count > 0
            && gridBranches.SelectedRows[0].Index >= 0
            && gridBranches.SelectedRows[0].Index < _visibleBranches.Count
            ? _visibleBranches[gridBranches.SelectedRows[0].Index]
            : null;

    private void UpdateAvailability()
    {
        var canManage = _presenter?.CanManageBranches == true;
        var manageReason = _presenter?.ManageUnavailableReason ?? BranchService.OwnerOnlyMessage;
        var selected = SelectedBranch();
        var splitCheck = BranchService.ValidateSplit(nudCompany.Value, nudBranchShare.Value, nudAgentShare.Value);
        var parcel = SelectedParcel();
        var hasOtherBranch = selected is not null && _allBranches.Any(candidate => candidate.Id != selected.Id);

        nudCompany.Enabled = canManage && selected is not null;
        nudBranchShare.Enabled = canManage && selected is not null;
        nudAgentShare.Enabled = canManage && selected is not null;

        ButtonStyle.ApplyAvailability(
        [
            new ButtonAvailability(btnNewBranch, true, canManage, canManage ? null : manageReason, ButtonKind.Primary),
            new ButtonAvailability(btnRename, true, canManage && selected is not null,
                !canManage ? manageReason : selected is null ? "Select a branch first." : null, ButtonKind.Secondary),
            new ButtonAvailability(btnDeactivate, true, canManage && selected is not null,
                !canManage ? manageReason : selected is null ? "Select a branch first." : null, ButtonKind.Danger),
            new ButtonAvailability(btnTransferParcel, true, canManage && parcel is not null && hasOtherBranch,
                !canManage ? manageReason
                    : selected is null ? "Select a branch first."
                    : parcel is null ? "Select a parcel in Branch parcels first."
                    : hasOtherBranch ? null : "Create another branch first: there is nowhere to move this parcel.",
                ButtonKind.Secondary),
            new ButtonAvailability(btnSaveSplit, true, canManage && selected is not null && splitCheck.Ok,
                !canManage ? manageReason
                    : selected is null ? "Select a branch first."
                    : splitCheck.Ok ? null : splitCheck.Message,
                ButtonKind.Primary)
        ], actionToolTip);
    }

    private static string FormatSplit(BranchSummaryItem branch) =>
        branch.CompanyPercent is null
            ? "Default"
            : $"{branch.CompanyPercent:0.##}/{branch.BranchPercent:0.##}/{branch.AgentPercent:0.##}";
}
