using WayPlot.UI;
using WayPlot.domain.Contracts.BusinessIntelligence;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;

namespace WayPlot.Views.Shared.BusinessIntelligence;

/// <summary>
/// The table behind one KPI card or one chart category. It always shows a short description of
/// what the number means, then the rows that produced it. Text columns are left aligned and
/// number columns are right aligned, matching the dashboard cards.
/// </summary>
public partial class BiDrilldownDialog : DialogBase
{
    private IReadOnlyList<BiDrillRow> _rows = [];
    private Func<BiDrillRow, bool>? _canOpen;
    private Func<BiDrillRow, string>? _analysis;
    private string _key = string.Empty;
    private string _title = string.Empty;
    private readonly StyledButton _createCampaign;

    public BiDrilldownDialog()
    {
        InitializeComponent();
        Theme.StyleGrid(_grid);
        _createCampaign = AddFooterButton("Create campaign from this", false, DialogResult.None);
        _createCampaign.Click += (_, _) => CreateCampaign();
        _createCampaign.Enabled = false;
        var close = AddFooterButton("Close", true, DialogResult.Cancel);
        CancelButton = close;
        _grid.CellClick += (_, e) => ShowRowDetails(e.RowIndex);
        _grid.CellDoubleClick += (_, e) => OpenRow(e.RowIndex);
        _grid.SelectionChanged += (_, _) => ShowRowDetails(_grid.CurrentCell?.RowIndex ?? -1);
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.Handled = true;
            OpenRow(_grid.CurrentCell?.RowIndex ?? -1);
        };
    }

    /// <summary>The row whose record the reader asked to open, or null when they only closed the table.</summary>
    public BiDrillRow? RequestedRecord { get; private set; }

    /// <summary>
    /// The card and row the reader started a campaign from. Set only when they pressed
    /// "Create campaign from this" on a selected row.
    /// </summary>
    public BiCampaignSeed? RequestedCampaign { get; private set; }

    /// <summary>
    /// Loads the table. Clicking a row keeps the dialog open and updates the Selected row analysis.
    /// When <paramref name="canOpen"/> answers true for a row, double-clicking or pressing Enter on
    /// that row closes the table and records it in <see cref="RequestedRecord"/> so the caller can
    /// open the record's own screen.
    /// </summary>
    public void LoadDrilldown(
        BiDrilldown drilldown,
        Func<BiDrillRow, bool>? canOpen = null,
        Func<BiDrillRow, string>? analysis = null,
        bool canCreateCampaign = false)
    {
        _rows = drilldown.Rows;
        _canOpen = canOpen;
        _analysis = analysis;
        _key = drilldown.Key;
        _title = drilldown.Title;
        // A hand-off exists only where the Campaigns screen does, so the button follows it.
        _createCampaign.Visible = canCreateCampaign && drilldown.Rows.Count > 0;
        Heading = drilldown.Title;
        // The window title names the card, so several open tables stay apart in the task bar.
        Text = $"{drilldown.Title} — Business intelligence";
        _description.Text = drilldown.Description;

        _grid.Columns.Clear();
        _grid.Rows.Clear();
        foreach (var column in drilldown.Columns)
        {
            var index = _grid.Columns.Add(column.Name, column.Name);
            if (!column.IsNumeric) continue;
            _grid.Columns[index].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns[index].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        foreach (var row in drilldown.Rows)
            _grid.Rows.Add(row.Cells.Cast<object>().ToArray());

        // The panel is shown whenever an explanation can be produced. Some cards (a KPI, the
        // period totals) carry no per-row detail text, and hiding the panel there made it look as
        // though the table had no analysis at all.
        var hasDetails = analysis is not null
            || drilldown.Rows.Any(row => !string.IsNullOrWhiteSpace(row.DetailText));
        _recordDetailsLabel.Visible = hasDetails;
        _recordDetails.Visible = hasDetails;
        _layout.RowStyles[2].Height = hasDetails ? 24 : 0;
        _layout.RowStyles[3].Height = hasDetails ? 112 : 0;
        _grid.ClearSelection();
        _grid.CurrentCell = null;
        _recordDetails.Clear();
        _recordDetailsLabel.Text = analysis is null ? "Selected case details" : "Selected row";

        var count = drilldown.Rows.Count == 1 ? "1 row" : $"{drilldown.Rows.Count} rows";
        var opens = canOpen is not null && drilldown.Rows.Any(row => row.HasRecord && canOpen(row));
        var hasRowDetails = analysis is not null
            || drilldown.Rows.Any(row => !string.IsNullOrWhiteSpace(row.DetailText));
        _total.Text = (drilldown.TotalLabel is null
            ? count
            : $"{drilldown.TotalLabel}: {drilldown.TotalValue} · {count}")
            + (opens
                ? " · select a row to read details · double-click to open record"
                : hasRowDetails ? " · select a row to read details" : string.Empty);
        _grid.Cursor = Cursors.Default;
        _grid.Visible = drilldown.Rows.Count > 0;
    }

    /// <summary>
    /// Turns the selected row into a campaign seed: the card's stable key, a row key built from the
    /// row's own cells, and the sentence a reader sees as the reason.
    /// </summary>
    private void CreateCampaign()
    {
        var index = _grid.CurrentCell?.RowIndex ?? -1;
        if (index < 0 || index >= _rows.Count) return;

        var row = _rows[index];
        var note = string.Join(", ", row.Cells.Where(cell => !string.IsNullOrWhiteSpace(cell)));
        if (note.Length > 200) note = note[..200];
        RequestedCampaign = new BiCampaignSeed(
            _key,
            $"{_key}:{index}:{note}",
            _title,
            note);
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ShowRowDetails(int index)
    {
        _createCampaign.Enabled = index >= 0 && index < _rows.Count;
        _recordDetails.Clear();
        if (index < 0 || index >= _rows.Count) return;
        var row = _rows[index];
        // The rule-based explanation replaces the raw summary when the screen supplies one, so a
        // reader always sees what the row is, how it was worked out and what to do next.
        _recordDetails.Text = _analysis is null ? row.DetailText ?? string.Empty : _analysis(row);
    }

    private void OpenRow(int index)
    {
        if (_canOpen is null || index < 0 || index >= _rows.Count) return;
        var row = _rows[index];
        if (!row.HasRecord || !_canOpen(row)) return;

        RequestedRecord = row;
        DialogResult = DialogResult.OK;
        Close();
    }
}
