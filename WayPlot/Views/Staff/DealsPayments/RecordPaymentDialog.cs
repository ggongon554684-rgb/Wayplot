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

namespace WayPlot.Views.Staff.DealsPayments;

public partial class RecordPaymentDialog : DialogBase
{
    private static readonly PaymentMethod[] Methods = Enum.GetValues<PaymentMethod>();
    private readonly FieldRow _errorRow;
    private readonly Label _proofFileName = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        Text = "None attached",
        UseMnemonic = false,
        Margin = new Padding(0, 6, Theme.SpaceSm, 0)
    };
    private readonly StyledButton _attachProofButton = new()
    {
        Text = "Attach receipt...",
        Kind = ButtonKind.Secondary,
        AutoSize = true
    };
    private readonly StyledButton _clearProofButton = new()
    {
        Text = "Clear",
        Kind = ButtonKind.Secondary,
        AutoSize = true,
        Visible = false
    };
    private string? _proofName;
    private byte[]? _proofBytes;
    private DealListItem? _deal;
    private decimal? _prefillAmount;

    public RecordPaymentDialog()
    {
        Heading = "Record payment";
        Text = "Record payment";

        lblDeal = new Label { AutoSize = true, Font = Theme.BodyBold, ForeColor = Theme.TextPrimary };
        lblBalance = new Label { AutoSize = true, Font = Theme.Small, ForeColor = Theme.TextMuted };
        dtpPaidAt = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short };
        txtReceipt = new TextBox { Dock = DockStyle.Fill, MaxLength = 50 };
        nudAmount = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            Minimum = 0M,
            Maximum = 9999999999999999.99m,
            ThousandsSeparator = true
        };
        cboMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _errorRow = new FieldRow(new Label { AutoSize = true }) { LabelText = "Message" };

        var proofRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true
        };
        proofRow.Controls.Add(_attachProofButton);
        proofRow.Controls.Add(_clearProofButton);
        proofRow.Controls.Add(_proofFileName);
        _attachProofButton.Click += (_, _) => ChooseProofFile();
        _clearProofButton.Click += (_, _) => ClearProof();

        foreach (var method in Methods)
            cboMethod.Items.Add(EnumText.Pretty(method));
        cboMethod.SelectedIndex = 0;

        var section = new FormSection("Payment details");
        section.AddRows([
            new FieldRow(lblDeal) { LabelText = "Selected deal" },
            new FieldRow(lblBalance),
            new FieldRow(dtpPaidAt) { LabelText = "Payment date", Required = true },
            new FieldRow(txtReceipt) { LabelText = "Receipt number" },
            new FieldRow(nudAmount) { LabelText = "Amount (partial payments allowed)", Required = true },
            new FieldRow(cboMethod) { LabelText = "Payment method", Required = true },
            new FieldRow(proofRow) { LabelText = "Proof of payment (optional)" },
            _errorRow
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // SaveAsync sets OK only after a successful save, so the button itself stays None.
        btnSave = AddFooterButton("Record payment", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save the payment. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DealListItem? Deal
    {
        set
        {
            _deal = value;
            if (value is null) return;

            lblDeal.Text = $"{value.ContactName} — {value.ParcelLabel}";
            lblBalance.Text = $"Remaining balance: ₱{value.RemainingBalance.ToString("N2", CultureInfo.InvariantCulture)}";
            nudAmount.Value = Math.Min(value.RemainingBalance, nudAmount.Maximum);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<RecordPaymentRequest, Task<ServiceResult<PaymentListItem>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<AddDealDocumentRequest, Task<ServiceResult<DocumentListItem>>>? AttachProofHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? ProofAttachmentNote { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal? PrefillAmount
    {
        get => _prefillAmount;
        set
        {
            _prefillAmount = value;
            if (value is > 0)
                nudAmount.Value = Math.Min(value.Value, nudAmount.Maximum);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<PaymentListItem>? Result { get; private set; }

    private void ChooseProofFile()
    {
        _errorRow.ClearError();
        using var open = new OpenFileDialog
        {
            Title = "Attach payment receipt or deposit slip",
            Filter = "Receipt files (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png"
        };
        if (open.ShowDialog(this) != DialogResult.OK)
            return;

        byte[] bytes;
        try
        {
            var info = new FileInfo(open.FileName);
            if (!DocumentFileRules.IsSizeAllowed(info.Length))
            {
                _errorRow.SetError("The receipt file must be under 5 MB.");
                return;
            }
            bytes = File.ReadAllBytes(open.FileName);
        }
        catch (Exception)
        {
            _errorRow.SetError("Could not read the selected file.");
            return;
        }

        var cleanName = DocumentFileRules.CleanFileName(open.FileName);
        if (!DocumentFileRules.IsSizeAllowed(bytes.Length)
            || !DocumentFileRules.HasMatchingSignatureAndExtension(bytes, cleanName))
        {
            _errorRow.SetError("Choose a valid PDF, JPG, or PNG file under 5 MB.");
            return;
        }

        _proofName = cleanName;
        _proofBytes = bytes;
        _proofFileName.Text = cleanName;
        _clearProofButton.Visible = true;
    }

    private void ClearProof()
    {
        _proofName = null;
        _proofBytes = null;
        _proofFileName.Text = "None attached";
        _clearProofButton.Visible = false;
    }

    private async Task SaveAsync()
    {
        if (_deal is null || SaveHandler is null || cboMethod.SelectedIndex < 0 || cboMethod.SelectedIndex >= Methods.Length)
            return;

        _errorRow.ClearError();
        ProofAttachmentNote = null;
        btnSave.Enabled = false;
        try
        {
            var result = await SaveHandler(new RecordPaymentRequest(
                _deal.Id, nudAmount.Value, dtpPaidAt.Value, Methods[cboMethod.SelectedIndex], txtReceipt.Text));
            if (IsDisposed) return;
            if (!result.Ok)
            {
                _errorRow.SetError(result.Message);
                return;
            }

            if (_proofBytes is { Length: > 0 } bytes && !string.IsNullOrWhiteSpace(_proofName) && AttachProofHandler is not null)
            {
                try
                {
                    var upload = await AttachProofHandler(new AddDealDocumentRequest(
                        _deal.Id, DocumentType.Receipt, _proofName, bytes));
                    ProofAttachmentNote = upload.Ok
                        ? $"Receipt \"{_proofName}\" attached."
                        : $"Payment saved, but receipt upload failed: {upload.Message}";
                }
                catch (Exception)
                {
                    ProofAttachmentNote = "Payment saved, but the receipt file could not be uploaded.";
                }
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
