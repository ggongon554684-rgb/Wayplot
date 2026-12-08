using WayPlot.domain.Contracts;
using WayPlot.UI;

namespace WayPlot.Views;

/// <summary>
/// The table behind one KPI card or one chart category. It always shows a short description of
/// what the number means, then the rows that produced it. Text columns are left aligned and
/// number columns are right aligned, matching the dashboard cards.
/// </summary>
public partial class BiDrilldownDialog : DialogBase
{
    private IReadOnlyList<BiDrillRow> _rows = [];
    private Func<BiDrillRow, bool>? _canOpen;

    public BiDrilldownDialog()
    {
        InitializeComponent();
        Theme.StyleGrid(_grid);
        var close = AddFooterButton("Close", true, DialogResult.Cancel);
        CancelButton = close;
        _grid.CellClick += (_, e) =>
        {
            ShowRowDetails(e.RowIndex);
            OpenRow(e.RowIndex);
        };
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
    /// Loads the table. When <paramref name="canOpen"/> answers true for a row, clicking that row
    /// closes the table and records it in <see cref="RequestedRecord"/> so the caller can open the
    /// record's own screen.
    /// </summary>
    public void LoadDrilldown(BiDrilldown drilldown, Func<BiDrillRow, bool>? canOpen = null)
    {
        _rows = drilldown.Rows;
        _canOpen = canOpen;
        Heading = drilldown.Title;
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

        var hasDetails = drilldown.Rows.Any(row => !string.IsNullOrWhiteSpace(row.DetailText));
        _recordDetailsLabel.Visible = hasDetails;
        _recordDetails.Visible = hasDetails;
        _layout.RowStyles[2].Height = hasDetails ? 24 : 0;
        _layout.RowStyles[3].Height = hasDetails ? 112 : 0;
        _grid.ClearSelection();
        _grid.CurrentCell = null;
        _recordDetails.Clear();

        var count = drilldown.Rows.Count == 1 ? "1 row" : $"{drilldown.Rows.Count} rows";
        var opens = canOpen is not null && drilldown.Rows.Any(row => row.HasRecord && canOpen(row));
        var hasRowDetails = drilldown.Rows.Any(row => !string.IsNullOrWhiteSpace(row.DetailText));
        _total.Text = (drilldown.TotalLabel is null
            ? count
            : $"{drilldown.TotalLabel}: {drilldown.TotalValue} · {count}")
            + (opens ? " · click a row to open it" : hasRowDetails ? " · select a row to read details" : string.Empty);
        _grid.Cursor = opens ? Cursors.Hand : Cursors.Default;
        _grid.Visible = drilldown.Rows.Count > 0;
    }

    private void ShowRowDetails(int index)
    {
        _recordDetails.Clear();
        if (index >= 0 && index < _rows.Count)
            _recordDetails.Text = _rows[index].DetailText ?? string.Empty;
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
