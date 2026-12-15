using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.Admin;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.Admin;
internal sealed class SettingRepository(TenantDbContext db) : ISettingRepository
{
    public Task<Setting?> GetForDisplayAsync(string key) =>
        db.Settings.AsNoTracking().FirstOrDefaultAsync(setting => setting.Key == key);

    public Task<Setting?> GetByKeyAsync(string key) =>
        db.Settings.FirstOrDefaultAsync(setting => setting.Key == key);

    public void Add(Setting setting) => db.Settings.Add(setting);
}
