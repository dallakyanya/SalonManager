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

/// <summary>Услуга с галочкой в карточке мастера.</summary>
public partial class ServiceCheck : ObservableObject
{
    public Service Service { get; }

    [ObservableProperty]
    private bool _isChecked;

    public ServiceCheck(Service service, bool isChecked)
    {
        Service = service;
        _isChecked = isChecked;
    }
}

public record RoleOption(EmployeeRole Role, string Name);

public partial class EmployeesViewModel : FormPageViewModel
{
    private readonly IEmployeeService _employees;
    private readonly ICatalogService _catalog;
    private int _editingId;

    /// <summary>Администратор видит сотрудников, но изменить их может только управляющий.</summary>
    public bool CanEdit { get; }

    public ObservableCollection<Employee> Employees { get; } = new();
    public ObservableCollection<ServiceCheck> ServiceChecks { get; } = new();

    public RoleOption[] Roles { get; } =
    {
        new(EmployeeRole.Master, "Мастер"),
        new(EmployeeRole.Administrator, "Администратор"),
        new(EmployeeRole.Owner, "Управляющий")
    };

    [ObservableProperty]
    private Employee? _selected;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Введите ФИО")]
    private string _fullName = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(FieldRules), nameof(FieldRules.Phone))]
    private string _phone = "";

    [ObservableProperty]
    private string _position = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMaster))]
    private EmployeeRole _role;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(FieldRules), nameof(FieldRules.Percent))]
    private string _commission = "0";

    [ObservableProperty]
    private bool _isActive = true;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [RegularExpression("^[A-Za-z0-9_.]{3,40}$", ErrorMessage = "Латинские буквы и цифры, от 3 символов")]
    private string _login = "";

    [ObservableProperty]
    private string _newPassword = "";

    public bool IsMaster => Role == EmployeeRole.Master;

    public EmployeesViewModel(IEmployeeService employees, ICatalogService catalog, IAuthService auth)
    {
        _employees = employees;
        _catalog = catalog;
        CanEdit = auth.CurrentEmployee?.Role == EmployeeRole.Owner;
        Title = "Сотрудники";
    }

    public override Task InitializeAsync(object? param) => ReloadAsync(null);

    private async Task ReloadAsync(int? selectId)
    {
        var all = await _employees.GetAllAsync();
        Employees.Clear();
        foreach (var employee in all)
            Employees.Add(employee);
        Selected = Employees.FirstOrDefault(e => e.Id == selectId);
    }

    async partial void OnSelectedChanged(Employee? value)
    {
        if (value != null && CanEdit)
            await ShowAsync(value);
    }

    [RelayCommand]
    private Task AddAsync()
    {
        Selected = null;
        return ShowAsync(new Employee { Role = EmployeeRole.Master, Position = "Мастер", CommissionPercent = 40 });
    }

    private async Task ShowAsync(Employee employee)
    {
        var services = await _catalog.GetServicesAsync(onlyActive: true);
        ServiceChecks.Clear();
        foreach (var service in services)
            ServiceChecks.Add(new ServiceCheck(service, employee.CanPerform(service.Id)));

        _editingId = employee.Id;
        FullName = employee.FullName;
        Phone = PhoneFormatter.Display(employee.Phone);
        Position = employee.Position;
        Role = employee.Role;
        Commission = employee.CommissionPercent.ToString("0.##");
        IsActive = employee.IsActive;
        Login = employee.Login ?? "";
        NewPassword = "";
        OpenForm(employee.Id == 0 ? "Новый сотрудник" : "Карточка сотрудника");
    }

    protected override async Task SaveFormAsync()
    {
        var id = await _employees.SaveAsync(new Employee
        {
            Id = _editingId,
            FullName = FullName.Trim(),
            Phone = PhoneFormatter.Normalize(Phone)!,
            Position = Position.Trim(),
            Role = Role,
            CommissionPercent = IsMaster ? FieldRules.ToNumber(Commission) ?? 0 : 0,
            IsActive = IsActive,
            Login = Login
        }, ServiceChecks.Where(c => c.IsChecked).Select(c => c.Service.Id).ToList(), NewPassword);
        await ReloadAsync(id);
    }
}
