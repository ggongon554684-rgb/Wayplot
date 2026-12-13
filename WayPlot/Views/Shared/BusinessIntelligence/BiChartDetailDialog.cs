using WayPlot.UI;
using WayPlot.domain.Contracts.BusinessIntelligence;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;

namespace WayPlot.Views.Shared.BusinessIntelligence;

/// <summary>
/// The enlarged view of one dashboard chart: the chart drawn large, every row behind it, and the
/// plain-English explanation of the row the reader selects. Read-only; it never queries anything.
/// </summary>
public partial class BiChartDetailDialog : DialogBase
{
    private IReadOnlyList<BiDrillRow> _rows = [];
    private Func<BiDrillRow, string>? _explain;
    private Func<BiDrillRow, bool>? _canOpen;
    private string _key = string.Empty;
    private string _title = string.Empty;
    private readonly StyledButton _createCampaign;

    public BiChartDetailDialog()
    {
        InitializeComponent();
        Theme.StyleGrid(_grid);
        _createCampaign = AddFooterButton("Create campaign from this", false, DialogResult.None);
        _createCampaign.Click += (_, _) => CreateCampaign();
        _createCampaign.Enabled = false;
        var close = AddFooterButton("Close", true, DialogResult.Cancel);
        CancelButton = close;
        _grid.SelectionChanged += (_, _) => ShowAnalysis(_grid.CurrentCell?.RowIndex ?? -1);
        _grid.CellDoubleClick += (_, e) => OpenRow(e.RowIndex);
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.Handled = true;
            OpenRow(_grid.CurrentCell?.RowIndex ?? -1);
        };
    }

    /// <summary>The row whose record the reader asked to open, or null when they only closed the view.</summary>
    public BiDrillRow? RequestedRecord { get; private set; }

    /// <summary>The card and row the reader started a campaign from, or null.</summary>
    public BiCampaignSeed? RequestedCampaign { get; private set; }

    /// <summary>
    /// Loads the enlarged chart, its description, every row and the explanation for the selected row.
    /// When <paramref name="canOpen"/> answers true for a row, Enter or a double click on that row
    /// records it in <see cref="RequestedRecord"/> so the caller can open the record's own screen.
    /// </summary>
    public void ShowChart(
        BiChart chart,
        BiDrilldown drilldown,
        Func<BiDrillRow, string>? explain = null,
        Func<BiDrillRow, bool>? canOpen = null,
        bool canCreateCampaign = false)
    {
        Heading = chart.Title;
        // The window title names the chart, so several open views stay apart in the task bar.
        Text = $"{chart.Title} — Business intelligence";
        _chart.Chart = chart;
        _chart.AccessibleName = chart.Title;
        _description.Text = drilldown.Description;
        _rows = drilldown.Rows;
        _explain = explain;
        _canOpen = canOpen;
        _key = drilldown.Key;
        _title = drilldown.Title;
        _createCampaign.Visible = canCreateCampaign && drilldown.Rows.Count > 0;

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

        _grid.ClearSelection();
        _grid.CurrentCell = null;
        _analysis.Clear();
        _analysisLabel.Visible = _grid.Rows.Count > 0;
        _analysis.Visible = _grid.Rows.Count > 0;

        var count = drilldown.Rows.Count == 1 ? "1 row" : $"{drilldown.Rows.Count} rows";
        _total.Text = (drilldown.TotalLabel is null
            ? count
            : $"{drilldown.TotalLabel}: {drilldown.TotalValue} · {count}")
            + (_grid.Rows.Count > 0 ? " · select a row to read what it means" : string.Empty);
    }

    /// <summary>Builds the campaign seed from the selected row, exactly like the table dialog does.</summary>
    private void CreateCampaign()
    {
        var index = _grid.CurrentCell?.RowIndex ?? -1;
        if (index < 0 || index >= _rows.Count) return;

        var row = _rows[index];
        var note = string.Join(", ", row.Cells.Where(cell => !string.IsNullOrWhiteSpace(cell)));
        if (note.Length > 200) note = note[..200];
        RequestedCampaign = new BiCampaignSeed(_key, $"{_key}:{index}:{note}", _title, note);
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ShowAnalysis(int index)
    {
        _createCampaign.Enabled = index >= 0 && index < _rows.Count;
        _analysis.Clear();
        if (index < 0 || index >= _rows.Count) return;
        var row = _rows[index];
        _analysis.Text = _explain is null ? row.DetailText ?? string.Empty : _explain(row);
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
