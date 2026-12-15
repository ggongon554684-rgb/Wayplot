using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Presenters.Shared.Branching;

public interface IBranchesView
{
    bool IsDisposed { get; }
    void ShowBranches(IReadOnlyList<BranchSummaryItem> branches, Guid? selectBranchId = null);
    void ShowDetail(BranchDetailDto? detail);
    void ShowStatus(string text, bool isError);
}

/// <summary>
/// Drives the Tier C Branches & splits screen. Every rule (Tier C check, role check, duplicate
/// names, version conflict, split 100% total, deactivation blockers) lives in IBranchService.
/// </summary>
public sealed class BranchesPresenter(
    IBranchesView view,
    IBranchService service)
{
    private int _listTicket;
    private int _detailTicket;

    public bool CanManageBranches => service.CanManageBranches;
    public string? ManageUnavailableReason => service.ManageUnavailableReason;

    public async Task LoadAsync(Guid? selectBranchId = null, string? notice = null)
    {
        if (view.IsDisposed) return;
        var ticket = ++_listTicket;
        view.ShowStatus("Loading branches...", false);
        try
        {
            var result = await service.ListAsync();
            if (ticket != _listTicket || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowStatus(result.Message, true);
                return;
            }

            view.ShowBranches(result.Value, selectBranchId);
            if (result.Value.Count == 0)
            {
                view.ShowDetail(null);
                view.ShowStatus(notice ?? "No branches yet.", false);
                return;
            }

            view.ShowStatus(notice ?? Summary(result.Value.Count), false);
        }
        catch (Exception ex)
        {
            AppLog.Error("BranchesPresenter.LoadAsync", ex);
            if (ticket == _listTicket && !view.IsDisposed)
                view.ShowStatus("Could not load branches. Try again.", true);
        }
    }

    public async Task LoadDetailAsync(Guid branchId)
    {
        if (view.IsDisposed) return;
        var ticket = ++_detailTicket;
        try
        {
            var result = await service.GetDetailAsync(branchId);
            if (ticket != _detailTicket || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowDetail(null);
                view.ShowStatus(result.Message, true);
                return;
            }

            view.ShowDetail(result.Value);
        }
        catch (Exception ex)
        {
            AppLog.Error("BranchesPresenter.LoadDetailAsync", ex);
            if (ticket == _detailTicket && !view.IsDisposed)
                view.ShowStatus("Could not load branch details. Try again.", true);
        }
    }

    public Task<ServiceResult<BranchSummaryItem>> CreateAsync(string name) =>
        service.CreateAsync(new CreateBranchRequest(name));

    public Task<ServiceResult<BranchSummaryItem>> RenameAsync(Guid branchId, string name, int expectedVersion) =>
        service.RenameAsync(branchId, new RenameBranchRequest(name, expectedVersion));

    public Task<ServiceResult<bool>> DeactivateAsync(Guid branchId, int expectedVersion) =>
        service.DeactivateAsync(branchId, new DeactivateBranchRequest(expectedVersion));

    public Task<ServiceResult<BranchSummaryItem>> SaveSplitAsync(
        Guid branchId, decimal companyPercent, decimal branchPercent, decimal agentPercent, int? expectedVersion) =>
        service.SaveSplitAsync(
            branchId,
            new SaveBranchSplitRequest(companyPercent, branchPercent, agentPercent, expectedVersion));

    public Task<ServiceResult<BranchDetailDto>> GetDetailAsync(Guid branchId) =>
        service.GetDetailAsync(branchId);

    public Task<ServiceResult<bool>> TransferParcelBranchAsync(
        Guid sourceBranchId, Guid parcelId, Guid targetBranchId, Guid? targetAgentStaffId) =>
        service.TransferParcelBranchAsync(
            sourceBranchId,
            new TransferParcelBranchRequest(parcelId, targetBranchId, targetAgentStaffId));

    private static string Summary(int count) =>
        count == 1 ? "1 branch" : $"{count} branches";
}
