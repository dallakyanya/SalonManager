using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SalonManager.Data;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;

namespace SalonManager.Services;

public class ScheduleService : IScheduleService
{
    private readonly IDbContextFactory<SalonDbContext> _db;

    public ScheduleService(IDbContextFactory<SalonDbContext> db) => _db = db;

    public async Task<SalonHours> GetSalonHoursAsync()
    {
        await using var db = await _db.CreateDbContextAsync();
        var settings = await db.Settings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        return new SalonHours(Parse("OpenTime", new TimeOnly(9, 0)), Parse("CloseTime", new TimeOnly(21, 0)));

        TimeOnly Parse(string key, TimeOnly byDefault) =>
            settings.TryGetValue(key, out var text) &&
            TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
                ? time : byDefault;
    }

    public async Task<List<WorkShift>> GetShiftsAsync(DateOnly from, DateOnly to)
    {
        await using var db = await _db.CreateDbContextAsync();
        return await db.WorkShifts.AsNoTracking().Where(s => s.Date >= from && s.Date <= to).ToListAsync();
    }

    public async Task SaveShiftAsync(int employeeId, DateOnly date, TimeOnly start, TimeOnly end)
    {
        var hours = await GetSalonHoursAsync();
        if (end <= start)
            throw new SalonException("Конец смены должен быть позже начала");
        if (start < hours.Open || end > hours.Close)
            throw new SalonException($"Салон работает с {hours.Open:HH:mm} до {hours.Close:HH:mm}");

        await using var db = await _db.CreateDbContextAsync();
        var shift = await db.WorkShifts.SingleOrDefaultAsync(s => s.EmployeeId == employeeId && s.Date == date)
                    ?? db.WorkShifts.Add(new WorkShift { EmployeeId = employeeId, Date = date }).Entity;
        (shift.StartTime, shift.EndTime) = (start, end);

        if ((await PlannedAsync(db, employeeId, date)).Any(a => !shift.Contains(a.StartTime, a.EndTime)))
            throw new SalonException("На это время уже записаны клиенты, сначала перенесите записи");

        await db.SaveChangesAsync();
    }

    public async Task DeleteShiftAsync(int employeeId, DateOnly date)
    {
        await using var db = await _db.CreateDbContextAsync();
        if ((await PlannedAsync(db, employeeId, date)).Count > 0)
            throw new SalonException("В этот день к мастеру записаны клиенты, сделать его выходным нельзя");
        await db.WorkShifts.Where(s => s.EmployeeId == employeeId && s.Date == date).ExecuteDeleteAsync();
    }

    public async Task<int> CopyPreviousWeekAsync(DateOnly monday)
    {
        await using var db = await _db.CreateDbContextAsync();
        var previous = await db.WorkShifts.AsNoTracking()
            .Where(s => s.Date >= monday.AddDays(-7) && s.Date < monday && s.Employee.IsActive).ToListAsync();
        var current = await db.WorkShifts.AsNoTracking()
            .Where(s => s.Date >= monday && s.Date < monday.AddDays(7)).ToListAsync();

        var added = previous
            .Where(p => !current.Any(c => c.EmployeeId == p.EmployeeId && c.Date == p.Date.AddDays(7)))
            .Select(p => new WorkShift
            {
                EmployeeId = p.EmployeeId, Date = p.Date.AddDays(7), StartTime = p.StartTime, EndTime = p.EndTime
            }).ToList();
        db.WorkShifts.AddRange(added);
        await db.SaveChangesAsync();
        return added.Count;
    }

    private static Task<List<Appointment>> PlannedAsync(SalonDbContext db, int employeeId, DateOnly date)
    {
        var from = date.ToDateTime(TimeOnly.MinValue);
        var to = from.AddDays(1);
        return db.Appointments.AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.Status == AppointmentStatus.Scheduled &&
                        a.StartTime >= from && a.StartTime < to)
            .ToListAsync();
    }
}
