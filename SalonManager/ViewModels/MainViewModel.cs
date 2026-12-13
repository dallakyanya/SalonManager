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

    public ObservableCollection<MenuEntry> Menu { get; } = new();

    [ObservableProperty]
    private ViewModelBase? _currentPage;

    public MainViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        _navigation.Navigated += page => CurrentPage = page;

        const EmployeeRole O = EmployeeRole.Owner, A = EmployeeRole.Administrator, M = EmployeeRole.Master;
        Menu.Add(new MenuEntry("Главная", "", typeof(DashboardViewModel), O, A, M));
        Menu.Add(new MenuEntry("Журнал записи", "", typeof(StubPageViewModel), O, A, M));
        Menu.Add(new MenuEntry("Клиенты", "", typeof(StubPageViewModel), O, A));
        Menu.Add(new MenuEntry("Услуги и цены", "", typeof(StubPageViewModel), O, A, M));
        Menu.Add(new MenuEntry("Сотрудники", "", typeof(StubPageViewModel), O, A));
        Menu.Add(new MenuEntry("График работы", "", typeof(StubPageViewModel), O, A, M));
        Menu.Add(new MenuEntry("Склад материалов", "", typeof(StubPageViewModel), O, A, M));
        Menu.Add(new MenuEntry("Отчёты", "", typeof(StubPageViewModel), O, A));
        Menu.Add(new MenuEntry("Настройки", "", typeof(StubPageViewModel), O));
    }

    public Task StartAsync() => OpenAsync(Menu.First());

    [RelayCommand]
    private async Task OpenAsync(MenuEntry entry)
    {
        foreach (var item in Menu)
            item.IsSelected = item == entry;
        await _navigation.GoToAsync(entry.PageType, entry.Title);
    }
}
