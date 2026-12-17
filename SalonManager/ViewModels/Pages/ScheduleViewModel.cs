using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;
using SalonManager.Services;
using SalonManager.ViewModels.Dialogs;

namespace SalonManager.ViewModels.Pages;

/// <summary>Запись в журнале: прямоугольник, высота которого зависит от длительности.</summary>
public record AppointmentBlock(Appointment Appointment, double Top, double Height)
{
    public string TimeText => $"{Appointment.StartTime:HH:mm} – {Appointment.EndTime:HH:mm}";
}

/// <summary>Клетка сетки на 15 минут. По нажатию создаётся новая запись.</summary>
public record GridCell(Employee Master, DateTime Start, bool IsWorking, bool IsHourStart);

/// <summary>Колонка одного мастера.</summary>
public record MasterColumn(Employee Master, string ShiftText,
    IReadOnlyList<GridCell> Cells, IReadOnlyList<AppointmentBlock> Blocks);

/// <summary>Журнал записи на день.</summary>
public partial class ScheduleViewModel : ViewModelBase
{
    /// <summary>Высота клетки в 15 минут, такая же указана в разметке.</summary>
    private const double CellHeight = 22;

    private readonly IAppointmentService _appointments;
    private readonly IScheduleService _schedule;
    private readonly IEmployeeService _employees;
    private readonly IDialogService _dialogs;
    private readonly Employee? _current;

    public ObservableCollection<string> Hours { get; } = new();
    public ObservableCollection<MasterColumn> Columns { get; } = new();

    /// <summary>Мастер видит только свои записи и не может их менять.</summary>
    public bool CanEdit { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateText))]
    private DateTime _selectedDate = DateTime.Today;

    [ObservableProperty]
    private string _summary = "";

    public string DateText => SelectedDate.ToString("dddd, d MMMM");

    public ScheduleViewModel(IAppointmentService appointments, IScheduleService schedule, IEmployeeService employees,
        IDialogService dialogs, IAuthService auth)
    {
        _appointments = appointments;
        _schedule = schedule;
        _employees = employees;
        _dialogs = dialogs;
        _current = auth.CurrentEmployee;
        CanEdit = _current?.Role != EmployeeRole.Master;
        Title = "Журнал записи";
    }

    public override Task InitializeAsync(object? param) => LoadDayAsync();

    async partial void OnSelectedDateChanged(DateTime value) => await LoadDayAsync();

    private async Task LoadDayAsync()
    {
        var day = DateOnly.FromDateTime(SelectedDate);
        var hours = await _schedule.GetSalonHoursAsync();
        var shifts = await _schedule.GetShiftsAsync(day, day);
        var appointments = await _appointments.GetDayAsync(day);
        var masters = await _employees.GetMastersAsync();
        if (!CanEdit)
            masters = masters.Where(m => m.Id == _current?.Id).ToList();

        var open = day.ToDateTime(hours.Open);
        var cellCount = (int)((hours.Close - hours.Open).TotalMinutes / 15);

        Hours.Clear();
        for (var i = 0; i < cellCount; i += 4)
            Hours.Add(open.AddMinutes(i * 15).ToString("HH:mm"));

        Columns.Clear();
        foreach (var master in masters)
        {
            var shift = shifts.FirstOrDefault(s => s.EmployeeId == master.Id);
            var cells = Enumerable.Range(0, cellCount).Select(i =>
            {
                var start = open.AddMinutes(i * 15);
                return new GridCell(master, start, shift?.Contains(start, start.AddMinutes(15)) == true, i % 4 == 0);
            }).ToList();
            var blocks = appointments.Where(a => a.EmployeeId == master.Id)
                .Select(a => new AppointmentBlock(a, ToPixels(a.StartTime - open), ToPixels(a.EndTime - a.StartTime) - 2))
                .ToList();
            var shiftText = shift == null ? "выходной" : $"{shift.StartTime:HH:mm} – {shift.EndTime:HH:mm}";
            Columns.Add(new MasterColumn(master, shiftText, cells, blocks));
        }
        Summary = $"Записей: {Columns.Sum(c => c.Blocks.Count)}";
    }

    private static double ToPixels(TimeSpan time) => time.TotalMinutes / 15 * CellHeight;

    [RelayCommand]
    private void MoveDay(string days) => SelectedDate = SelectedDate.AddDays(int.Parse(days));

    [RelayCommand]
    private void Today() => SelectedDate = DateTime.Today;

    [RelayCommand]
    private Task NewAppointmentAsync() => OpenCardAsync(new AppointmentRequest(Day: SelectedDate));

    [RelayCommand]
    private Task CellClickAsync(GridCell cell) =>
        CanEdit && cell.IsWorking
            ? OpenCardAsync(new AppointmentRequest(null, cell.Master, cell.Start))
            : Task.CompletedTask;

    [RelayCommand]
    private Task OpenAppointmentAsync(AppointmentBlock block) =>
        CanEdit ? OpenCardAsync(new AppointmentRequest(block.Appointment)) : Task.CompletedTask;

    private async Task OpenCardAsync(AppointmentRequest request)
    {
        if (await _dialogs.ShowDialogAsync<AppointmentEditViewModel>(request))
            await LoadDayAsync();
    }
}
