using System.ComponentModel;

namespace WayPlot.UI.Forms;

/// <summary>
/// One dialog field: a wrapping label (with a required asterisk), an input that fills its cell,
/// and a validation message shown only after SetError. No domain type is referenced.
/// </summary>
public sealed class FieldRow : TableLayoutPanel
{
    private readonly Label _label = new()
    {
        AutoSize = true,
        Font = Theme.Body,
        ForeColor = Theme.TextPrimary,
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly Label _error = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.Negative,
        TextAlign = ContentAlignment.MiddleLeft,
        Visible = false
    };
    private Control _input;
    private string _labelText = string.Empty;
    private bool _required;
    private bool _errorVisible;

    public FieldRow(Control? input = null)
    {
        Dock = DockStyle.Fill;
        AutoSize = true;
        ColumnCount = 3;
        RowCount = 1;
        BackColor = Theme.Surface;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Padding = new Padding(0, LogicalToDeviceUnits(Theme.SpaceXs), 0, 0);

        var labelWidth = LogicalToDeviceUnits(180);
        _label.MaximumSize = new Size(labelWidth, 0);
        _error.MaximumSize = new Size(labelWidth, 0);
        _error.Margin = new Padding(LogicalToDeviceUnits(Theme.SpaceSm), 0, 0, 0);

        _input = input ?? new TextBox { Font = Theme.Body, Dock = DockStyle.Fill };
        _input.Dock = DockStyle.Fill;

        Controls.Add(_label, 0, 0);
        Controls.Add(_input, 1, 0);
        Controls.Add(_error, 2, 0);
        UpdateLabel();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string LabelText
    {
        get => _labelText;
        set
        {
            _labelText = value ?? string.Empty;
            UpdateLabel();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool Required
    {
        get => _required;
        set
        {
            if (_required == value) return;
            _required = value;
            UpdateLabel();
        }
    }

    /// <summary>The input control. Replacing it keeps it docked Fill in the middle cell.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Control Input
    {
        get => _input;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_input, value)) return;
            Controls.Remove(_input);
            _input = value;
            _input.Dock = DockStyle.Fill;
            Controls.Add(_input, 1, 0);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasError => _errorVisible;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ErrorText => _errorVisible ? _error.Text : string.Empty;

    /// <summary>Required/empty state of the input, using the shared pure rule.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsValid => ValidationRules.IsSatisfied(_required, _input.Text);

    /// <summary>Shows a validation message in the Negative colour.</summary>
    public void SetError(string message)
    {
        _error.Text = message ?? string.Empty;
        _errorVisible = !string.IsNullOrWhiteSpace(_error.Text);
        _error.Visible = _errorVisible;
    }

    public void ClearError()
    {
        _error.Text = string.Empty;
        _errorVisible = false;
        _error.Visible = false;
    }

    private void UpdateLabel() => _label.Text = _required ? $"{_labelText} *" : _labelText;
}
