using Microsoft.EntityFrameworkCore;
using SalonManager.Data;
using SalonManager.Helpers;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;

namespace SalonManager.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IDbContextFactory<SalonDbContext> _db;

    public EmployeeService(IDbContextFactory<SalonDbContext> db) => _db = db;

    public async Task<List<Employee>> GetAllAsync()
    {
        await using var db = await _db.CreateDbContextAsync();
        return await db.Employees.AsNoTracking().Include(e => e.Services)
            .OrderByDescending(e => e.IsActive).ThenBy(e => e.Role).ThenBy(e => e.FullName)
            .ToListAsync();
    }

    public async Task<List<Employee>> GetMastersAsync()
    {
        await using var db = await _db.CreateDbContextAsync();
        return await db.Employees.AsNoTracking().Include(e => e.Services)
            .Where(e => e.IsActive && e.Role == EmployeeRole.Master)
            .OrderBy(e => e.FullName)
            .ToListAsync();
    }

    public async Task<int> SaveAsync(Employee employee, IReadOnlyCollection<int> serviceIds, string? newPassword)
    {
        await using var db = await _db.CreateDbContextAsync();
        var login = string.IsNullOrWhiteSpace(employee.Login) ? null : employee.Login.Trim().ToLower();

        if (login != null && await db.Employees.AnyAsync(e => e.Login == login && e.Id != employee.Id))
            throw new SalonException("Такой логин уже занят");

        var target = employee.Id == 0
            ? db.Employees.Add(new Employee()).Entity
            : await db.Employees.Include(e => e.Services).SingleAsync(e => e.Id == employee.Id);

        if (target is { Role: EmployeeRole.Owner, IsActive: true } && target.Id != 0 &&
            (employee.Role != EmployeeRole.Owner || !employee.IsActive || login == null) &&
            !await db.Employees.AnyAsync(e => e.Role == EmployeeRole.Owner && e.IsActive && e.Login != null && e.Id != target.Id))
            throw new SalonException("В программе должен остаться хотя бы один управляющий с логином");

        if (login != null && target.PasswordHash == null && string.IsNullOrEmpty(newPassword))
            throw new SalonException("Задайте пароль для входа");
        if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 4)
            throw new SalonException("Пароль слишком короткий, нужно хотя бы 4 символа");

        target.FullName = employee.FullName;
        target.Phone = employee.Phone;
        target.Position = employee.Position;
        target.Role = employee.Role;
        target.CommissionPercent = employee.CommissionPercent;
        target.IsActive = employee.IsActive;
        target.Login = login;
        if (login == null)
            target.PasswordHash = null;
        else if (!string.IsNullOrEmpty(newPassword))
            target.PasswordHash = PasswordHasher.Hash(newPassword);

        // список услуг заменяем целиком, EF сам обновит таблицу EmployeeServices
        target.Services.Clear();
        if (employee.Role == EmployeeRole.Master)
            target.Services.AddRange(await db.Services.Where(s => serviceIds.Contains(s.Id)).ToListAsync());

        await db.SaveChangesAsync();
        return target.Id;
    }
}
