using System.ComponentModel;
using WayPlot.UI;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Staff.MainTransaction;

/// <summary>
/// Add-lead dialog on DialogBase. The agent filter is supplied by the caller from its presenter
/// permission member, so the view contains no role-name literal (S7/M8).
/// </summary>
public partial class AddLeadDialog : DialogBase
{
    public AddLeadDialog()
    {
        Heading = "Add lead";
        Text = "Add lead";

        picker = new ParcelPickerControl
        {
            Dock = DockStyle.Fill,
            MinimumSize = new Size(0, LogicalToDeviceUnits(220))
        };
        cboAgent = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = "DisplayName",
            Visible = false
        };
        txtNote = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MinimumSize = new Size(0, LogicalToDeviceUnits(72))
        };

        var parcelRow = new FieldRow(picker) { LabelText = "Available parcel", Required = true };
        agentRow = new FieldRow(cboAgent) { LabelText = "Assign to agent", Visible = false };
        var noteRow = new FieldRow(txtNote) { LabelText = "Note (optional)" };

        var section = new FormSection("Lead details");
        section.AddRows([parcelRow, agentRow, noteRow]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        btnSave = AddFooterButton("Add lead", true, DialogResult.OK);
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        picker.SelectedChanged += (_, _) => UpdateSave();
        cboAgent.SelectedIndexChanged += (_, _) => UpdateSave();
        btnSave.Click += (_, _) => DialogResult = DialogResult.OK;
        FitToContent();
        UpdateSave();
    }

    /// <summary>Decides which listed staff may receive the lead; supplied by the caller's presenter.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<StaffListItem, bool>? AgentFilter { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ParcelDto? SelectedParcel => picker.SelectedParcel;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Note => txtNote.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid? SelectedAgentId => cboAgent.SelectedItem is StaffListItem staff ? staff.Id : null;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowAgentPicker
    {
        set
        {
            agentRow.Visible = value;
            UpdateSave();
        }
    }

    public void SetParcels(IEnumerable<ParcelDto> parcels) => picker.SetParcels(parcels);

    public void SetAgents(IEnumerable<StaffListItem> staff)
    {
        cboAgent.Items.Clear();
        var filter = AgentFilter ?? (item => item.IsActive);
        foreach (var member in staff.Where(filter))
            cboAgent.Items.Add(member);
        if (cboAgent.Items.Count > 0) cboAgent.SelectedIndex = 0;
    }

    private void UpdateSave()
    {
        var agentReady = !agentRow.Visible || cboAgent.SelectedItem is StaffListItem;
        btnSave.Enabled = picker.SelectedParcel is not null && agentReady;
    }
}
