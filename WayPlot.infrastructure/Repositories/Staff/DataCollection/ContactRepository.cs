using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DataCollection;
internal sealed class ContactRepository(TenantDbContext db) : IContactRepository
{
    public Task<Contact?> GetAsync(Guid id, TenantDataScope? scope = null) =>
        ApplyScope(db.Contacts.Include(c => c.Referral).ThenInclude(r => r!.ExternalReferrer), scope)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<IReadOnlyList<Contact>> ListReferralContactsAsync(TenantDataScope? scope = null) =>
        await ApplyScope(db.Contacts.AsNoTracking(), scope)
            .OrderBy(c => c.FullName)
            .Take(500)
            .ToListAsync();

    public async Task<Contact?> FindByPhoneOrEmailAsync(string? phoneNormalized, string? email)
    {
        var query = db.Contacts.Include(c => c.Referral).ThenInclude(r => r!.ExternalReferrer);
        // Phone is the stronger match, so it is tried first.
        if (phoneNormalized is not null)
        {
            var byPhone = await query.FirstOrDefaultAsync(c => c.PhoneNormalized == phoneNormalized);
            if (byPhone is not null) return byPhone;
        }

        if (email is not null)
            return await query.FirstOrDefaultAsync(c => c.Email == email);

        return null;
    }

    public async Task<IReadOnlyList<Contact>> FindMatchesAsync(
        IReadOnlyCollection<string> phoneNumbers,
        IReadOnlyCollection<string> emails,
        TenantDataScope? scope = null)
    {
        var phones = phoneNumbers.Distinct().ToArray();
        var addresses = emails.Distinct().ToArray();
        if (phones.Length == 0 && addresses.Length == 0)
            return Array.Empty<Contact>();

        return await ApplyScope(
                db.Contacts.AsNoTracking().Include(c => c.Referral).ThenInclude(r => r!.ExternalReferrer),
                scope)
            .Where(c =>
                (c.PhoneNormalized != null && phones.Contains(c.PhoneNormalized))
                || (c.Email != null && addresses.Contains(c.Email)))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Contact>> SearchAsync(string? text, TenantDataScope? scope = null)
    {
        var query = ApplyScope(
            db.Contacts.AsNoTracking().Include(c => c.Referral).ThenInclude(r => r!.ExternalReferrer),
            scope);

        var term = text?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var digits = new string(term.Where(char.IsDigit).ToArray());

            // Three or more digits is treated as a phone search too, so "0917 123" finds "09171234567".
            if (digits.Length >= 3)
            {
                var normalizedPhone = PhoneNormalizer.Normalize(term);
                var phoneTerm = normalizedPhone ?? digits;
                query = query.Where(c => c.FullName.Contains(term)
                                      || (c.Email != null && c.Email.Contains(term))
                                      || (c.PhoneNormalized != null && c.PhoneNormalized.Contains(phoneTerm)));
            }
            else
                query = query.Where(c => c.FullName.Contains(term)
                                      || (c.Email != null && c.Email.Contains(term)));
        }

        return await query.OrderBy(c => c.FullName).Take(500).ToListAsync();
    }

    public void Add(Contact contact) => db.Contacts.Add(contact);

    private IQueryable<Contact> ApplyScope(IQueryable<Contact> query, TenantDataScope? scope) =>
        scope?.Kind switch
        {
            TenantDataScopeKind.Agent when scope.Value.StaffId is { } staffId => query.Where(contact =>
                contact.AssignedStaffId == staffId
                || db.Leads.Any(lead => lead.ContactId == contact.Id && lead.AssignedStaffId == staffId)),
            TenantDataScopeKind.Branch when scope.Value.BranchId is { } branchId => query.Where(contact =>
                contact.BranchId == branchId
                || db.Leads.Any(lead => lead.ContactId == contact.Id && lead.BranchId == branchId)),
            _ => query
        };
}
