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

/// <summary>Клиенты: список с поиском и карточка с историей посещений.</summary>
public partial class ClientsViewModel : FormPageViewModel
{
    private readonly IClientService _clients;
    private readonly IDialogService _dialogs;
    private Client _editing = new();

    public ObservableCollection<Client> Clients { get; } = new();
    public ObservableCollection<Appointment> History { get; } = new();

    [ObservableProperty]
    private string _search = "";

    [ObservableProperty]
    private Client? _selected;

    /// <summary>Сколько клиент заплатил за все выполненные услуги.</summary>
    [ObservableProperty]
    private decimal _totalSpent;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private bool _isExisting;

    // поля формы
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Введите ФИО")]
    private string _fullName = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(FieldRules), nameof(FieldRules.Phone))]
    private string _phone = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(FieldRules), nameof(FieldRules.PastDate))]
    private DateTime? _birthDate;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [RegularExpression(@"^\s*[^@\s]+@[^@\s]+\.[^@\s]+\s*$", ErrorMessage = "Неверный e-mail")]
    private string _email = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(FieldRules), nameof(FieldRules.Percent))]
    private string _discount = "0";

    [ObservableProperty]
    private string _notes = "";

    public ClientsViewModel(IClientService clients, IDialogService dialogs)
    {
        _clients = clients;
        _dialogs = dialogs;
        Title = "Клиенты";
    }

    public override Task InitializeAsync(object? param) => ReloadAsync(null);

    async partial void OnSearchChanged(string value) => await ReloadAsync(null);

    private async Task ReloadAsync(int? selectId)
    {
        var found = await _clients.SearchAsync(Search);
        Clients.Clear();
        foreach (var client in found)
            Clients.Add(client);
        Selected = Clients.FirstOrDefault(c => c.Id == selectId);
    }

    async partial void OnSelectedChanged(Client? value)
    {
        if (value != null)
            await ShowAsync(value);
    }

    private async Task ShowAsync(Client client)
    {
        _editing = client;
        IsExisting = client.Id != 0;
        FullName = client.FullName;
        Phone = PhoneFormatter.Display(client.Phone);
        BirthDate = client.BirthDate;
        Email = client.Email ?? "";
        Discount = client.DiscountPercent.ToString("0.##");
        Notes = client.Notes ?? "";
        OpenForm(IsExisting ? "Карточка клиента" : "Новый клиент");

        History.Clear();
        if (IsExisting)
            foreach (var visit in await _clients.GetHistoryAsync(client.Id))
                History.Add(visit);
        TotalSpent = History.Where(a => a.Status == AppointmentStatus.Completed).Sum(a => a.Payment?.Amount ?? a.Price);
    }

    [RelayCommand]
    private Task AddAsync()
    {
        Selected = null;
        return ShowAsync(new Client());
    }

    protected override async Task SaveFormAsync()
    {
        var saved = await _clients.SaveAsync(new Client
        {
            Id = _editing.Id,
            CreatedAt = _editing.CreatedAt,
            FullName = FullName.Trim(),
            Phone = Phone,
            BirthDate = BirthDate,
            Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim(),
            DiscountPercent = FieldRules.ToNumber(Discount) ?? 0,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()
        });
        await ReloadAsync(saved.Id);
    }

    [RelayCommand(CanExecute = nameof(IsExisting))]
    private async Task DeleteAsync()
    {
        if (!_dialogs.Ask($"Удалить клиента {_editing.FullName}?"))
            return;
        try
        {
            await _clients.DeleteAsync(_editing.Id);
            CloseForm();
            await ReloadAsync(null);
        }
        catch (SalonException ex)
        {
            _dialogs.ShowError(ex.Message);
        }
    }
}
