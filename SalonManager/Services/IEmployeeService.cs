using SalonManager.Models.Entities;

namespace SalonManager.Services;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync();

    /// <summary>Работающие мастера вместе с их услугами.</summary>
    Task<List<Employee>> GetMastersAsync();

    /// <param name="employee">Данные из формы.</param>
    /// <param name="serviceIds">Услуги, которые выполняет мастер.</param>
    /// <param name="newPassword">Новый пароль или null, если его не меняли.</param>
    Task<int> SaveAsync(Employee employee, IReadOnlyCollection<int> serviceIds, string? newPassword);
}
