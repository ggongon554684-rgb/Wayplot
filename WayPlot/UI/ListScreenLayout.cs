using System.ComponentModel;

namespace WayPlot.UI;

/// <summary>
/// Generic list-screen shell: one filter card, debounced search, filter and action slots, then a
/// card with a styled grid inside a StateOverlay. The page title belongs to the top bar; this
/// control only renders a muted subtitle. All inputs are layout panels, strings and events; no
/// domain type is referenced.
/// </summary>
public sealed class ListScreenLayout : UserControl
{
    private const string HintText = "Search";

    private readonly TableLayoutPanel _root = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 2,
        Name = "listRoot",
        BackColor = Theme.Background
    };
    private readonly Card _filterCard = new()
    {
        Dock = DockStyle.Fill,
        Title = "Filters",
        Name = "listFilterCard"
    };
    private readonly TableLayoutPanel _filterBody = new()
    {
        Dock = DockStyle.Top,
        ColumnCount = 2,
        RowCount = 2,
        Name = "listFilterBody",
        BackColor = Theme.Surface
    };
    private readonly TableLayoutPanel _searchRow = new()
    {
        Dock = DockStyle.Top,
        ColumnCount = 2,
        RowCount = 1,
        Name = "listSearchRow",
        BackColor = Theme.Surface
    };
    private readonly Label _subtitle = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = Theme.Small,
        ForeColor = Theme.Muted,
        TextAlign = ContentAlignment.MiddleLeft,
        UseMnemonic = false,
        Name = "listSubtitle"
    };
    private readonly TextBox _search = new()
    {
        Font = Theme.Body,
        ForeColor = Theme.TextMuted,
        Text = HintText,
        Dock = DockStyle.Fill,
        Name = "listSearch"
    };
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 250 };
    private readonly FlowLayoutPanel _filters = new()
    {
        Dock = DockStyle.Top,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Name = "listFilters",
        BackColor = Theme.Surface
    };
    private readonly FlowLayoutPanel _actions = new()
    {
        Dock = DockStyle.Right,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Name = "listActions",
        BackColor = Theme.Surface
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
    private bool _sizingFilterCard;
    private string? _emptyActionText;
    private Action? _emptyAction;

    public ListScreenLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        var pad = LogicalToDeviceUnits(Theme.SpaceLg);

        _root.Padding = new Padding(pad);
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _filterCard.AutoSize = true;
        _filterCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _filterCard.Content.Dock = DockStyle.Top;

        _filterBody.AutoSize = true;
        _filterBody.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _filterBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _filterBody.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _filterBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _filterBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _filterBody.Controls.Add(_subtitle, 0, 0);
        _filterBody.Controls.Add(_actions, 1, 0);
        _filterBody.Controls.Add(_searchRow, 0, 1);
        _filterCard.Content.Controls.Add(_filterBody);
        _filterBody.Layout += (_, _) => SyncFilterCardContentHeight();

        _searchRow.AutoSize = true;
        _searchRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(180)));
        _searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _searchRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _searchRow.Controls.Add(_search, 0, 0);
        _searchRow.Controls.Add(_filters, 1, 0);
        _search.MinimumSize = new Size(LogicalToDeviceUnits(160), LogicalToDeviceUnits(Theme.ControlHeight));

        Theme.StyleGrid(_grid);
        _card.Content.Controls.Add(_grid);
        _overlay.ContentControl = _card;

        _overlay.Dock = DockStyle.Fill;   // fill the content cell (M0 root cause).
        _root.Controls.Add(_filterCard, 0, 0);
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

    /// <summary>
    /// Lets the filter rows wrap without clipping: the card content follows the measured height
    /// of the wrapping filter body while the list card keeps the remaining percent row.
    /// </summary>
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        SyncFilterCardContentHeight();
    }

    private void SyncFilterCardContentHeight()
    {
        if (_sizingFilterCard) return;

        var bodyHeight = _filterBody.Height;
        if (_filterCard.Content.Height == bodyHeight) return;

        _sizingFilterCard = true;
        try
        {
            _filterCard.Content.Height = bodyHeight;
            _filterCard.PerformLayout();
        }
        finally
        {
            _sizingFilterCard = false;
        }
    }

    /// <summary>Raised about 250 ms after the user stops typing.</summary>
    public event EventHandler? SearchChanged;

    /// <summary>The muted one-line caption under the filter card heading.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Subtitle
    {
        get => _subtitle.Text;
        set => _subtitle.Text = value ?? string.Empty;
    }

    /// <summary>The live subtitle label, used by the host screen for status text.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Label SubtitleLabel => _subtitle;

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

    /// <summary>Current overlay state, used by screens to avoid overwriting an Error.</summary>
    public ViewState State => _overlay.State;

    /// <summary>Callback used by the Error state's Retry button. Set to null to hide it.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action? ErrorRetry { get; set; }

    /// <summary>Stops a pending debounce, for example after a save clears the search box.</summary>
    public void StopSearch() => _debounce.Stop();

    /// <summary>Sets the caption and callback for the Empty state's action button.</summary>
    public void SetEmptyAction(string text, Action callback)
    {
        _emptyActionText = text;
        _emptyAction = callback;
        if (_overlay.State == ViewState.Empty)
            SetState(ViewState.Empty, _overlay.Message);
    }

    /// <summary>Removes the Empty-state action so the slot renders no button.</summary>
    public void ClearEmptyAction()
    {
        _emptyActionText = null;
        _emptyAction = null;
        if (_overlay.State == ViewState.Empty)
            SetState(ViewState.Empty, _overlay.Message);
    }

    /// <summary>Shortcut for the Error state, used by screen load catches.</summary>
    public void SetError(string? message = null) => SetState(ViewState.Error, message);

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
