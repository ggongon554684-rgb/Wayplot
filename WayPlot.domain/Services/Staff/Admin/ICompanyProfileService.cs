using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.Admin;

namespace WayPlot.domain.Services.Staff.Admin;

/// <summary>
/// Contract for reading and saving the tenant company profile (letterhead).
/// Implemented by <see cref="CompanyProfileService"/> in-process and by ApiCompanyProfileService over WayPlot.api.
/// </summary>
public interface ICompanyProfileService
{
    Task<ServiceResult<CompanyProfileSnapshot>> GetAsync();
    Task<ServiceResult<CompanyProfileSnapshot>> SaveAsync(CompanyProfileRequest request);
}
