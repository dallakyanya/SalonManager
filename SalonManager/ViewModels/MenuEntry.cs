using CommunityToolkit.Mvvm.ComponentModel;
using SalonManager.Models.Enums;

namespace SalonManager.ViewModels;

/// <summary>Пункт бокового меню.</summary>
public partial class MenuEntry : ObservableObject
{
    public string Title { get; }

    /// <summary>Символ из шрифта Segoe MDL2 Assets.</summary>
    public string Icon { get; }

    public Type PageType { get; }

    public EmployeeRole[] Roles { get; }

    [ObservableProperty]
    private bool _isSelected;

    public MenuEntry(string title, string icon, Type pageType, params EmployeeRole[] roles)
    {
        Title = title;
        Icon = icon;
        PageType = pageType;
        Roles = roles;
    }
}
