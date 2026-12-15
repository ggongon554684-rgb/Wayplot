using System.ComponentModel;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Staff.MainTransaction;

public partial class SwitchLotDialog : DialogBase
{
    public SwitchLotDialog(Guid currentParcelId, string currentParcelLabel)
    {
        Heading = "Switch lot";
        Text = "Switch lot";

        lblCurrent = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = $"Current lot: {currentParcelLabel}",
            UseMnemonic = false
        };
        lblEffect = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(460), 0),
            Text = "This lead will be marked Lost and a new lead starts at New for the chosen lot.",
            UseMnemonic = false
        };
        picker = new ParcelPickerControl
        {
            Dock = DockStyle.Fill,
            ExcludeParcelId = currentParcelId,
            MinimumSize = new Size(0, LogicalToDeviceUnits(220))
        };
        txtReason = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MinimumSize = new Size(0, LogicalToDeviceUnits(72))
        };

        var section = new FormSection("Lot change");
        section.AddRows([
            new FieldRow(lblCurrent) { LabelText = string.Empty },
            new FieldRow(lblEffect) { LabelText = string.Empty },
            new FieldRow(picker) { LabelText = "Choose a new available lot", Required = true },
            new FieldRow(txtReason) { LabelText = "Reason (optional)" }
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        btnSave = AddFooterButton("Switch lot", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnSave.Enabled = false;

        picker.SelectedChanged += (_, _) => btnSave.Enabled = picker.SelectedParcel is not null;
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ParcelDto? SelectedParcel => picker.SelectedParcel;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Reason => txtReason.Text;

    public void SetParcels(IEnumerable<ParcelDto> parcels) => picker.SetParcels(parcels);
}
