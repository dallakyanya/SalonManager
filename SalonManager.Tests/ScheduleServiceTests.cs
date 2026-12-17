using SalonManager.Models.Entities;
using SalonManager.Services;

namespace SalonManager.Tests;

public class ScheduleServiceTests
{
    private static readonly DateOnly Monday = new(2026, 12, 7);

    private static int MasterId(MemoryDb mem)
    {
        using var db = mem.CreateDbContext();
        return db.Employees.Single(e => e.Login == "master").Id;
    }

    [Fact]
    public async Task CopyWeek_DoesNotOverwriteExistingShifts()
    {
        using var mem = new MemoryDb();
        var id = MasterId(mem);
        var schedule = new ScheduleService(mem);
        await schedule.SaveShiftAsync(id, Monday, new(10, 0), new(19, 0));
        await schedule.SaveShiftAsync(id, Monday.AddDays(1), new(10, 0), new(19, 0));
        await schedule.SaveShiftAsync(id, Monday.AddDays(7), new(12, 0), new(15, 0));

        var added = await schedule.CopyPreviousWeekAsync(Monday.AddDays(7));

        Assert.Equal(1, added);
        var next = await schedule.GetShiftsAsync(Monday.AddDays(7), Monday.AddDays(13));
        Assert.Equal(new TimeOnly(12, 0), next.Single(s => s.Date == Monday.AddDays(7)).StartTime);
    }

    [Fact]
    public async Task SaveShift_OutsideSalonHours_IsRejected()
    {
        using var mem = new MemoryDb();
        await Assert.ThrowsAsync<SalonException>(() =>
            new ScheduleService(mem).SaveShiftAsync(MasterId(mem), Monday, new(8, 0), new(19, 0)));
    }

    [Fact]
    public async Task DeleteShift_WithAppointments_IsRejected()
    {
        using var mem = new MemoryDb();
        var id = MasterId(mem);
        var schedule = new ScheduleService(mem);
        await schedule.SaveShiftAsync(id, Monday, new(10, 0), new(19, 0));
        using (var db = mem.CreateDbContext())
        {
            db.Appointments.Add(new Appointment
            {
                Client = new Client { FullName = "Анна", Phone = "+79135550011" }, EmployeeId = id, ServiceId = db.Services.First().Id,
                StartTime = Monday.ToDateTime(new(12, 0)), EndTime = Monday.ToDateTime(new(13, 0))
            });
            db.SaveChanges();
        }

        await Assert.ThrowsAsync<SalonException>(() => schedule.DeleteShiftAsync(id, Monday));
        await Assert.ThrowsAsync<SalonException>(() => schedule.SaveShiftAsync(id, Monday, new(13, 0), new(19, 0)));
    }
}
