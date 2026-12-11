using System.ComponentModel;
using WayPlot.UI.Controls;

namespace WayPlot.UI.Layout;

/// <summary>
/// Generic list-screen shell: one filter row, debounced search, filter and action slots, then a
/// card with a styled grid inside a StateOverlay. The page title belongs to the top bar; this
/// control only renders a muted row-count caption on the top line of the list card. All inputs
/// are layout panels, strings and events; no domain type is referenced.
/// </summary>
public sealed class ListScreenLayout : UserControl
{
    private const string HintText = "Search";
    private const int MaxFilterLayoutPasses = 3;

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
    private readonly TableLayoutPanel _filterRow = new()
    {
        Dock = DockStyle.Top,
        AutoSize = false,
        ColumnCount = 3,
        RowCount = 1,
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
        BorderStyle = BorderStyle.FixedSingle,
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
    private bool _refreshingFilterLayout;
    private bool _filterActionsWrapped;
    private string? _emptyActionText;
    private Action? _emptyAction;

    public ListScreenLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        var dpi = DeviceDpi > 0 ? DeviceDpi : 96;
        var pad = FilterCardLayout.Scale(Theme.SpaceLg, dpi);

        _root.Padding = new Padding(pad);
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // A TableLayoutPanel measures both rows itself. The card never copies a height from an
        // earlier layout pass, so the actions cannot be left below the card after a re-wrap.
        _filterCard.Content.Dock = DockStyle.Fill;
        _filterRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0f));
        _filterRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _filterRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _filterRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _filterRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _filterRow.Controls.Add(_search, 0, 0);
        _filterRow.Controls.Add(_filters, 1, 0);
        _filterRow.Controls.Add(_actions, 2, 0);
        _filterCard.Content.Controls.Add(_filterRow);

        // The table decides which row the slots occupy; RefreshFilterLayout gives each slot a
        // width that fits, and both slots wrap their children instead of overflowing the card.
        _search.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _filters.AutoSize = false;
        _filters.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _actions.AutoSize = false;
        _actions.WrapContents = true;
        _actions.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        foreach (var control in new Control[] { _filterRow, _filters, _actions })
        {
            control.Layout += (_, _) => RefreshFilterLayout();
            control.SizeChanged += (_, _) => RefreshFilterLayout();
        }
        _filterCard.Layout += (_, _) => RefreshFilterLayout();
        FilterCardLayout.WatchVisibleChanges(_filters, RefreshFilterLayout);
        FilterCardLayout.WatchVisibleChanges(_actions, RefreshFilterLayout);
        _search.VisibleChanged += (_, _) => RefreshFilterLayout();

        var searchWidth = FilterCardLayout.Scale(240, dpi);
        _search.MinimumSize = new Size(
            FilterCardLayout.Scale(160, dpi), FilterCardLayout.Scale(Theme.ControlHeight, dpi));
        _search.Width = searchWidth;
        _search.Margin = new Padding(0, 0, FilterCardLayout.Scale(Theme.SpaceSm, dpi), 0);
        _filterRow.ColumnStyles[0].Width = searchWidth + _search.Margin.Right;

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
        _root.Layout += (_, _) => RefreshFilterLayout();
        SizeChanged += (_, _) => RefreshFilterLayout();
        VisibleChanged += (_, _) => RefreshFilterLayout();
        HandleCreated += (_, _) => RefreshFilterLayout();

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

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        RefreshFilterLayout();
    }

    /// <summary>
    /// Keeps the action slot on the search row while it fits and on a second AutoSize row when it
    /// does not. The card height is recomputed from the controls every time, so opening the
    /// Contacts detail pane (which narrows this control) cannot leave buttons below the card.
    /// </summary>
    public void RefreshFilterLayout()
    {
        if (_refreshingFilterLayout || IsDisposed) return;
        _refreshingFilterLayout = true;
        try
        {
            // The card height depends on the width its slots were last given, and a resized
            // parent hands out that width one layout cycle later. Each pass reports whether it
            // moved a width or height, so a settled card costs one pass and an unsettled one
            // stops as soon as the numbers stop changing.
            for (var attempt = 0; attempt < MaxFilterLayoutPasses; attempt++)
            {
                if (!ApplyFilterLayoutPass()) break;
            }

            // Changing a RowStyle height does not invalidate the table by itself, so the root is
            // laid out here; its children take their positions from the new card height.
            _root.PerformLayout();
        }
        finally
        {
            _refreshingFilterLayout = false;
        }
    }

    /// <summary>
    /// One measurement pass over the filter row. Returns true only when it changed a width or a
    /// height, which is the only reason to measure again.
    /// </summary>
    private bool ApplyFilterLayoutPass()
    {
        var changed = false;
        var dpi = DeviceDpi > 0 ? DeviceDpi : 96;
        var available = _filterRow.ClientSize.Width > 0
            ? _filterRow.ClientSize.Width
            : Math.Max(0, _filterCard.ClientSize.Width - _filterCard.Padding.Horizontal);
        if (available <= 0) return false;
        var searchWidth = FilterCardLayout.Width(_search);
        var filtersWidth = FilterCardLayout.Width(_filters);
        var actionsWidth = FilterCardLayout.Width(_actions);
        var wrapped = searchWidth + filtersWidth + actionsWidth > available;
        if (wrapped != _filterActionsWrapped)
        {
            _filterActionsWrapped = wrapped;
            FilterCardLayout.PlaceActions(_filterRow, _actions, wrapped, 3);
            changed = true;
        }

        // Give each slot only the room it can use; the slots wrap their own children, so a
        // crowded action bar still stays inside the card instead of overflowing it.
        changed |= SetWidth(_filters, wrapped
            ? Math.Max(FilterCardLayout.Scale(160, dpi),
                available - searchWidth - FilterCardLayout.Scale(Theme.SpaceSm, dpi))
            : filtersWidth);
        changed |= SetWidth(_actions, wrapped ? available : actionsWidth);

        // Every visible filter child gets its full logical height at the current DPI. The flow
        // panels then measure their wrapped rows from the positions those children take.
        FilterCardLayout.ApplyLogicalHeight(_search, dpi);
        foreach (Control child in _filters.Controls)
            FilterCardLayout.ApplyLogicalHeight(child, dpi);
        foreach (Control child in _actions.Controls)
            FilterCardLayout.ApplyLogicalHeight(child, dpi);
        // ApplyFlowHeight lays a panel out at its new width and stores the height its children
        // occupy, so the wrapped heights are read back from the panels instead of measured again.
        FilterCardLayout.ApplyFlowHeight(_filters);
        FilterCardLayout.ApplyFlowHeight(_actions);

        var searchHeight = _search.Visible ? _search.Height : 0;
        var filtersHeight = _filters.Visible ? _filters.Height : 0;
        var actionsHeight = _actions.Visible ? _actions.Height : 0;
        var contentDevice = wrapped
            ? Math.Max(searchHeight, filtersHeight) + actionsHeight
            : Math.Max(Math.Max(searchHeight, filtersHeight), actionsHeight);
        var paddingLogical = FilterCardLayout.ToLogical(_filterCard.Padding.Top, dpi);
        var measured = FilterCardLayout.Measure(
            FilterCardLayout.ToLogical(contentDevice, dpi), paddingLogical, dpi,
            _filterCard.Margin.Vertical);
        changed |= SetHeight(_filterRow, measured.ContentHeight);
        _filterRow.PerformLayout();
        _root.RowStyles[0].SizeType = SizeType.Absolute;
        // The card is Dock=Fill in this row, so the table gives it the measured height.
        changed |= SetRowHeight(_root.RowStyles[0], measured.CardHeight);
        return changed;
    }

    private static bool SetWidth(Control control, int width)
    {
        if (control.Width == width) return false;
        control.Width = width;
        return true;
    }

    private static bool SetHeight(Control control, int height)
    {
        if (Math.Abs(control.Height - height) <= 0.5f) return false;
        control.Height = height;
        return true;
    }

    private static bool SetRowHeight(RowStyle style, int height)
    {
        if (Math.Abs(style.Height - height) <= 0.5f) return false;
        style.Height = height;
        return true;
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
