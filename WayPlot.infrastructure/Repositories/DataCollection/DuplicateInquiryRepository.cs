using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.DataCollection;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.DataCollection;
internal sealed class DuplicateInquiryRepository(TenantDbContext db) : IDuplicateInquiryRepository
{
    public void Add(DuplicateInquiry inquiry) => db.DuplicateInquiries.Add(inquiry);
}
