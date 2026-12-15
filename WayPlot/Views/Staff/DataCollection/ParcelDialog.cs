using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Staff.DataCollection;

public partial class ParcelDialog : DialogBase
{
    private readonly ParcelDto? _parcel;
    private readonly List<OwnerDto> _owners;
    private readonly IReadOnlyList<ParcelAgentOption> _agents;
    private readonly string? _geoJson;
    private readonly double? _latitude;
    private readonly double? _longitude;
    private readonly FieldRow _labelRow;
    private readonly FieldRow _areaRow;
    private readonly FieldRow _ownerRow;
    private readonly FieldRow _agentRow;

    public ParcelDialog(
        IReadOnlyList<OwnerDto> owners,
        IReadOnlyList<ParcelAgentOption>? agents,
        ParcelDto? parcel,
        decimal? areaSqm,
        string? geoJson,
        double? latitude,
        double? longitude)
    {
        _parcel = parcel;
        _owners = owners.ToList();
        _agents = agents ?? [];
        _geoJson = geoJson;
        _latitude = latitude;
        _longitude = longitude;
        Heading = parcel is null ? "New parcel" : "Edit parcel details";
        Text = "Parcel";

        txtLabel = new TextBox { Dock = DockStyle.Fill, MaxLength = 60 };
        txtDescription = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            MinimumSize = new Size(0, LogicalToDeviceUnits(54))
        };
        numPrice = NewMoneyInput();
        numReservationFee = NewMoneyInput();
        numArea = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            Increment = 1,
            Maximum = decimal.MaxValue
        };
        txtZoning = new TextBox { Dock = DockStyle.Fill };
        txtUtilities = new TextBox { Dock = DockStyle.Fill };
        txtRoadAccess = new TextBox { Dock = DockStyle.Fill };
        txtTaxDeclaration = new TextBox { Dock = DockStyle.Fill };
        txtTitleNo = new TextBox { Dock = DockStyle.Fill };

        cboOwner = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        btnNewOwner = new StyledButton { Text = "New owner", Primary = false };
        var ownerInput = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1
        };
        ownerInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        ownerInput.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ownerInput.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ownerInput.Controls.Add(cboOwner, 0, 0);
        ownerInput.Controls.Add(btnNewOwner, 1, 0);

        cboAgent = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };

        _labelRow = new FieldRow(txtLabel) { LabelText = "Label", Required = true };
        _areaRow = new FieldRow(numArea) { LabelText = "Area (sqm)", Required = true };
        _ownerRow = new FieldRow(ownerInput) { LabelText = "Owner", Required = true };
        _agentRow = new FieldRow(cboAgent) { LabelText = "Assigned agent" };

        var section = new FormSection("Parcel details");
        section.AddRows([
            _labelRow,
            new FieldRow(txtDescription) { LabelText = "Description" },
            new FieldRow(numPrice) { LabelText = "Price" },
            new FieldRow(numReservationFee) { LabelText = "Reservation fee" },
            _areaRow,
            new FieldRow(txtZoning) { LabelText = "Zoning" },
            new FieldRow(txtUtilities) { LabelText = "Utilities" },
            new FieldRow(txtRoadAccess) { LabelText = "Road access" },
            new FieldRow(txtTaxDeclaration) { LabelText = "Tax declaration no." },
            new FieldRow(txtTitleNo) { LabelText = "Title no." },
            _ownerRow,
            _agentRow
        ]);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.None);
        btnSave = AddFooterButton("Save parcel", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = cancel;
        cancel.Click += (_, _) => Close();

        ConfigureOwnerPicker();
        ConfigureAgentPicker(agents);
        PopulateFields(areaSqm);

        btnSave.Click += (_, _) => SaveParcel();
        cancel.Click += (_, _) => Close();
        btnNewOwner.Click += (_, _) => AsyncUiEvent.Run(this, CreateOwnerAsync, "Could not create the owner. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CreateOwnerRequest, Task<ServiceResult<OwnerDto>>>? CreateOwnerHandler { get; set; }

    public CreateParcelRequest? CreateRequest { get; private set; }
    public UpdateParcelRequest? UpdateRequest { get; private set; }

    private static NumericUpDown NewMoneyInput() => new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 2,
        Increment = 1000,
        Maximum = decimal.MaxValue
    };

    private void ConfigureOwnerPicker()
    {
        cboOwner.DataSource = _owners;
        cboOwner.DisplayMember = nameof(OwnerDto.Name);
        cboOwner.ValueMember = nameof(OwnerDto.Id);
        if (_parcel is not null)
            cboOwner.SelectedValue = _parcel.OwnerId;
    }

    private void ConfigureAgentPicker(IReadOnlyList<ParcelAgentOption>? agents)
    {
        var showAgentPicker = _parcel is null && agents is not null;
        _agentRow.Visible = showAgentPicker;
        if (!showAgentPicker)
            return;

        cboAgent.Items.Add("Unassigned");
        foreach (var agent in _agents)
            cboAgent.Items.Add(agent.FullName);
        cboAgent.SelectedIndex = 0;
    }

    private void PopulateFields(decimal? areaSqm)
    {
        txtLabel.Text = _parcel?.Label ?? string.Empty;
        txtDescription.Text = _parcel?.Description ?? string.Empty;
        txtZoning.Text = _parcel?.Zoning ?? string.Empty;
        txtUtilities.Text = _parcel?.Utilities ?? string.Empty;
        txtRoadAccess.Text = _parcel?.RoadAccess ?? string.Empty;
        txtTaxDeclaration.Text = _parcel?.TaxDeclarationNo ?? string.Empty;
        txtTitleNo.Text = _parcel?.TitleNo ?? string.Empty;
        numPrice.Value = _parcel?.Price ?? 0;
        numReservationFee.Value = _parcel?.ReservationFee ?? 0;
        numArea.Value = areaSqm ?? _parcel?.AreaSqm ?? 0;
        numPrice.ReadOnly = _parcel is not null;
        numReservationFee.ReadOnly = _parcel is not null;
        numPrice.Enabled = _parcel is null;
        numReservationFee.Enabled = _parcel is null;
    }

    private void ClearErrors()
    {
        _labelRow.ClearError();
        _areaRow.ClearError();
        _ownerRow.ClearError();
    }

    private void SaveParcel()
    {
        ClearErrors();
        if (cboOwner.SelectedItem is not OwnerDto owner)
        {
            _ownerRow.SetError("Choose an owner or create a new owner.");
            return;
        }

        var label = txtLabel.Text.Trim();
        if (label.Length == 0)
        {
            _labelRow.SetError("Enter a parcel label.");
            return;
        }
        if (label.Length > 60)
        {
            _labelRow.SetError("The label must be 60 characters or fewer.");
            return;
        }
        if (numArea.Value <= 0)
        {
            _areaRow.SetError("The area must be more than zero square meters.");
            return;
        }

        if (_parcel is null)
        {
            Guid? assignedStaffId = cboAgent.Visible && cboAgent.SelectedIndex > 0
                ? _agents[cboAgent.SelectedIndex - 1].Id
                : null;
            CreateRequest = new CreateParcelRequest(
                label,
                txtDescription.Text.Trim(),
                numArea.Value,
                txtZoning.Text.Trim(),
                numPrice.Value,
                numReservationFee.Value,
                _geoJson,
                _latitude,
                _longitude,
                txtTaxDeclaration.Text.Trim(),
                txtTitleNo.Text.Trim(),
                txtUtilities.Text.Trim(),
                txtRoadAccess.Text.Trim(),
                owner.Id,
                AssignedStaffId: assignedStaffId);
        }
        else
        {
            UpdateRequest = new UpdateParcelRequest(
                _parcel.Id,
                label,
                txtDescription.Text.Trim(),
                numArea.Value,
                txtZoning.Text.Trim(),
                null,
                null,
                null,
                txtTaxDeclaration.Text.Trim(),
                txtTitleNo.Text.Trim(),
                txtUtilities.Text.Trim(),
                txtRoadAccess.Text.Trim(),
                owner.Id);
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task CreateOwnerAsync()
    {
        using var dialog = new OwnerDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.OwnerRequest is not { } request)
            return;
        if (CreateOwnerHandler is null)
        {
            _ownerRow.SetError("Owner creation is unavailable.");
            return;
        }

        btnNewOwner.Enabled = false;
        try
        {
            var result = await CreateOwnerHandler(request);
            if (IsDisposed)
                return;
            if (!result.Ok || result.Value is null)
            {
                _ownerRow.SetError(result.Message);
                return;
            }

            var selectedId = result.Value.Id;
            _owners.Add(result.Value);
            cboOwner.DataSource = null;
            cboOwner.DataSource = _owners;
            cboOwner.DisplayMember = nameof(OwnerDto.Name);
            cboOwner.ValueMember = nameof(OwnerDto.Id);
            cboOwner.SelectedValue = selectedId;
            _ownerRow.ClearError();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                _ownerRow.SetError($"The owner could not be saved. {ex.Message}");
        }
        finally
        {
            if (!IsDisposed)
                btnNewOwner.Enabled = true;
        }
    }
}
