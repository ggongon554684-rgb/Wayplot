using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Admin.DataCollection;

public partial class ReassignDialog : DialogBase
{
    private readonly Guid _parcelId;
    private readonly IReadOnlyList<ParcelAgentOption> _agents;
    private readonly FieldRow _agentRow;

    public ReassignDialog(Guid parcelId, IReadOnlyList<ParcelAgentOption> agents, Guid? currentStaffId)
    {
        _parcelId = parcelId;
        _agents = agents;
        Heading = "Reassign parcel";
        Text = "Reassign parcel";

        cboAgent = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        foreach (var agent in _agents)
            cboAgent.Items.Add(agent.FullName);
        var currentIndex = _agents.ToList().FindIndex(agent => agent.Id == currentStaffId);
        if (currentIndex >= 0)
            cboAgent.SelectedIndex = currentIndex;

        _agentRow = new FieldRow(cboAgent) { LabelText = "Active Agent", Required = true };
        var section = new FormSection("Parcel assignment");
        section.AddRow(_agentRow);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.None);
        btnSave = AddFooterButton("Reassign", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnCancel.Click += (_, _) => Close();
        btnSave.Click += (_, _) => Save();
        FitToContent();
    }

    public ReassignParcelRequest? Request { get; private set; }

    private void Save()
    {
        _agentRow.ClearError();
        if (cboAgent.SelectedIndex < 0)
        {
            _agentRow.SetError("Choose an active Agent.");
            return;
        }

        Request = new ReassignParcelRequest(_parcelId, _agents[cboAgent.SelectedIndex].Id);
        DialogResult = DialogResult.OK;
        Close();
    }
}
