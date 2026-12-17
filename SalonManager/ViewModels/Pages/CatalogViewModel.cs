using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SalonManager.Helpers;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;
using SalonManager.Services;
using SalonManager.ViewModels.Base;

namespace SalonManager.ViewModels.Pages;

/// <summary>Услуги и цены. Менять их может только управляющий.</summary>
public partial class CatalogViewModel : FormPageViewModel
{
    private readonly ICatalogService _catalog;
    private readonly IDialogService _dialogs;
    private int _editingId;

    public bool CanEdit { get; }

    public ObservableCollection<Service> Services { get; } = new();
    public ObservableCollection<string> Categories { get; } = new();

    /// <summary>Длительность выбирается из списка с шагом 15 минут.</summary>
    public int[] Durations { get; } = Enumerable.Range(1, 16).Select(i => i * 15).ToArray();

    [ObservableProperty]
    private Service? _selected;

    [ObservableProperty]
    private bool _isExisting;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Введите название")]
    private string _name = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Выберите или введите категорию")]
    private string _category = "";

    [ObservableProperty]
    private int _duration = 60;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(FieldRules), nameof(FieldRules.Price))]
    private string _price = "";

    [ObservableProperty]
    private bool _isActive = true;

    public CatalogViewModel(ICatalogService catalog, IDialogService dialogs, IAuthService auth)
    {
        _catalog = catalog;
        _dialogs = dialogs;
        CanEdit = auth.CurrentEmployee?.Role == EmployeeRole.Owner;
        Title = "Услуги и цены";
    }

    public override Task InitializeAsync(object? param) => ReloadAsync(null);

    private async Task ReloadAsync(int? selectId)
    {
        // мастеру и администратору отключённые услуги не показываем
        var services = await _catalog.GetServicesAsync(onlyActive: !CanEdit);
        Services.Clear();
        foreach (var service in services)
            Services.Add(service);

        Categories.Clear();
        foreach (var category in await _catalog.GetCategoriesAsync())
            Categories.Add(category.Name);

        Selected = Services.FirstOrDefault(s => s.Id == selectId);
    }

    partial void OnSelectedChanged(Service? value)
    {
        if (value != null && CanEdit)
            Show(value, value.Category.Name);
    }

    [RelayCommand]
    private void Add()
    {
        Selected = null;
        Show(new Service { DurationMinutes = 60 }, "");
    }

    private void Show(Service service, string category)
    {
        _editingId = service.Id;
        IsExisting = service.Id != 0;
        Name = service.Name;
        Category = category;
        Duration = service.DurationMinutes;
        Price = IsExisting ? service.Price.ToString("0.##") : "";
        IsActive = service.IsActive;
        OpenForm(IsExisting ? "Изменение услуги" : "Новая услуга");
    }

    protected override async Task SaveFormAsync()
    {
        var id = await _catalog.SaveAsync(new Service
        {
            Id = _editingId,
            Name = Name.Trim(),
            DurationMinutes = Duration,
            Price = FieldRules.ToNumber(Price) ?? 0,
            IsActive = IsActive
        }, Category);
        await ReloadAsync(id);
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (!_dialogs.Ask($"Удалить услугу «{Name}»?"))
            return;
        if (!await _catalog.RemoveAsync(_editingId))
            _dialogs.ShowMessage("На эту услугу уже записывались клиенты, поэтому она не удалена, а отключена.");
        CloseForm();
        await ReloadAsync(null);
    }
}
