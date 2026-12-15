using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.MainTransaction;

public partial class PipelineStagesDialog : DialogBase
{
    private sealed record StageRow(
        PipelineStageAdminInfo Stage,
        Panel Panel,
        CheckBox Active,
        TextBox Name,
        Label Count);

    private readonly List<StageRow> _rows = [];
    private readonly int _expectedVersion;
    private readonly Func<PipelineStageSaveRequest, Task<ServiceResult<PipelineStageConfigSnapshot>>> _save;
    private readonly FieldRow _statusRow;

    public PipelineStagesDialog(
        PipelineStageAdminSnapshot snapshot,
        Func<PipelineStageSaveRequest, Task<ServiceResult<PipelineStageConfigSnapshot>>> save)
    {
        _expectedVersion = snapshot.ExpectedVersion;
        _save = save;
        Heading = "Configure pipeline stages";
        Text = "Configure pipeline stages";

        lblInstructions = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(620), 0),
            Text = "New, Closed and Lost are fixed. Keep at least one configurable stage active.",
            UseMnemonic = false
        };
        lblVersion = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = _expectedVersion == 0
                ? "No saved configuration yet (version 0)."
                : $"Current configuration version {_expectedVersion}.",
            UseMnemonic = false
        };
        lblNewFixed = NewFixedLabel("New (fixed; always first)");
        lblClosedFixed = NewFixedLabel("Closed (fixed; always before Lost)");
        lblLostFixed = NewFixedLabel("Lost (fixed; always last)");
        lblStatus = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            UseMnemonic = false
        };
        _statusRow = new FieldRow(lblStatus) { LabelText = "Status" };

        columnHeaders = new TableLayoutPanel
        {
            AutoSize = false,
            ColumnCount = 5,
            Dock = DockStyle.Fill,
            Height = LogicalToDeviceUnits(Theme.SpaceLg + Theme.SpaceMd),
            RowCount = 1
        };
        ApplyColumnStyles(columnHeaders);
        columnHeaders.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lblSlotHeader = NewHeaderLabel("Slot");
        lblActiveHeader = NewHeaderLabel("Active");
        lblNameHeader = NewHeaderLabel("Display name");
        lblCountHeader = NewHeaderLabel("Open leads");
        lblOrderHeader = NewHeaderLabel("Order");
        columnHeaders.Controls.Add(lblSlotHeader, 0, 0);
        columnHeaders.Controls.Add(lblActiveHeader, 1, 0);
        columnHeaders.Controls.Add(lblNameHeader, 2, 0);
        columnHeaders.Controls.Add(lblCountHeader, 3, 0);
        columnHeaders.Controls.Add(lblOrderHeader, 4, 0);

        flowStages = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            WrapContents = false
        };

        var section = new FormSection("Stage configuration");
        section.AddRows([
            new FieldRow(lblInstructions) { LabelText = string.Empty },
            new FieldRow(lblVersion) { LabelText = string.Empty },
            new FieldRow(lblNewFixed) { LabelText = string.Empty },
            new FieldRow(columnHeaders) { LabelText = string.Empty },
            new FieldRow(flowStages) { LabelText = string.Empty },
            new FieldRow(lblClosedFixed) { LabelText = string.Empty },
            new FieldRow(lblLostFixed) { LabelText = string.Empty },
            _statusRow
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.None);
        btnSave = AddFooterButton("Save", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        flowStages.SizeChanged += (_, _) =>
        {
            var width = Math.Max(
                LogicalToDeviceUnits(200),
                flowStages.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - LogicalToDeviceUnits(8));
            foreach (var row in _rows)
                row.Panel.Width = width;
        };

        foreach (var stage in snapshot.Stages.OrderBy(item => item.SortOrder))
            AddStageRow(stage);

        flowStages.MinimumSize = new Size(0, _rows.Sum(row => row.Panel.Height + row.Panel.Margin.Vertical));

        btnSave.Click += (_, _) => AsyncUiEvent.Run(
            this, SaveAsync, "Pipeline stages could not be saved. Reload and try again.");
        btnCancel.Click += (_, _) => Close();
        FitToContent();
        ClientSize = new Size(Math.Max(ClientSize.Width, LogicalToDeviceUnits(700)), ClientSize.Height);
    }

    /// <summary>
    /// Content-sized columns: fixed slot, checkbox, lead count and reorder buttons leave the
    /// remaining width to the display-name box, so headers never wrap and rows line up.
    /// </summary>
    private void ApplyColumnStyles(TableLayoutPanel table)
    {
        table.ColumnStyles.Clear();
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(92)));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(58)));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(82)));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(170)));
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<PipelineStageConfigSnapshot>? Result { get; private set; }

    private static Label NewFixedLabel(string text) => new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        Text = text,
        UseMnemonic = false
    };

    private static Label NewHeaderLabel(string text) => new()
    {
        AutoSize = true,
        Font = Theme.SmallBold,
        ForeColor = Theme.TextMuted,
        Text = text,
        UseMnemonic = false
    };

    private void AddStageRow(PipelineStageAdminInfo stage)
    {
        var rowHeight = LogicalToDeviceUnits(Theme.ControlHeight + Theme.SpaceXs);
        var rowPanel = new Panel
        {
            MinimumSize = new Size(0, rowHeight),
            Size = new Size(LogicalToDeviceUnits(200), rowHeight),
            Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(Theme.SpaceXs)),
            AccessibleName = $"{PipelineStageDefinition.Key(stage.Stage)} stage settings"
        };
        var layout = new TableLayoutPanel
        {
            ColumnCount = 5,
            RowCount = 1,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        ApplyColumnStyles(layout);
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var slot = new Label
        {
            Text = PipelineStageDefinition.Key(stage.Stage),
            AutoSize = true,
            Font = Theme.Body,
            ForeColor = Theme.TextPrimary,
            Anchor = AnchorStyles.Left,
            UseMnemonic = false,
            AccessibleName = $"{PipelineStageDefinition.Key(stage.Stage)} fixed stage slot"
        };
        var active = new CheckBox
        {
            Checked = stage.IsActive,
            AutoSize = true,
            Font = Theme.Body,
            ForeColor = Theme.TextPrimary,
            Anchor = AnchorStyles.Left,
            AccessibleName = $"Enable {PipelineStageDefinition.Key(stage.Stage)}"
        };
        var name = new TextBox
        {
            Text = stage.Name,
            MaxLength = 30,
            Font = Theme.Body,
            Dock = DockStyle.Fill,
            AccessibleName = $"{PipelineStageDefinition.Key(stage.Stage)} display name"
        };
        var count = new Label
        {
            Text = stage.OpenLeadCount.ToString(),
            AutoSize = true,
            Font = Theme.Body,
            ForeColor = Theme.TextPrimary,
            Anchor = AnchorStyles.Left,
            UseMnemonic = false,
            AccessibleName = $"Open leads in {PipelineStageDefinition.Key(stage.Stage)}: {stage.OpenLeadCount}"
        };
        var orderButtons = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = false,
            Margin = Padding.Empty
        };
        var up = new Button { Text = "Up", AutoSize = true, AccessibleName = $"Move {stage.Name} up" };
        var down = new Button { Text = "Down", AutoSize = true, AccessibleName = $"Move {stage.Name} down" };
        ButtonStyle.Apply(up, primary: false);
        ButtonStyle.Apply(down, primary: false);
        up.Click += (_, _) => MoveRow(rowPanel, -1);
        down.Click += (_, _) => MoveRow(rowPanel, 1);
        orderButtons.Controls.Add(up);
        orderButtons.Controls.Add(down);

        layout.Controls.Add(slot, 0, 0);
        layout.Controls.Add(active, 1, 0);
        layout.Controls.Add(name, 2, 0);
        layout.Controls.Add(count, 3, 0);
        layout.Controls.Add(orderButtons, 4, 0);
        rowPanel.Controls.Add(layout);
        flowStages.Controls.Add(rowPanel);
        _rows.Add(new StageRow(stage, rowPanel, active, name, count));
        rowPanel.Width = Math.Max(
            LogicalToDeviceUnits(200),
            flowStages.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - LogicalToDeviceUnits(8));
    }

    private void MoveRow(Panel rowPanel, int offset)
    {
        var index = _rows.FindIndex(row => row.Panel == rowPanel);
        var target = index + offset;
        if (index < 0 || target < 0 || target >= _rows.Count)
            return;

        (_rows[index], _rows[target]) = (_rows[target], _rows[index]);
        flowStages.SuspendLayout();
        flowStages.Controls.Clear();
        foreach (var row in _rows)
            flowStages.Controls.Add(row.Panel);
        flowStages.ResumeLayout();
    }

    private async Task SaveAsync()
    {
        btnSave.Enabled = false;
        _statusRow.ClearError();
        lblStatus.Text = string.Empty;
        try
        {
            var stages = _rows.Select((row, index) => new PipelineStageSetting(
                row.Stage.Stage,
                row.Name.Text.Trim(),
                index,
                row.Active.Checked)).ToList();
            var result = await _save(new PipelineStageSaveRequest(_expectedVersion, stages));
            if (IsDisposed) return;
            if (!result.Ok)
            {
                ShowStatus(result.Message, true);
                return;
            }

            Result = result;
            DialogResult = DialogResult.OK;
        }
        catch (Exception)
        {
            if (!IsDisposed)
                ShowStatus("Pipeline stages could not be saved. Reload and try again.", true);
        }
        finally
        {
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }

    private void ShowStatus(string message, bool isError)
    {
        _statusRow.ClearError();
        if (isError)
        {
            lblStatus.Text = string.Empty;
            _statusRow.SetError(message);
        }
        else
        {
            lblStatus.Text = message;
        }
    }
}
