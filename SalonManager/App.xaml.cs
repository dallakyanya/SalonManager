using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SalonManager.Services;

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
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _provider?.Dispose();
        base.OnExit(e);
    }
}
