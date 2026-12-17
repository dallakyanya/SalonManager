using Microsoft.EntityFrameworkCore;
using SalonManager.Data;
using SalonManager.Models.Entities;

namespace SalonManager.Services;

public class CatalogService : ICatalogService
{
    private readonly IDbContextFactory<SalonDbContext> _db;

    public CatalogService(IDbContextFactory<SalonDbContext> db) => _db = db;

    public async Task<List<ServiceCategory>> GetCategoriesAsync()
    {
        await using var db = await _db.CreateDbContextAsync();
        return await db.ServiceCategories.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
    }

    public async Task<List<Service>> GetServicesAsync(bool onlyActive = false)
    {
        await using var db = await _db.CreateDbContextAsync();
        return await db.Services.AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Masters.Where(m => m.IsActive))
            .Where(s => s.IsActive || !onlyActive)
            .OrderBy(s => s.CategoryId).ThenBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<int> SaveAsync(Service service, string categoryName)
    {
        if (service.DurationMinutes <= 0 || service.DurationMinutes % 15 != 0)
            throw new SalonException("Длительность должна делиться на 15 минут");

        categoryName = categoryName.Trim();
        await using var db = await _db.CreateDbContextAsync();
        if (await db.Services.AnyAsync(s => s.Name == service.Name && s.Id != service.Id))
            throw new SalonException("Услуга с таким названием уже есть");

        var category = await db.ServiceCategories.FirstOrDefaultAsync(c => c.Name == categoryName)
                       ?? db.ServiceCategories.Add(new ServiceCategory { Name = categoryName }).Entity;

        var target = service.Id == 0
            ? db.Services.Add(new Service()).Entity
            : await db.Services.SingleAsync(s => s.Id == service.Id);
        target.Category = category;
        target.Name = service.Name;
        target.Price = service.Price;
        target.DurationMinutes = service.DurationMinutes;
        target.IsActive = service.IsActive;

        await db.SaveChangesAsync();
        return target.Id;
    }

    public async Task<bool> RemoveAsync(int serviceId)
    {
        await using var db = await _db.CreateDbContextAsync();
        var service = await db.Services.Include(s => s.Masters).SingleAsync(s => s.Id == serviceId);
        var used = await db.Appointments.AnyAsync(a => a.ServiceId == serviceId);
        if (used)
        {
            service.IsActive = false;
        }
        else
        {
            service.Masters.Clear(); // сначала убираем связи из EmployeeServices
            db.Services.Remove(service);
        }
        await db.SaveChangesAsync();
        return !used;
    }
}
