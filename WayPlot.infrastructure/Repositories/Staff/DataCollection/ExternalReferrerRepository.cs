using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DataCollection;

internal sealed class ExternalReferrerRepository(TenantDbContext db) : IExternalReferrerRepository
{
    public Task<ExternalReferrer?> FindByPhoneNormalizedAsync(string phoneNormalized) =>
        db.ExternalReferrers.FirstOrDefaultAsync(referrer => referrer.PhoneNormalized == phoneNormalized);

    public Task<ExternalReferrer?> GetAsync(Guid id) =>
        db.ExternalReferrers.FirstOrDefaultAsync(referrer => referrer.Id == id);

    public void Add(ExternalReferrer referrer) => db.ExternalReferrers.Add(referrer);

    public void AddContactReferral(ContactReferral referral) => db.ContactReferrals.Add(referral);
}
