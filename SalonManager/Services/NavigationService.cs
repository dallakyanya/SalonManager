using Microsoft.Extensions.DependencyInjection;
using SalonManager.ViewModels;

namespace SalonManager.Services;

public class NavigationService : INavigationService
{
    private readonly IServiceProvider _provider;

    public event Action<ViewModelBase>? Navigated;

    public NavigationService(IServiceProvider provider) => _provider = provider;

    public async Task GoToAsync(Type pageType, object? param = null)
    {
        var page = (ViewModelBase)_provider.GetRequiredService(pageType);
        await page.InitializeAsync(param);
        Navigated?.Invoke(page);
    }
}
