using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Admin.DataCollection;

/// <summary>
/// DialogBase template: fields are FieldRows inside a FormSection, validation is inline in the
/// Danger colour and the actions are themed footer buttons. No absolute positions (S5/M8).
/// </summary>
public partial class ChangePriceDialog : DialogBase
{
    private readonly Guid _parcelId;
    private readonly FieldRow _priceRow;
    private readonly FieldRow _feeRow;

    public ChangePriceDialog(Guid parcelId, decimal price, decimal reservationFee)
    {
        _parcelId = parcelId;
        Heading = "Change price";
        Text = "Change price";

        numPrice = NewMoneyInput(price);
        numReservationFee = NewMoneyInput(reservationFee);
        _priceRow = new FieldRow(numPrice) { LabelText = "Price", Required = true };
        _feeRow = new FieldRow(numReservationFee) { LabelText = "Reservation fee" };

        var section = new FormSection("Parcel price");
        section.AddRows([_priceRow, _feeRow]);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        var save = AddFooterButton("Save", true, DialogResult.OK);
        AcceptButton = save;
        CancelButton = cancel;
        save.Click += (_, _) => Save();
        FitToContent();
    }

    public ChangeParcelPriceRequest? Request { get; private set; }

    private static NumericUpDown NewMoneyInput(decimal value) => new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 2,
        Increment = 1000,
        Maximum = decimal.MaxValue,
        Value = value
    };

    private void Save()
    {
        _priceRow.ClearError();
        _feeRow.ClearError();
        if (!_priceRow.IsValid)
        {
            _priceRow.SetError("Enter a price.");
            return;
        }
        if (numReservationFee.Value > numPrice.Value)
        {
            _feeRow.SetError("The reservation fee cannot be higher than the price.");
            return;
        }

        Request = new ChangeParcelPriceRequest(_parcelId, numPrice.Value, numReservationFee.Value);
        DialogResult = DialogResult.OK;
        Close();
    }
}
