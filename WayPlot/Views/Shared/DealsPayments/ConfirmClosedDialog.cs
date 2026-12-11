using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Shared.DealsPayments;

public partial class ConfirmClosedDialog : DialogBase
{
    private static readonly ParcelStatus[] ClosingStatuses = [ParcelStatus.Sold, ParcelStatus.Leased];

    public ConfirmClosedDialog()
    {
        Heading = "Confirm Closed";
        Text = "Confirm Closed";

        cboStatus = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        foreach (var status in ClosingStatuses)
            cboStatus.Items.Add(EnumText.Pretty(status));
        cboStatus.SelectedIndex = 0;

        var section = new FormSection("Parcel status");
        section.AddRow(new FieldRow(cboStatus) { LabelText = "Set the parcel status to", Required = true });
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // The handler sets OK only when a status is chosen, so the button itself stays None.
        btnConfirm = AddFooterButton("Confirm", true, DialogResult.None);
        AcceptButton = btnConfirm;
        CancelButton = btnCancel;
        btnConfirm.Click += (_, _) =>
        {
            if (cboStatus.SelectedIndex < 0) return;
            SelectedStatus = ClosingStatuses[cboStatus.SelectedIndex];
            DialogResult = DialogResult.OK;
        };
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ParcelStatus SelectedStatus { get; private set; } = ParcelStatus.Sold;
}
