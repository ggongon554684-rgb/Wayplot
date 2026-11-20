using System.ComponentModel;

namespace WayPlot.UI;

/// <summary>
/// Generic list-screen shell: title, debounced search, filter and action slots, then a Card
/// with a styled grid inside a StateOverlay. All inputs are layout panels, strings and events;
/// no domain type is referenced.
/// </summary>
public sealed class ListScreenLayout : UserControl
{
    private const string HintText = "Search";

    private readonly TableLayoutPanel _root = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 2,
        BackColor = Theme.Background
    };
    private readonly TableLayoutPanel _header = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 2,
        RowCount = 1,
        BackColor = Theme.Background
    };
    private readonly TableLayoutPanel _headerLeft = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 3,
        RowCount = 1,
        BackColor = Theme.Background
    };
    private readonly Label _titleLabel = new()
    {
        AutoSize = true,
        Font = Theme.Heading,
        ForeColor = Theme.TextPrimary,
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly TextBox _search = new()
    {
        Font = Theme.Body,
        ForeColor = Theme.TextMuted,
        Text = HintText,
        Dock = DockStyle.Fill
    };
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 250 };
    private readonly FlowLayoutPanel _filters = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        BackColor = Theme.Background
    };
    private readonly FlowLayoutPanel _actions = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.RightToLeft,
        WrapContents = false,
        BackColor = Theme.Background
    };
    private readonly Card _card = new();
    private readonly StateOverlay _overlay = new();
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false
    };

    private bool _suppressSearchChanged;
    private string? _emptyActionText;
    private Action? _emptyAction;

    public ListScreenLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        var pad = LogicalToDeviceUnits(Theme.SpaceLg);

        _root.Padding = new Padding(pad);
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(56)));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _header.Padding = new Padding(0, 0, pad, 0);
        _header.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _headerLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _headerLeft.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _headerLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
        _headerLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
        _headerLeft.Controls.Add(_titleLabel, 0, 0);
        _headerLeft.Controls.Add(_search, 1, 0);
        _headerLeft.Controls.Add(_filters, 2, 0);

        _header.Controls.Add(_headerLeft, 0, 0);
        _header.Controls.Add(_actions, 1, 0);

        Theme.StyleGrid(_grid);
        _card.Content.Controls.Add(_grid);
        _overlay.ContentControl = _card;

        _root.Controls.Add(_header, 0, 0);
        _root.Controls.Add(_overlay, 0, 1);
        Controls.Add(_root);

        _search.Enter += (_, _) =>
        {
            if (_search.Text != HintText) return;
            _suppressSearchChanged = true;
            _search.Text = string.Empty;
            _search.ForeColor = Theme.TextPrimary;
            _suppressSearchChanged = false;
        };
        _search.Leave += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_search.Text)) return;
            _suppressSearchChanged = true;
            _search.Text = HintText;
            _search.ForeColor = Theme.TextMuted;
            _suppressSearchChanged = false;
        };
        _search.TextChanged += (_, _) =>
        {
            if (_suppressSearchChanged) return;
            _search.ForeColor = Theme.TextPrimary;
            _debounce.Stop();
            _debounce.Start();
        };
        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            SearchChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <summary>Raised about 250 ms after the user stops typing.</summary>
    public event EventHandler? SearchChanged;

    /// <summary>The screen heading.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Title
    {
        get => _titleLabel.Text;
        set => _titleLabel.Text = value ?? string.Empty;
    }

    /// <summary>The current search text, empty while the hint is showing.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string SearchText
    {
        get => _search.Text == HintText ? string.Empty : _search.Text;
        set
        {
            _suppressSearchChanged = true;
            _search.Text = string.IsNullOrWhiteSpace(value) ? HintText : value;
            _search.ForeColor = string.IsNullOrWhiteSpace(value) ? Theme.TextMuted : Theme.TextPrimary;
            _suppressSearchChanged = false;
        }
    }

    /// <summary>Slot for filter controls.</summary>
    public FlowLayoutPanel FiltersPanel => _filters;

    /// <summary>Right-aligned slot for action buttons.</summary>
    public FlowLayoutPanel ActionsPanel => _actions;

    /// <summary>The styled grid hosted by the card.</summary>
    public DataGridView Grid => _grid;

    /// <summary>Callback used by the Error state's Retry button. Set to null to hide it.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action? ErrorRetry { get; set; }

    /// <summary>Sets the caption and callback for the Empty state's action button.</summary>
    public void SetEmptyAction(string text, Action callback)
    {
        _emptyActionText = text;
        _emptyAction = callback;
        if (_overlay.State == ViewState.Empty)
            SetState(ViewState.Empty, _overlay.Message);
    }

    /// <summary>Moves the overlay to one of its four states.</summary>
    public void SetState(ViewState state, string? message = null)
    {
        switch (state)
        {
            case ViewState.Loading:
                _overlay.SetLoading(message);
                break;
            case ViewState.Content:
                _overlay.SetContent();
                break;
            case ViewState.Empty:
                _overlay.SetEmpty(message);
                if (_emptyActionText is not null && _emptyAction is not null)
                    _overlay.SetAction(_emptyActionText, _emptyAction);
                else
                    _overlay.ClearAction();
                break;
            case ViewState.Error:
                _overlay.SetError(message);
                if (ErrorRetry is not null)
                    _overlay.SetAction("Retry", ErrorRetry);
                else
                    _overlay.ClearAction();
                break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _debounce.Dispose();
        base.Dispose(disposing);
    }
}
