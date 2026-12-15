using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.Staff.MainTransaction;

/// <summary>
/// Who may archive a service case, and when. The screen and the service read the same rule so a
/// card never offers an action the server would refuse, and the server never depends on the screen.
///
/// Feedback carries an opinion with nothing left to work, so it can be archived once it is resolved
/// (it is created resolved). A complaint can be archived once it is resolved, or without being
/// resolved when the deal it is about defaulted — that complaint exists because of the default and
/// has no separate outcome to settle. An inquiry always has a lead to keep working.
/// </summary>
public static class ServiceCaseArchiveRules
{
    public static bool CanArchive(
        ServiceCaseKind kind, ServiceCaseStatus status, DealStatus? dealStatus) =>
        kind switch
        {
            ServiceCaseKind.Feedback => status == ServiceCaseStatus.Resolved,
            ServiceCaseKind.Complaint => status == ServiceCaseStatus.Resolved
                || dealStatus == DealStatus.Defaulted,
            _ => false
        };

    /// <summary>The message to show when <see cref="CanArchive"/> is false.</summary>
    public static string Refusal(ServiceCaseKind kind) => kind switch
    {
        ServiceCaseKind.Feedback => "Only feedback that is resolved can be archived.",
        ServiceCaseKind.Complaint =>
            "Only a resolved complaint, or a complaint about a defaulted deal, can be archived.",
        _ => "An inquiry cannot be archived; work its lead instead."
    };
}
