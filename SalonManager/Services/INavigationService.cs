using SalonManager.ViewModels;

namespace SalonManager.Services;

public interface INavigationService
{
    /// <summary>Срабатывает, когда открыт новый экран.</summary>
    event Action<ViewModelBase>? Navigated;

    Task GoToAsync(Type pageType, object? param = null);
}
