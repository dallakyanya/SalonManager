using Microsoft.EntityFrameworkCore;
using SalonManager.Data;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;

namespace SalonManager.Services;

public class AppointmentService : IAppointmentService
{
    private const int SlotStep = 15;      // шаг сетки в минутах
    private const int MaxSlots = 20;      // сколько окон показываем
    private const int SearchDays = 14;    // на сколько дней вперёд ищем

    private readonly IDbContextFactory<SalonDbContext> _db;
    private readonly TimeProvider _clock;

    /// <param name="db">Фабрика контекстов.</param>
    /// <param name="clock">Часы. В тестах подменяются, чтобы «сейчас» было всегда одинаковым.</param>
    public AppointmentService(IDbContextFactory<SalonDbContext> db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateTime Now => _clock.GetLocalNow().DateTime;

    public async Task<List<Appointment>> GetDayAsync(DateOnly date)
    {
        var from = date.ToDateTime(TimeOnly.MinValue);
        var to = from.AddDays(1);
        await using var db = await _db.CreateDbContextAsync();
        return await db.Appointments.AsNoTracking()
            .Include(a => a.Client).Include(a => a.Service).Include(a => a.Employee)
            .Where(a => a.StartTime >= from && a.StartTime < to && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<List<Slot>> FindFreeSlotsAsync(int serviceId, DateOnly from, int? masterId = null)
    {
        await using var db = await _db.CreateDbContextAsync();
        var service = await db.Services.AsNoTracking().SingleAsync(s => s.Id == serviceId);
        var masters = await db.Employees.AsNoTracking()
            .Where(e => e.IsActive && e.Services.Any(s => s.Id == serviceId) && (masterId == null || e.Id == masterId))
            .ToListAsync();
        var masterIds = masters.Select(m => m.Id).ToList();

        // смены и записи за весь период загружаем сразу, чтобы не ходить в базу за каждым днём
        var until = from.AddDays(SearchDays);
        var fromTime = from.ToDateTime(TimeOnly.MinValue);
        var untilTime = until.ToDateTime(TimeOnly.MinValue);
        var shifts = await db.WorkShifts.AsNoTracking()
            .Where(s => masterIds.Contains(s.EmployeeId) && s.Date >= from && s.Date < until).ToListAsync();
        var busy = (await Busy(db).AsNoTracking()
                .Where(a => masterIds.Contains(a.EmployeeId) && a.StartTime >= fromTime && a.StartTime < untilTime)
                .ToListAsync())
            .ToLookup(a => a.EmployeeId);

        var now = Now;
        var result = new List<Slot>();
        foreach (var day in shifts.GroupBy(s => s.Date).OrderBy(g => g.Key))
        {
            foreach (var shift in day)
            {
                var master = masters.Single(m => m.Id == shift.EmployeeId);
                var shiftEnd = shift.Date.ToDateTime(shift.EndTime);
                for (var start = shift.Date.ToDateTime(shift.StartTime);
                     start.AddMinutes(service.DurationMinutes) <= shiftEnd;
                     start = start.AddMinutes(SlotStep))
                {
                    var end = start.AddMinutes(service.DurationMinutes);
                    if (start > now && !busy[master.Id].Any(a => a.Overlaps(start, end)))
                        result.Add(new Slot(master, start, end));
                }
            }
            // дни идут по порядку, поэтому дальше можно не искать
            if (result.Count >= MaxSlots)
                break;
        }
        return result.OrderBy(s => s.Start).ThenBy(s => s.Master.FullName).Take(MaxSlots).ToList();
    }

    public async Task SaveAsync(Appointment appointment)
    {
        await using var db = await _db.CreateDbContextAsync();
        // транзакция, чтобы между проверкой и сохранением никто не занял это время
        await using var transaction = await db.Database.BeginTransactionAsync();

        var service = await db.Services.SingleAsync(s => s.Id == appointment.ServiceId);
        var master = await db.Employees.Include(e => e.Services).SingleAsync(e => e.Id == appointment.EmployeeId);
        var client = await db.Clients.SingleAsync(c => c.Id == appointment.ClientId);
        var target = appointment.Id == 0
            ? new Appointment()
            : await db.Appointments.SingleAsync(a => a.Id == appointment.Id);

        if (target.Status != AppointmentStatus.Scheduled)
            throw new SalonException("Изменить можно только запланированную запись");
        if (!master.IsActive || !master.CanPerform(service.Id))
            throw new SalonException($"{master.FullName} не выполняет услугу «{service.Name}»");
        if (target.StartTime != appointment.StartTime && appointment.StartTime < Now)
            throw new SalonException("Нельзя записать клиента на прошедшее время");

        var start = appointment.StartTime;
        var end = start.AddMinutes(service.DurationMinutes);
        var shift = await db.WorkShifts
            .SingleOrDefaultAsync(s => s.EmployeeId == master.Id && s.Date == DateOnly.FromDateTime(start));
        if (shift == null)
            throw new SalonException("В этот день мастер не работает");
        if (!shift.Contains(start, end))
            throw new SalonException($"Запись не помещается в смену мастера ({shift.StartTime:HH:mm}–{shift.EndTime:HH:mm})");
        if (await HasConflictAsync(db, master.Id, appointment.Id, start, end))
            throw new SalonException("У мастера на это время уже есть запись");

        var priceChanged = target.ServiceId != service.Id || target.ClientId != client.Id;
        target.ClientId = client.Id;
        target.EmployeeId = master.Id;
        target.ServiceId = service.Id;
        target.StartTime = start;
        target.EndTime = end;
        target.Comment = appointment.Comment;
        if (priceChanged)
            target.Price = PriceWithDiscount(service.Price, client.DiscountPercent);

        if (appointment.Id == 0)
            db.Appointments.Add(target);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        appointment.Id = target.Id;
    }

    public static decimal PriceWithDiscount(decimal price, decimal discountPercent) =>
        Math.Round(price * (100 - discountPercent) / 100, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Два интервала пересекаются, если начало каждого раньше конца другого.
    /// Записи впритык (одна закончилась в 11:00, другая началась в 11:00) не пересекаются.
    /// </summary>
    private static Task<bool> HasConflictAsync(SalonDbContext db, int masterId, int ignoreId, DateTime start, DateTime end) =>
        Busy(db).AnyAsync(a => a.EmployeeId == masterId && a.Id != ignoreId && a.StartTime < end && start < a.EndTime);

    /// <summary>Записи, которые занимают время мастера. Отменённые и неявки время освобождают.</summary>
    private static IQueryable<Appointment> Busy(SalonDbContext db) =>
        db.Appointments.Where(a => a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Completed);

    public Task CancelAsync(int appointmentId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new SalonException("Укажите причину отмены");
        return CloseAsync(appointmentId, AppointmentStatus.Cancelled, "Отмена: " + reason.Trim());
    }

    public Task MarkNoShowAsync(int appointmentId) => CloseAsync(appointmentId, AppointmentStatus.NoShow, null);

    private async Task CloseAsync(int appointmentId, AppointmentStatus status, string? note)
    {
        await using var db = await _db.CreateDbContextAsync();
        var appointment = await db.Appointments.SingleAsync(a => a.Id == appointmentId);
        if (appointment.Status != AppointmentStatus.Scheduled)
            throw new SalonException("Эта запись уже закрыта");
        if (status == AppointmentStatus.NoShow && appointment.StartTime > Now)
            throw new SalonException("Время записи ещё не наступило");

        appointment.Status = status;
        if (note != null)
            appointment.Comment = string.IsNullOrEmpty(appointment.Comment) ? note : appointment.Comment + "\n" + note;
        await db.SaveChangesAsync();
    }
}
