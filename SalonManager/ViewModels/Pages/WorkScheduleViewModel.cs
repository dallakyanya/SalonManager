using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;
using SalonManager.Services;

namespace SalonManager.ViewModels.Pages;

/// <summary>Ячейка графика: мастер и день.</summary>
public partial class ShiftCell : ObservableObject
{
    public required Employee Master { get; init; }
    public required DateOnly Date { get; init; }
    public WorkShift? Shift { get; init; }

    public string Text => Shift == null ? "выходной" : $"{Shift.StartTime:HH:mm} – {Shift.EndTime:HH:mm}";
    public bool IsWorking => Shift != null;

    [ObservableProperty]
    private bool _isSelected;
}

public record ScheduleRow(Employee Master, IReadOnlyList<ShiftCell> Days);

public record DayHeader(string Name, string Date, bool IsToday);

/// <summary>График работы мастеров по неделям.</summary>
public partial class WorkScheduleViewModel : ViewModelBase
{
    private readonly IScheduleService _schedule;
    private readonly IEmployeeService _employees;
    private readonly IDialogService _dialogs;
    private readonly Employee? _current;

    /// <summary>Мастер видит только свой график и не может его менять.</summary>
    public bool CanEdit { get; }

    public ObservableCollection<DayHeader> Days { get; } = new();
    public ObservableCollection<ScheduleRow> Rows { get; } = new();
    public ObservableCollection<TimeOnly> Times { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WeekText))]
    private DateOnly _monday = MondayOf(DateOnly.FromDateTime(DateTime.Today));

    public string WeekText => $"{Monday:d MMMM} – {Monday.AddDays(6):d MMMM yyyy}";

    // правка выбранной ячейки
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection), nameof(SelectedText))]
    private ShiftCell? _selected;

    [ObservableProperty]
    private TimeOnly _start;

    [ObservableProperty]
    private TimeOnly _end;

    public bool HasSelection => Selected != null;
    public string SelectedText => Selected == null ? "" : $"{Selected.Master.FullName}, {Selected.Date:dddd d MMMM}";

    public WorkScheduleViewModel(IScheduleService schedule, IEmployeeService employees, IDialogService dialogs, IAuthService auth)
    {
        _schedule = schedule;
        _employees = employees;
        _dialogs = dialogs;
        _current = auth.CurrentEmployee;
        CanEdit = _current?.Role != EmployeeRole.Master;
        Title = "График работы";
    }

    public override async Task InitializeAsync(object? param)
    {
        var hours = await _schedule.GetSalonHoursAsync();
        for (var t = hours.Open.ToTimeSpan(); t <= hours.Close.ToTimeSpan(); t += TimeSpan.FromMinutes(30))
            Times.Add(TimeOnly.FromTimeSpan(t));
        await ReloadAsync();
    }

    public static DateOnly MondayOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private async Task ReloadAsync()
    {
        var masters = await _employees.GetMastersAsync();
        if (!CanEdit)
            masters = masters.Where(m => m.Id == _current?.Id).ToList();
        var shifts = await _schedule.GetShiftsAsync(Monday, Monday.AddDays(6));

        Selected = null;
        Days.Clear();
        Rows.Clear();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var week = Enumerable.Range(0, 7).Select(Monday.AddDays).ToList();
        foreach (var day in week)
            Days.Add(new DayHeader(day.ToString("ddd"), day.ToString("dd.MM"), day == today));
        foreach (var master in masters)
            Rows.Add(new ScheduleRow(master, week.Select(day => new ShiftCell
            {
                Master = master,
                Date = day,
                Shift = shifts.FirstOrDefault(s => s.EmployeeId == master.Id && s.Date == day)
            }).ToList()));
    }

    [RelayCommand]
    private Task MoveWeekAsync(string weeks)
    {
        Monday = Monday.AddDays(7 * int.Parse(weeks));
        return ReloadAsync();
    }

    [RelayCommand]
    private void Select(ShiftCell cell)
    {
        if (!CanEdit)
            return;
        foreach (var other in Rows.SelectMany(r => r.Days))
            other.IsSelected = other == cell;
        Selected = cell;
        Start = cell.Shift?.StartTime ?? new TimeOnly(10, 0);
        End = cell.Shift?.EndTime ?? new TimeOnly(19, 0);
    }

    [RelayCommand]
    private Task SaveShiftAsync() =>
        RunAsync(() => _schedule.SaveShiftAsync(Selected!.Master.Id, Selected.Date, Start, End));

    [RelayCommand]
    private Task DayOffAsync() =>
        RunAsync(() => _schedule.DeleteShiftAsync(Selected!.Master.Id, Selected.Date));

    [RelayCommand]
    private async Task CopyWeekAsync()
    {
        var added = await _schedule.CopyPreviousWeekAsync(Monday);
        await ReloadAsync();
        _dialogs.ShowMessage(added == 0
            ? "Копировать нечего: на прошлой неделе нет смен или эта неделя уже заполнена."
            : $"Добавлено смен: {added}");
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            await ReloadAsync();
        }
        catch (SalonException ex)
        {
            _dialogs.ShowError(ex.Message);
        }
    }
}
