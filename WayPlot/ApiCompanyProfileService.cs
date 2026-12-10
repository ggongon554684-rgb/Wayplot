using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.Admin;

namespace WayPlot;

/// <summary>
/// ICompanyProfileService over WayPlot.api. Sends the same request records the in-process service
/// takes and returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiCompanyProfileService(HttpClient http, AuthClient auth) : ICompanyProfileService
{
    private const string BaseRoute = "api/v1/company-profile";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<CompanyProfileSnapshot>> GetAsync() =>
        call.SendAsync<CompanyProfileSnapshot>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<CompanyProfileSnapshot>> SaveAsync(CompanyProfileRequest request) =>
        call.SendAsync<CompanyProfileSnapshot>(HttpMethod.Put, BaseRoute, request);
}
