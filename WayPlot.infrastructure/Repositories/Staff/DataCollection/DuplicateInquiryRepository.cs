using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DataCollection;
internal sealed class DuplicateInquiryRepository(TenantDbContext db) : IDuplicateInquiryRepository
{
    public void Add(DuplicateInquiry inquiry) => db.DuplicateInquiries.Add(inquiry);
}
