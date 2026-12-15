using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.DealsPayments;

public partial class CommissionRulesDialog : DialogBase
{
    private static readonly CommissionCalculationType[] CalculationTypes =
        Enum.GetValues<CommissionCalculationType>();
    private static readonly CommissionPayableTiming[] PayableTimings =
        Enum.GetValues<CommissionPayableTiming>();
    private IReadOnlyList<CommissionOverrideTarget> _targets = Array.Empty<CommissionOverrideTarget>();
    private int _expectedVersion;
    private readonly FieldRow _commissionTypeRow;
    private readonly FieldRow _branchManagerRow;
    private readonly FieldRow _branchSplitNoteRow;

    public CommissionRulesDialog()
    {
        Heading = "Commission and referral rules";
        Text = "Commission rules";

        cboCommissionType = NewCombo();
        cboReferralType = NewCombo();
        cboPayableTiming = NewCombo();

        nudCommissionAmount = NewMoneyInput();
        nudCommissionAmount.Maximum = 9999999999999999.99m;
        nudReferralAmount = NewMoneyInput();
        nudReferralAmount.Maximum = 9999999999999999.99m;
        nudAgentShare = NewPercentInput();
        nudCompanyShare = NewPercentInput();
        nudBranchManagerShare = NewPercentInput();

        lblCurrentVersion = new Label
        {
            AutoSize = true,
            Text = "No rules saved yet (version 0).",
            UseMnemonic = false
        };
        lblShareHelp = new Label
        {
            AutoSize = true,
            Text = "Recipient shares must total exactly 100%.",
            UseMnemonic = false
        };

        colAgentTarget = new DataGridViewComboBoxColumn
        {
            HeaderText = "Active Agent",
            Name = "AgentTarget",
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        colAgentType = new DataGridViewComboBoxColumn
        {
            HeaderText = "Calculation",
            Name = "Type",
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        colAgentAmount = new DataGridViewTextBoxColumn
        {
            HeaderText = "Rate or amount",
            Name = "Amount",
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        dgvAgentOverrides = NewGrid([colAgentTarget, colAgentType, colAgentAmount]);

        colParcelTarget = new DataGridViewComboBoxColumn
        {
            HeaderText = "Parcel",
            Name = "ParcelTarget",
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        colParcelType = new DataGridViewComboBoxColumn
        {
            HeaderText = "Calculation",
            Name = "Type",
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        colParcelAmount = new DataGridViewTextBoxColumn
        {
            HeaderText = "Rate or amount",
            Name = "Amount",
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        dgvParcelOverrides = NewGrid([colParcelTarget, colParcelType, colParcelAmount]);

        listHistory = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = Theme.Small,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text
        };

        var instructions = new Label
        {
            AutoSize = true,
            Text = "Set the total commission and the recipient shares. Each save is retained in the rule history.",
            UseMnemonic = false
        };
        var overridesHelp = new Label
        {
            AutoSize = true,
            Text = "Commission amount overrides (Agent takes precedence over parcel)",
            UseMnemonic = false
        };

        _commissionTypeRow = new FieldRow(cboCommissionType)
        {
            LabelText = "Commission calculation",
            Required = true
        };
        _branchManagerRow = new FieldRow(nudBranchManagerShare) { LabelText = "Branch Manager %" };
        _branchSplitNoteRow = new FieldRow(new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(520), 0),
            Text = "These shares are the workspace default. A branch with its own split in Branches & splits " +
                   "uses that split instead for its deals.",
            UseMnemonic = false
        })
        { Visible = false };

        var section = new FormSection("Rules");
        section.AddRows([
            new FieldRow(instructions),
            new FieldRow(lblCurrentVersion) { LabelText = "Saved rules" },
            _commissionTypeRow,
            new FieldRow(nudCommissionAmount) { LabelText = "Total commission rate or amount", Required = true },
            new FieldRow(lblShareHelp) { LabelText = "Recipient shares" },
            new FieldRow(nudAgentShare) { LabelText = "Agent %", Required = true },
            new FieldRow(nudCompanyShare) { LabelText = "Company %", Required = true },
            _branchManagerRow,
            _branchSplitNoteRow,
            new FieldRow(cboReferralType) { LabelText = "Referral bonus calculation", Required = true },
            new FieldRow(nudReferralAmount) { LabelText = "Referral rate or amount", Required = true },
            new FieldRow(cboPayableTiming) { LabelText = "When payouts become payable", Required = true },
            new FieldRow(overridesHelp)
        ]);
        AddFillingGridRow(section, dgvAgentOverrides, "Per-Agent overrides");
        AddFillingGridRow(section, dgvParcelOverrides, "Per-parcel overrides");
        AddFillingListRow(section, listHistory, "Rule change history");
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // DialogResult.None: SaveAsync sets OK itself only after the service answers.
        btnSave = AddFooterButton("Save rules", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = cancel;

        foreach (var type in CalculationTypes)
        {
            cboCommissionType.Items.Add(EnumText.Pretty(type));
            cboReferralType.Items.Add(EnumText.Pretty(type));
        }
        foreach (var timing in PayableTimings)
            cboPayableTiming.Items.Add(EnumText.Pretty(timing));

        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save commission rules. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CommissionRulesSnapshot Rules
    {
        set
        {
            listHistory.Items.Clear();
            foreach (var version in value.History.OrderByDescending(item => item.Version))
                listHistory.Items.Add(HistoryLine(version));

            if (value.Current is not { } current)
            {
                _expectedVersion = 0;
                lblCurrentVersion.Text = "No rules saved yet (version 0).";
                return;
            }
            _expectedVersion = current.Version;
            lblCurrentVersion.Text = current.Version == 0
                ? "Default rules (version 0). Save to keep these rules for future deals."
                : $"Current version {current.Version}; last changed by {current.ChangedBy} " +
                  $"on {current.ChangedAtUtc.ToLocalTime():g}.";
            cboCommissionType.SelectedIndex = Array.IndexOf(CalculationTypes, current.CommissionType);
            nudCommissionAmount.Value = Clamp(nudCommissionAmount, current.CommissionAmount);
            nudAgentShare.Value = Clamp(nudAgentShare, current.AgentSharePercent);
            nudCompanyShare.Value = Clamp(nudCompanyShare, current.CompanySharePercent);
            nudBranchManagerShare.Value = Clamp(nudBranchManagerShare, current.BranchManagerSharePercent);
            cboReferralType.SelectedIndex = Array.IndexOf(CalculationTypes, current.ReferralType);
            nudReferralAmount.Value = Clamp(nudReferralAmount, current.ReferralAmount);
            cboPayableTiming.SelectedIndex = Array.IndexOf(PayableTimings, current.PayableTiming);
            LoadOverrides(current.Overrides ?? []);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<CommissionOverrideTarget> Targets
    {
        set
        {
            _targets = value;
            ConfigureGrid(dgvAgentOverrides, CommissionOverrideScope.Agent, value);
            ConfigureGrid(dgvParcelOverrides, CommissionOverrideScope.Parcel, value);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasBranching
    {
        set
        {
            _branchManagerRow.Visible = value;
            _branchSplitNoteRow.Visible = value;
            lblShareHelp.Text = value
                ? "Agent, company, and Branch Manager shares must total exactly 100%."
                : "Agent and Company shares must total exactly 100%.";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CommissionRulesRequest, Task<ServiceResult<CommissionRulesSnapshot>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<CommissionRulesSnapshot>? Result { get; private set; }

    private static ComboBox NewCombo() => new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private static NumericUpDown NewMoneyInput() => new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 2,
        Minimum = 0,
        ThousandsSeparator = true
    };

    private static NumericUpDown NewPercentInput() => new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 2,
        Maximum = 100
    };

    private DataGridView NewGrid(IEnumerable<DataGridViewColumn> columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = true,
            AllowUserToDeleteRows = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EditMode = DataGridViewEditMode.EditOnEnter,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.CellSelect,
            MinimumSize = new Size(0, LogicalToDeviceUnits(110))
        };
        grid.Columns.AddRange(columns.ToArray());
        Theme.StyleGrid(grid);
        return grid;
    }

    private void AddFillingGridRow(FormSection section, DataGridView grid, string label)
    {
        var row = new FieldRow(grid)
        {
            LabelText = label,
            AutoSize = false,
            MinimumSize = new Size(0, LogicalToDeviceUnits(140))
        };
        section.AddRow(row);
        section.RowStyles[section.RowCount - 1] = new RowStyle(SizeType.Percent, 100F);
    }

    private void AddFillingListRow(FormSection section, ListBox list, string label)
    {
        var row = new FieldRow(list)
        {
            LabelText = label,
            AutoSize = false,
            MinimumSize = new Size(0, LogicalToDeviceUnits(160))
        };
        section.AddRow(row);
        section.RowStyles[section.RowCount - 1] = new RowStyle(SizeType.Percent, 100F);
    }

    private async Task SaveAsync()
    {
        if (SaveHandler is null) return;
        if (cboCommissionType.SelectedIndex < 0 || cboReferralType.SelectedIndex < 0
            || cboPayableTiming.SelectedIndex < 0)
        {
            ShowError("Choose a calculation type and payout timing.");
            return;
        }

        _commissionTypeRow.ClearError();
        btnSave.Enabled = false;
        try
        {
            if (!TryReadOverrides(out var overrides))
                return;
            var request = new CommissionRulesRequest(
                CalculationTypes[cboCommissionType.SelectedIndex],
                nudCommissionAmount.Value,
                nudAgentShare.Value,
                nudCompanyShare.Value,
                _branchManagerRow.Visible ? nudBranchManagerShare.Value : 0,
                CalculationTypes[cboReferralType.SelectedIndex],
                nudReferralAmount.Value,
                PayableTimings[cboPayableTiming.SelectedIndex],
                _expectedVersion,
                overrides);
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
            if (!IsDisposed) ShowError("Commission rules could not be saved. Reload and try again.");
        }
        finally
        {
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }

    private void ShowError(string message) => _commissionTypeRow.SetError(message);

    private static decimal Clamp(NumericUpDown control, decimal value) =>
        Math.Clamp(value, control.Minimum, control.Maximum);

    private static string HistoryLine(CommissionRulesVersion version)
    {
        var type = EnumText.Pretty(version.CommissionType);
        var amount = version.CommissionType == CommissionCalculationType.Percent
            ? $"{version.CommissionAmount.ToString("N2", CultureInfo.InvariantCulture)}%"
            : $"₱{version.CommissionAmount.ToString("N2", CultureInfo.InvariantCulture)}";
        var referralType = EnumText.Pretty(version.ReferralType);
        var referralAmount = version.ReferralType == CommissionCalculationType.Percent
            ? $"{version.ReferralAmount.ToString("N2", CultureInfo.InvariantCulture)}%"
            : $"₱{version.ReferralAmount.ToString("N2", CultureInfo.InvariantCulture)}";
        return $"v{version.Version} — {version.ChangedAtUtc.ToLocalTime():g} — {version.ChangedBy} — " +
            $"{type} {amount}; shares A/C/BM {version.AgentSharePercent:N2}/{version.CompanySharePercent:N2}/{version.BranchManagerSharePercent:N2}; " +
            $"referral {referralType} {referralAmount}; {EnumText.Pretty(version.PayableTiming)}";
    }

    private void LoadOverrides(IReadOnlyList<CommissionRuleOverride> overrides)
    {
        dgvAgentOverrides.Rows.Clear();
        dgvParcelOverrides.Rows.Clear();
        foreach (var item in overrides)
        {
            var grid = item.Scope == CommissionOverrideScope.Agent ? dgvAgentOverrides : dgvParcelOverrides;
            var targetColumn = item.Scope == CommissionOverrideScope.Agent ? "AgentTarget" : "ParcelTarget";
            if (!_targets.Any(target => target.Scope == item.Scope && target.Id == item.TargetId))
            {
                if (grid.Columns[targetColumn] is not DataGridViewComboBoxColumn column)
                    throw new InvalidOperationException("Commission override target column is unavailable.");
                var choices = (column.DataSource as IReadOnlyList<CommissionOverrideTarget>
                    ?? Array.Empty<CommissionOverrideTarget>()).ToList();
                choices.Add(new CommissionOverrideTarget(item.Scope, item.TargetId, $"Unavailable ({item.TargetId})"));
                column.DataSource = choices;
            }
            var rowIndex = grid.Rows.Add();
            grid.Rows[rowIndex].Cells[targetColumn].Value = item.TargetId;
            grid.Rows[rowIndex].Cells["Type"].Value = item.Type;
            grid.Rows[rowIndex].Cells["Amount"].Value = item.Amount.ToString(CultureInfo.CurrentCulture);
        }
    }

    private static void ConfigureGrid(
        DataGridView grid, CommissionOverrideScope scope, IReadOnlyList<CommissionOverrideTarget> targets)
    {
        var targetColumn = (DataGridViewComboBoxColumn)grid.Columns[0];
        targetColumn.DataSource = targets.Where(target => target.Scope == scope).ToList();
        targetColumn.DisplayMember = nameof(CommissionOverrideTarget.Display);
        targetColumn.ValueMember = nameof(CommissionOverrideTarget.Id);
        var typeColumn = (DataGridViewComboBoxColumn)grid.Columns[1];
        typeColumn.DataSource = CalculationTypes.ToList();
    }

    private bool TryReadOverrides(out IReadOnlyList<CommissionRuleOverride> overrides)
    {
        var result = new List<CommissionRuleOverride>();
        if (!TryReadGrid(dgvAgentOverrides, CommissionOverrideScope.Agent, "AgentTarget", result)
            || !TryReadGrid(dgvParcelOverrides, CommissionOverrideScope.Parcel, "ParcelTarget", result))
        {
            ShowError("Choose a target, calculation type, and valid amount for each override row.");
            overrides = Array.Empty<CommissionRuleOverride>();
            return false;
        }
        overrides = result;
        return true;
    }

    private static bool TryReadGrid(
        DataGridView grid,
        CommissionOverrideScope scope,
        string targetColumn,
        ICollection<CommissionRuleOverride> overrides)
    {
        grid.EndEdit();
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            if (row.Cells[targetColumn].Value is not Guid targetId
                || row.Cells["Type"].Value is not CommissionCalculationType type
                || !decimal.TryParse(Convert.ToString(row.Cells["Amount"].Value),
                    NumberStyles.Number, CultureInfo.CurrentCulture, out var amount))
                return false;
            overrides.Add(new CommissionRuleOverride(scope, targetId, type, amount));
        }
        return true;
    }
}
