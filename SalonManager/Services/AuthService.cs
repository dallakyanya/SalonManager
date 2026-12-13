using SalonManager.Helpers;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;

namespace SalonManager.Services;

/// <summary>
/// Вход в программу. Сотрудники пока заданы в коде, после подключения базы данных
/// будут загружаться из таблицы Employees.
/// </summary>
public class AuthService : IAuthService
{
    private readonly List<Employee> _employees = new()
    {
        new() { Id = 1, FullName = "Орлова Марина Викторовна", Role = EmployeeRole.Owner, Login = "owner", PasswordHash = PasswordHasher.Hash("owner") },
        new() { Id = 2, FullName = "Белова Анна Сергеевна", Role = EmployeeRole.Administrator, Login = "admin", PasswordHash = PasswordHasher.Hash("admin") },
        new() { Id = 3, FullName = "Ким Елена Олеговна", Role = EmployeeRole.Master, Login = "master", PasswordHash = PasswordHasher.Hash("master") },
    };

    public Employee? CurrentEmployee { get; private set; }

    public bool SignIn(string login, string password)
    {
        var employee = _employees.FirstOrDefault(e =>
            e.IsActive && e.Login != null &&
            e.Login.Equals(login.Trim(), StringComparison.OrdinalIgnoreCase));

        if (employee?.PasswordHash == null || !PasswordHasher.Verify(password, employee.PasswordHash))
            return false;

        CurrentEmployee = employee;
        return true;
    }

    public void SignOut() => CurrentEmployee = null;
}
