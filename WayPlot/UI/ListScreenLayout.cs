using System.ComponentModel;

namespace WayPlot.UI;

/// <summary>
/// Generic list-screen shell: one filter row, debounced search, filter and action slots, then a
/// card with a styled grid inside a StateOverlay. The page title belongs to the top bar; this
/// control only renders a muted row-count caption on the top line of the list card. All inputs
/// are layout panels, strings and events; no domain type is referenced.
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
        Title = string.Empty,
        Name = "listFilterCard"
    };
    private readonly FlowLayoutPanel _filterRow = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        Margin = Padding.Empty,
        Name = "listFilterRow",
        BackColor = Theme.Surface
    };
    private readonly TextBox _search = new()
    {
        Font = Theme.Body,
        ForeColor = Theme.TextMuted,
        Text = HintText,
        Dock = DockStyle.None,
        Margin = Padding.Empty,
        Name = "listSearch"
    };
    private readonly FlowLayoutPanel _filters = new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        Margin = Padding.Empty,
        Name = "listFilters",
        BackColor = Theme.Surface
    };
    private readonly Panel _filterSpacer = new()
    {
        Width = 0,
        Height = 1,
        Margin = Padding.Empty,
        Name = "listFilterSpacer",
        BackColor = Theme.Surface
    };
    private readonly FlowLayoutPanel _actions = new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        Margin = Padding.Empty,
        Name = "listActions",
        BackColor = Theme.Surface
    };
    private readonly TableLayoutPanel _listBody = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 2,
        Margin = Padding.Empty,
        BackColor = Theme.Surface,
        Name = "listBody"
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
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 250 };
    private readonly Card _card = new();
    private readonly StateOverlay _overlay = new();
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false
    };

    private bool _suppressSearchChanged;
    private bool _sizingFilterSpacer;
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

        // The card measures its single AutoSize row; no device-pixel height is copied into it.
        _filterCard.AutoSize = true;
        _filterCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        // A docked, non-AutoSize Panel keeps its first measured height even after the row is
        // rewritten to one line, which inflated the card to the old three-row height. Copy the
        // row's device-pixel height into the device-pixel Content height (both are the same unit,
        // so there is no DPI double scaling); the Card's padding is added by its AutoSize.
        _filterCard.Content.Dock = DockStyle.Top;
        _filterRow.Controls.Add(_search);
        _filterRow.Controls.Add(_filters);
        _filterRow.Controls.Add(_filterSpacer);
        _filterRow.Controls.Add(_actions);
        _filterCard.Content.Controls.Add(_filterRow);
        _filterRow.Layout += (_, _) =>
        {
            SyncFilterSpacer();
            SyncFilterCardHeight();
        };
        _filterRow.SizeChanged += (_, _) => SyncFilterCardHeight();
        _filterCard.Layout += (_, _) => SyncFilterCardHeight();

        _search.MinimumSize = new Size(LogicalToDeviceUnits(160), LogicalToDeviceUnits(Theme.ControlHeight));
        _search.Width = LogicalToDeviceUnits(180);

        // The row-count caption is the first line of the LIST card, never part of the filter card.
        _listBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _listBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _listBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _listBody.Controls.Add(_subtitle, 0, 0);
        _listBody.Controls.Add(_grid, 0, 1);
        Theme.StyleGrid(_grid);
        _subtitle.TextChanged += (_, _) => _subtitle.Visible = !string.IsNullOrWhiteSpace(_subtitle.Text);
        _card.Content.Controls.Add(_listBody);
        _overlay.ContentControl = _card;

        _overlay.Dock = DockStyle.Fill;   // fill the content cell (M0 root cause).
        _root.Controls.Add(_filterCard, 0, 0);
        _root.Controls.Add(_overlay, 0, 1);
        Controls.Add(_root);
        _root.Layout += (_, _) => SyncFilterCardHeight();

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
    /// The removed SyncFilterCardContentHeight copied a device-pixel body Height into the
    /// DPI-autoscaled card Content (which takes logical units), doubling the scale at 125% and
    /// inflating the card. AutoSize/Dock now measure the one row once. This spacer only holds
    /// the actions on the right; zero width lets the row wrap when it genuinely cannot fit.
    /// </summary>
    private void SyncFilterSpacer()
    {
        if (_sizingFilterSpacer || _filterRow.Width <= 0) return;

        _sizingFilterSpacer = true;
        try
        {
            var used = 0;
            foreach (Control child in _filterRow.Controls)
            {
                if (ReferenceEquals(child, _filterSpacer)) continue;
                used += child.Width + child.Margin.Horizontal;
            }

            var available = _filterRow.ClientSize.Width - _filterRow.Padding.Horizontal;
            var width = Math.Max(0, available - used);
            if (_filterSpacer.Width != width)
                _filterSpacer.Width = width;
        }
        finally
        {
            _sizingFilterSpacer = false;
        }
    }

    private bool _sizingFilterCard;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        // The row can re-wrap after its own Layout events have run (for example when the detail
        // pane opens and the list narrows), so take the final measurement here as well.
        SyncFilterCardHeight();
    }

    private void SyncFilterCardHeight()
    {
        if (_sizingFilterCard || _sizingFilterSpacer || _filterRow.Height <= 0) return;
        _sizingFilterCard = true;
        try
        {
            var cardHeight = _filterRow.Height + _filterCard.Padding.Vertical;
            if (_filterCard.Height != cardHeight)
                _filterCard.Height = cardHeight;
            if (_filterCard.Content.Height != _filterRow.Height)
                _filterCard.Content.Height = _filterRow.Height;
            // The root row is the authority for a TableLayoutPanel child's height. Keep it in
            // step with the wrapped row instead of relying on the card's cached preferred size.
            _root.RowStyles[0].SizeType = SizeType.Absolute;
            if (Math.Abs(_root.RowStyles[0].Height - cardHeight) > 0.5f)
            {
                _root.RowStyles[0].Height = cardHeight;
                _root.PerformLayout();
            }
        }
        finally
        {
            _sizingFilterCard = false;
        }
    }

    /// <summary>Raised about 250 ms after the user stops typing.</summary>
    public event EventHandler? SearchChanged;

    /// <summary>The muted row-count caption shown on the top line of the list card.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Subtitle
    {
        get => _subtitle.Text;
        set => _subtitle.Text = value ?? string.Empty;
    }

    /// <summary>The live caption label, used by the host screen for status text.</summary>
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

    /// <summary>Slot for filter controls, alongside the search box and the actions.</summary>
    public FlowLayoutPanel FiltersPanel => _filters;

    /// <summary>Right-aligned slot for action buttons on the same filter row.</summary>
    public FlowLayoutPanel ActionsPanel => _actions;

    /// <summary>The styled grid hosted by the list card.</summary>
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
