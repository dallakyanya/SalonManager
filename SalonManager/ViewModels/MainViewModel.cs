using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SalonManager.Models.Enums;
using SalonManager.Services;
using SalonManager.ViewModels.Pages;

namespace SalonManager.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IAuthService _auth;
    private readonly IDialogService _dialogs;

    /// <summary>Пользователь нажал «Выйти».</summary>
    public event Action? LogoutRequested;

    public string EmployeeName => _auth.CurrentEmployee?.FullName ?? "";

    public string RoleName => _auth.CurrentEmployee?.Role switch
    {
        EmployeeRole.Owner => "Управляющий",
        EmployeeRole.Administrator => "Администратор",
        EmployeeRole.Master => "Мастер",
        _ => ""
    };

    public ObservableCollection<MenuEntry> Menu { get; } = new();

    [ObservableProperty]
    private ViewModelBase? _currentPage;

    public MainViewModel(INavigationService navigation, IAuthService auth, IDialogService dialogs)
    {
        _navigation = navigation;
        _auth = auth;
        _dialogs = dialogs;
        _navigation.Navigated += page => CurrentPage = page;

        const EmployeeRole O = EmployeeRole.Owner, A = EmployeeRole.Administrator, M = EmployeeRole.Master;
        Menu.Add(new MenuEntry("Главная", "", typeof(DashboardViewModel), O, A, M));
        Menu.Add(new MenuEntry("Журнал записи", "", typeof(ScheduleViewModel), O, A, M));
        Menu.Add(new MenuEntry("Клиенты", "", typeof(ClientsViewModel), O, A));
        Menu.Add(new MenuEntry("Услуги и цены", "", typeof(CatalogViewModel), O, A, M));
        Menu.Add(new MenuEntry("Сотрудники", "", typeof(EmployeesViewModel), O, A));
        Menu.Add(new MenuEntry("График работы", "", typeof(WorkScheduleViewModel), O, A, M));
        Menu.Add(new MenuEntry("Склад материалов", "", typeof(StubPageViewModel), O, A, M));
        Menu.Add(new MenuEntry("Отчёты", "", typeof(StubPageViewModel), O, A));
        Menu.Add(new MenuEntry("Настройки", "", typeof(StubPageViewModel), O));

        // оставляем только разделы, разрешённые роли вошедшего сотрудника
        var role = _auth.CurrentEmployee?.Role;
        foreach (var entry in Menu.Where(m => role == null || !m.Roles.Contains(role.Value)).ToList())
            Menu.Remove(entry);
    }

    public Task StartAsync() => OpenAsync(Menu.First());

    [RelayCommand]
    private async Task OpenAsync(MenuEntry entry)
    {
        foreach (var item in Menu)
            item.IsSelected = item == entry;
        await _navigation.GoToAsync(entry.PageType, entry.Title);
    }

    [RelayCommand]
    private void Logout()
    {
        if (_dialogs.Ask("Выйти из программы под текущим пользователем?"))
        {
            _auth.SignOut();
            LogoutRequested?.Invoke();
        }
    }
}
