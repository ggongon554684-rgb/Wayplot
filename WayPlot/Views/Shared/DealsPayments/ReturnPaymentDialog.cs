using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.DealsPayments;

public partial class ReturnPaymentDialog : DialogBase
{
    private readonly FieldRow _errorRow;

    public ReturnPaymentDialog()
    {
        Heading = "Return payment";
        Text = "Return payment";

        var help = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = "This returns a pending payment entry to the Agent; it does not issue a refund."
        };
        txtNote = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MinimumSize = new Size(0, LogicalToDeviceUnits(96))
        };
        _errorRow = new FieldRow(new Label { AutoSize = true }) { LabelText = "Message" };

        var section = new FormSection("Review note");
        section.AddRows([
            new FieldRow(help) { LabelText = "Notice" },
            new FieldRow(txtNote) { LabelText = "Review note (optional)" },
            _errorRow
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // SaveAsync sets OK only after a successful return, so the button itself stays None.
        btnSave = AddFooterButton("Return payment", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not return the payment. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?, Task<ServiceResult<PaymentListItem>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<PaymentListItem>? Result { get; private set; }

    private async Task SaveAsync()
    {
        if (SaveHandler is null) return;

        _errorRow.ClearError();
        btnSave.Enabled = false;
        try
        {
            var result = await SaveHandler(txtNote.Text);
            if (IsDisposed) return;
            if (!result.Ok)
            {
                _errorRow.SetError(result.Message);
                return;
            }

            Result = result;
            DialogResult = DialogResult.OK;
        }
        finally
        {
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }
}
