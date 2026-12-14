using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonManager.Data;
using SalonManager.Helpers;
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
        services.AddDbContextFactory<SalonDbContext>(o => o.UseSqlite(AppPaths.ConnectionString));

        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddSingleton<IAuthService, AuthService>();

        services.AddTransient<LoginViewModel>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<StubPageViewModel>();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        if (!PrepareDatabase())
        {
            Shutdown();
            return;
        }
        ShowLogin();
    }

    /// <summary>Создаёт папку с данными, применяет миграции и заполняет справочники.</summary>
    private static bool PrepareDatabase()
    {
        try
        {
            System.IO.Directory.CreateDirectory(AppPaths.DataFolder);
            using var db = Services.GetRequiredService<IDbContextFactory<SalonDbContext>>().CreateDbContext();
            DbSeeder.Seed(db);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось подготовить базу данных:\n" + ex.Message, "Салон-Менеджер",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    /// <summary>Окно входа открывается модально; если его закрыли без входа, программа завершается.</summary>
    private void ShowLogin()
    {
        var vm = Services.GetRequiredService<LoginViewModel>();
        var window = new LoginWindow { DataContext = vm };
        vm.Succeeded += () => window.DialogResult = true;

        if (window.ShowDialog() == true)
            ShowMain();
        else
            Shutdown();
    }

    private async void ShowMain()
    {
        var vm = Services.GetRequiredService<MainViewModel>();
        var window = new MainWindow { DataContext = vm };
        var logout = false;

        vm.LogoutRequested += () =>
        {
            logout = true;
            window.Close();
        };
        window.Closed += (_, _) =>
        {
            if (logout)
                ShowLogin();
            else
                Shutdown();
        };

        window.Show();
        await vm.StartAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _provider?.Dispose();
        base.OnExit(e);
    }
}
