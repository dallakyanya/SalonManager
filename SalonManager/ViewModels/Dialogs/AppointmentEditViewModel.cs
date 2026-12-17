using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SalonManager.Helpers;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;
using SalonManager.Services;
using SalonManager.ViewModels.Base;

namespace SalonManager.ViewModels.Dialogs;

/// <summary>С чем открыть карточку: существующая запись либо заготовка новой (день, а если нажали на клетку, то мастер и время).</summary>
public record AppointmentRequest(Appointment? Existing = null, Employee? Master = null, DateTime? Start = null, DateTime? Day = null);

/// <summary>Карточка записи: выбор клиента, услуги, мастера и времени, перенос и отмена.</summary>
public partial class AppointmentEditViewModel : DialogViewModel
{
    private readonly IAppointmentService _appointments;
    private readonly IClientService _clients;
    private readonly ICatalogService _catalog;
    private readonly IScheduleService _schedule;
    private Appointment? _existing;
    private bool _loading;

    public ObservableCollection<Service> Services { get; } = new();
    public ObservableCollection<Employee> Masters { get; } = new();
    public ObservableCollection<TimeOnly> Times { get; } = new();
    public ObservableCollection<Client> FoundClients { get; } = new();
    public ObservableCollection<Slot> Slots { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPrice), nameof(HasClient), nameof(NeedsClient))]
    private Client? _client;

    [ObservableProperty]
    private string _clientSearch = "";

    [ObservableProperty]
    private string _newClientName = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPrice))]
    [NotifyCanExecuteChangedFor(nameof(FindSlotsCommand))]
    private Service? _service;

    [ObservableProperty]
    private Employee? _master;

    [ObservableProperty]
    private DateTime _date = DateTime.Today;

    [ObservableProperty]
    private TimeOnly? _time;

    [ObservableProperty]
    private string _comment = "";

    [ObservableProperty]
    private string _cancelReason = "";

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    private Slot? _selectedSlot;

    public bool HasClient => Client != null;
    public bool NeedsClient => Client == null;

    /// <summary>Ввели полный телефон, которого нет в базе: предлагаем создать клиента.</summary>
    public bool NeedsNewClient =>
        Client == null && FoundClients.Count == 0 && PhoneFormatter.Normalize(ClientSearch) != null;

    public bool CanEdit => _existing == null || _existing.Status == AppointmentStatus.Scheduled;

    /// <summary>Отменить или отметить неявку можно только у созданной и ещё не закрытой записи.</summary>
    public bool CanClose => _existing != null && CanEdit;

    public decimal TotalPrice
    {
        get
        {
            // у сохранённой записи цена не меняется, пока не выбрали другую услугу или клиента
            if (_existing != null && Service?.Id == _existing.ServiceId && Client?.Id == _existing.ClientId)
                return _existing.Price;
            return Service == null ? 0 : AppointmentService.PriceWithDiscount(Service.Price, Client?.DiscountPercent ?? 0);
        }
    }

    public AppointmentEditViewModel(IAppointmentService appointments, IClientService clients,
        ICatalogService catalog, IScheduleService schedule)
    {
        _appointments = appointments;
        _clients = clients;
        _catalog = catalog;
        _schedule = schedule;
    }

    public override async Task InitializeAsync(object? param)
    {
        var request = param as AppointmentRequest ?? new AppointmentRequest();
        _existing = request.Existing;
        Title = _existing == null ? "Новая запись" : "Карточка записи";

        var hours = await _schedule.GetSalonHoursAsync();
        for (var t = hours.Open.ToTimeSpan(); t < hours.Close.ToTimeSpan(); t += TimeSpan.FromMinutes(15))
            Times.Add(TimeOnly.FromTimeSpan(t));

        // если запись создают из колонки мастера, показываем только его услуги
        foreach (var service in await _catalog.GetServicesAsync())
        {
            var suits = service.IsActive && (request.Master == null || service.Masters.Any(m => m.Id == request.Master.Id));
            if (suits || service.Id == _existing?.ServiceId)
                Services.Add(service);
        }

        _loading = true;
        var start = _existing?.StartTime ?? request.Start;
        if (start != null)
        {
            Date = start.Value.Date;
            Time = TimeOnly.FromDateTime(start.Value);
        }
        else if (request.Day > DateTime.Today)
        {
            Date = request.Day.Value;
        }
        Client = _existing?.Client;
        Comment = _existing?.Comment ?? "";
        Service = Services.FirstOrDefault(s => s.Id == _existing?.ServiceId);
        if (Service != null)
        {
            FillMasters(_existing?.EmployeeId);
        }
        else if (request.Master != null)
        {
            Masters.Add(request.Master);
            Master = request.Master;
        }
        _loading = false;
    }

    /// <summary>В списке остаются только мастера, которые выполняют выбранную услугу.</summary>
    private void FillMasters(int? preferredId)
    {
        Masters.Clear();
        if (Service != null)
            foreach (var master in Service.Masters.OrderBy(m => m.FullName))
                Masters.Add(master);
        Master = Masters.FirstOrDefault(m => m.Id == preferredId) ?? (Masters.Count == 1 ? Masters[0] : null);
    }

    partial void OnServiceChanged(Service? value)
    {
        Slots.Clear();
        if (!_loading)
            FillMasters(Master?.Id);
    }

    // выбрали свободное окно: подставляем мастера, день и время
    partial void OnSelectedSlotChanged(Slot? value)
    {
        if (value == null)
            return;
        Master = Masters.FirstOrDefault(m => m.Id == value.Master.Id);
        Date = value.Start.Date;
        Time = TimeOnly.FromDateTime(value.Start);
    }

    async partial void OnClientSearchChanged(string value)
    {
        var found = value.Trim().Length < 3 ? new List<Client>() : await _clients.SearchAsync(value);
        FoundClients.Clear();
        foreach (var client in found.Take(5))
            FoundClients.Add(client);
        OnPropertyChanged(nameof(NeedsNewClient));
    }

    [RelayCommand]
    private void ChooseClient(Client client)
    {
        Client = client;
        Error = null;
    }

    [RelayCommand]
    private void ChangeClient()
    {
        Client = null;
        ClientSearch = "";
    }

    [RelayCommand]
    private Task CreateClientAsync() => RunAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(NewClientName))
            throw new SalonException("Введите имя клиента");
        Client = await _clients.SaveAsync(new Client { FullName = NewClientName.Trim(), Phone = ClientSearch });
    });

    private bool HasService() => Service != null;

    [RelayCommand(CanExecute = nameof(HasService))]
    private Task FindSlotsAsync() => RunAsync(async () =>
    {
        var found = await _appointments.FindFreeSlotsAsync(Service!.Id, DateOnly.FromDateTime(Date));
        Slots.Clear();
        foreach (var slot in found)
            Slots.Add(slot);
        if (found.Count == 0)
            throw new SalonException("На две недели вперёд свободного времени нет");
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (Client == null) throw new SalonException("Выберите клиента");
        if (Service == null) throw new SalonException("Выберите услугу");
        if (Master == null) throw new SalonException("Выберите мастера");
        if (Time == null) throw new SalonException("Выберите время");

        await _appointments.SaveAsync(new Appointment
        {
            Id = _existing?.Id ?? 0,
            ClientId = Client.Id,
            ServiceId = Service.Id,
            EmployeeId = Master.Id,
            StartTime = Date.Date + Time.Value.ToTimeSpan(),
            Comment = string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim()
        });
        Close(true);
    });

    [RelayCommand]
    private Task CancelAppointmentAsync() => RunAsync(async () =>
    {
        await _appointments.CancelAsync(_existing!.Id, CancelReason);
        Close(true);
    });

    [RelayCommand]
    private Task NoShowAsync() => RunAsync(async () =>
    {
        await _appointments.MarkNoShowAsync(_existing!.Id);
        Close(true);
    });

    /// <summary>Выполняет действие, а нарушение правил показывает прямо в окне.</summary>
    private async Task RunAsync(Func<Task> action)
    {
        Error = null;
        try
        {
            await action();
        }
        catch (SalonException ex)
        {
            Error = ex.Message;
        }
    }
}
