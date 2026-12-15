using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Admin.DealsPayments;

public partial class ConfirmClosedDialog : DialogBase
{
    private static readonly ParcelStatus[] ClosingStatuses = [ParcelStatus.Sold, ParcelStatus.Leased];
    private readonly FormSection _checklistSection;
    private readonly Label _checklistLabel = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        UseMnemonic = false
    };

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

        _checklistSection = new FormSection("Closing document checklist");
        _checklistLabel.MaximumSize = new Size(LogicalToDeviceUnits(480), 0);
        _checklistSection.AddRow(new FieldRow(_checklistLabel) { LabelText = "Verification" });
        _checklistSection.Visible = false;
        AddSection(_checklistSection);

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

    /// <summary>Shows advisory closing verification status for Buyer ID, Contract/Deed, and Title/Tax Declaration.</summary>
    public void SetClosingDocuments(
        IReadOnlyList<DocumentListItem> dealDocs,
        IReadOnlyList<DocumentListItem> parcelDocs)
    {
        ArgumentNullException.ThrowIfNull(dealDocs);
        ArgumentNullException.ThrowIfNull(parcelDocs);

        var hasBuyerId = dealDocs.Any(d => d.Type == DocumentType.BuyerId);
        var hasContract = dealDocs.Any(d => d.Type is DocumentType.Contract or DocumentType.DeedOfSale);
        var hasTitleOrTax = parcelDocs.Any(d => d.Type is DocumentType.Title or DocumentType.TaxDeclaration);

        static string Mark(bool present, string label) =>
            present ? $"[Attached] {label}" : $"[Missing] {label}";

        _checklistLabel.Text =
            $"{dealDocs.Count} deal file(s), {parcelDocs.Count} parcel file(s)\n" +
            $"{Mark(hasBuyerId, "Buyer ID")}\n" +
            $"{Mark(hasContract, "Contract or Deed of Sale")}\n" +
            $"{Mark(hasTitleOrTax, "Title or Tax Declaration")}";
        _checklistSection.Visible = true;
        FitToContent();
    }
}
