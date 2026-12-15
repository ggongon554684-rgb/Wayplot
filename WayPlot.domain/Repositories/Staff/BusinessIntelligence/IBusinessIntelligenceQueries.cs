using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.domain.Repositories.Staff.BusinessIntelligence;

/// <summary>
/// The complete record set behind the Tier B dashboard. Screen repositories cap their lists at 500
/// rows, which is right for a grid but would understate a KPI total; this read model has no cap.
/// The caller passes the scope TenantAccessPolicy produced, so isolation is unchanged.
/// </summary>
public interface IBusinessIntelligenceQueries
{
    Task<BiRecords> LoadAsync(
        TenantDataScope scope, Guid? caseAgentFilter = null, Guid? excludedCaseSubjectStaffId = null);
}
