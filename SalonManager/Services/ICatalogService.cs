using SalonManager.Models.Entities;

namespace SalonManager.Services;

/// <summary>Услуги и их категории.</summary>
public interface ICatalogService
{
    Task<List<ServiceCategory>> GetCategoriesAsync();
    Task<List<Service>> GetServicesAsync(bool onlyActive = false);

    /// <summary>Сохраняет услугу. Если категории с таким названием нет, она создаётся.</summary>
    Task<int> SaveAsync(Service service, string categoryName);

    /// <summary>Удаляет услугу, а если по ней были записи, отключает её.</summary>
    /// <returns>true, если услуга удалена; false, если только отключена.</returns>
    Task<bool> RemoveAsync(int serviceId);
}
