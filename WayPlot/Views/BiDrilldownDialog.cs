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
    public BiDrilldownDialog()
    {
        InitializeComponent();
        Theme.StyleGrid(_grid);
        var close = AddFooterButton("Close", true, DialogResult.Cancel);
        CancelButton = close;
    }

    public void LoadDrilldown(BiDrilldown drilldown)
    {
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

        var count = drilldown.Rows.Count == 1 ? "1 row" : $"{drilldown.Rows.Count} rows";
        _total.Text = drilldown.TotalLabel is null
            ? count
            : $"{drilldown.TotalLabel}: {drilldown.TotalValue} · {count}";
        _grid.Visible = drilldown.Rows.Count > 0;
    }
}
