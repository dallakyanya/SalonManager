using System.Globalization;

namespace SalonManager.ViewModels.Pages;

/// <summary>Главная страница: сводка за день (пока только дата, данные появятся вместе с базой).</summary>
public class DashboardViewModel : ViewModelBase
{
    public string Today { get; } = DateTime.Today.ToString("dddd, d MMMM yyyy", new CultureInfo("ru-RU"));

    public DashboardViewModel()
    {
        Title = "Главная";
    }
}
