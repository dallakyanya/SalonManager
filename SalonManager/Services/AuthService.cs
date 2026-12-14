using Microsoft.EntityFrameworkCore;
using SalonManager.Data;
using SalonManager.Helpers;
using SalonManager.Models.Entities;

namespace SalonManager.Services;

/// <summary>Вход по логину и паролю сотрудника из таблицы Employees.</summary>
public class AuthService : IAuthService
{
    private readonly IDbContextFactory<SalonDbContext> _db;

    public AuthService(IDbContextFactory<SalonDbContext> db) => _db = db;

    public Employee? CurrentEmployee { get; private set; }

    public async Task<bool> SignInAsync(string login, string password)
    {
        login = login.Trim().ToLower();
        await using var db = await _db.CreateDbContextAsync();

        var employee = await db.Employees.AsNoTracking()
            .SingleOrDefaultAsync(e => e.IsActive && e.Login != null && e.Login.ToLower() == login);

        if (employee?.PasswordHash == null || !PasswordHasher.Verify(password, employee.PasswordHash))
            return false;

        CurrentEmployee = employee;
        return true;
    }

    public void SignOut() => CurrentEmployee = null;
}
