using SalonManager.Models.Entities;

namespace SalonManager.Services;

public interface IClientService
{
    /// <summary>Поиск по части ФИО или телефона. Пустая строка возвращает всех.</summary>
    Task<List<Client>> SearchAsync(string? text);
    Task<Client?> FindByPhoneAsync(string phone);
    Task<List<Appointment>> GetHistoryAsync(int clientId);
    Task<Client> SaveAsync(Client client);
    Task DeleteAsync(int clientId);
}
