using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Presenters.Shared.BusinessIntelligence;

public interface IBusinessIntelligenceView
{
    bool IsDisposed { get; }
    void ShowDashboard(BiSnapshot snapshot);
    void ShowStatus(string text, bool isError);
}

/// <summary>
/// Drives the Tier B dashboard. All numbers come from BusinessIntelligenceService; the presenter
/// only keeps the current filter, guards against out-of-order loads and narrows a drilldown table
/// to the clicked chart category.
/// </summary>
public sealed class BusinessIntelligencePresenter(
    IBusinessIntelligenceView view,
    IBusinessIntelligenceService service)
{
    private int _latest;
    private BiSnapshot? _snapshot;

    public BiFilter Filter => _snapshot?.Filter ?? BiFilter.Default;

    public async Task LoadAsync(BiFilter? filter = null)
    {
        if (view.IsDisposed) return;
        var ticket = ++_latest;
        var target = filter ?? Filter;
        view.ShowStatus("Loading business intelligence...", false);
        try
        {
            var result = await service.LoadAsync(target);
            if (ticket != _latest || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowStatus(result.Message, true);
                return;
            }

            _snapshot = result.Value;
            view.ShowDashboard(result.Value);
        }
        catch (Exception)
        {
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not load the dashboard. Check the database connection and try again.", true);
        }
    }

    public Task ReloadAsync() => LoadAsync(Filter);

    public Task SetPeriodAsync(BiPeriod period) =>
        Filter.Period == period ? Task.CompletedTask : LoadAsync(Filter with { Period = period });

    public Task SetAgentAsync(Guid? agentStaffId) =>
        Filter.AgentStaffId == agentStaffId ? Task.CompletedTask : LoadAsync(Filter with { AgentStaffId = agentStaffId });

    public Task SetBranchAsync(Guid? branchId) =>
        Filter.BranchId == branchId
            ? Task.CompletedTask
            : LoadAsync(Filter with { BranchId = branchId, AgentStaffId = null });

    /// <summary>
    /// Sets the custom window. The two dates are local calendar days on screen and become the whole
    /// day in UTC here, so a case recorded late on the end date still counts.
    /// </summary>
    public Task SetCustomRangeAsync(DateTime from, DateTime to)
    {
        var start = DateTime.SpecifyKind(from.Date, DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(to.Date, DateTimeKind.Utc).AddDays(1).AddTicks(-1);
        return LoadAsync(Filter with { Period = BiPeriod.Custom, FromUtc = start, ToUtc = end });
    }

    /// <summary>
    /// The campaign hand-off follows the write rule: the workspace must have a Campaigns screen to
    /// open, and the role must be allowed to draft a campaign (the same TenantAccessPolicy rule the
    /// campaign service uses). A Tenant Admin only reviews campaigns, so the button is not offered.
    /// </summary>
    public static bool CanOfferCreateCampaign(bool hasCampaignsScreen, bool canOperationalWork) =>
        hasCampaignsScreen && canOperationalWork;

    /// <summary>The three-part explanation of one table row, from the domain rule service.</summary>
    public static string DescribeRow(BiDrilldown drilldown, BiDrillRow row) =>
        BiRowAnalysis.Build(drilldown, row);

    /// <summary>
    /// The drilldown for a KPI card (categoryIndex -1) or for one chart category. Rows are filtered
    /// to the clicked category so the table always explains the exact bar, slice or month.
    /// </summary>
    public BiDrilldown? Drilldown(string key, int categoryIndex = -1)
    {
        var source = _snapshot?.Find(key);
        if (source is null) return null;
        if (categoryIndex < 0) return source;

        var rows = source.Rows.Where(row => row.CategoryIndex == categoryIndex).ToList();
        return source with { Rows = rows };
    }
}
