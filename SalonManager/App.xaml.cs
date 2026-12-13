using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SalonManager.Services;
using SalonManager.ViewModels;
using SalonManager.ViewModels.Pages;
using SalonManager.Views;

namespace SalonManager;

public partial class App : Application
{
    private ServiceProvider? _provider;

    public static IServiceProvider Services => ((App)Current)._provider!;

    public App()
    {
        var services = new ServiceCollection();
        RegisterServices(services);
        _provider = services.BuildServiceProvider();

        // любая необработанная ошибка показывается пользователю, программа не закрывается
        DispatcherUnhandledException += (_, e) =>
        {
            Services.GetRequiredService<IDialogService>().ShowError("Ошибка: " + e.Exception.Message);
            e.Handled = true;
        };
    }

    private static void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddTransient<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<StubPageViewModel>();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var vm = Services.GetRequiredService<MainViewModel>();
        new MainWindow { DataContext = vm }.Show();
        await vm.StartAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _provider?.Dispose();
        base.OnExit(e);
    }
}
