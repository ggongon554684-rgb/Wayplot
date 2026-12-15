using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DealsPayments;
internal sealed class PaymentRepository(TenantDbContext db) : IPaymentRepository
{
    public Task<Payment?> GetAsync(Guid id) =>
        db.Payments
            .Include(payment => payment.Deal).ThenInclude(deal => deal.Parcel)
            .Include(payment => payment.Deal).ThenInclude(deal => deal.Payments)
            .FirstOrDefaultAsync(payment => payment.Id == id);

    public async Task<IReadOnlyList<Payment>> ListByDealAsync(Guid dealId) =>
        await db.Payments.AsNoTracking()
            .Where(payment => payment.DealId == dealId)
            .OrderByDescending(payment => payment.PaidAtUtc)
            .ThenByDescending(payment => payment.Id)
            .Take(500)
            .ToListAsync();

    public Task<bool> ReceiptExistsAsync(string receiptNo) =>
        db.Payments.AnyAsync(payment => payment.ReceiptNo == receiptNo);

    public void Add(Payment payment) => db.Payments.Add(payment);
}
