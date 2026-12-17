using Microsoft.EntityFrameworkCore;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;
using SalonManager.Services;

namespace SalonManager.Tests;

/// <summary>Часы, которые всегда показывают одно и то же время.</summary>
public class FixedClock : TimeProvider
{
    private readonly DateTime _now;
    public FixedClock(DateTime now) => _now = now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(_now, TimeSpan.Zero);
}

public class AppointmentServiceTests : IDisposable
{
    // «сейчас» понедельник 7 декабря 2026, 08:00; мастер работает в этот день с 10:00 до 14:00
    private static readonly DateTime Monday = new(2026, 12, 7);
    private static readonly DateOnly Day = new(2026, 12, 7);

    private readonly MemoryDb _mem = new();
    private readonly AppointmentService _service;
    private readonly Employee _master;
    private readonly Service _manicure; // 90 минут
    private readonly int _clientId;

    public AppointmentServiceTests()
    {
        _service = new AppointmentService(_mem, new FixedClock(Monday.AddHours(8)));
        using var db = _mem.CreateDbContext();
        _master = db.Employees.Include(e => e.Services).Single(e => e.Login == "master");
        _manicure = _master.Services.Single(s => s.DurationMinutes == 90);
        db.WorkShifts.Add(new WorkShift { EmployeeId = _master.Id, Date = Day, StartTime = new(10, 0), EndTime = new(14, 0) });
        var client = new Client { FullName = "Анна", Phone = "+79135550011", DiscountPercent = 10 };
        db.Clients.Add(client);
        db.SaveChanges();
        _clientId = client.Id;
    }

    public void Dispose() => _mem.Dispose();

    private Appointment At(int hour, int minute = 0) => new()
    {
        ClientId = _clientId, EmployeeId = _master.Id, ServiceId = _manicure.Id,
        StartTime = Monday.AddHours(hour).AddMinutes(minute)
    };

    [Fact]
    public async Task Save_CalculatesEndTimeAndDiscount()
    {
        await _service.SaveAsync(At(10));

        var saved = Assert.Single(await _service.GetDayAsync(Day));
        Assert.Equal(Monday.AddHours(11.5), saved.EndTime);
        Assert.Equal(_manicure.Price * 0.9m, saved.Price);
    }

    [Theory]
    [InlineData(10, 0)]   // то же время
    [InlineData(11, 0)]   // начинается до конца первой записи
    [InlineData(11, 15)]
    public async Task Save_Overlapping_IsRejected(int hour, int minute)
    {
        await _service.SaveAsync(At(10));
        await Assert.ThrowsAsync<SalonException>(() => _service.SaveAsync(At(hour, minute)));
    }

    [Fact]
    public async Task Save_RightAfterPrevious_IsAllowed()
    {
        await _service.SaveAsync(At(10));
        await _service.SaveAsync(At(11, 30));
        Assert.Equal(2, (await _service.GetDayAsync(Day)).Count);
    }

    [Theory]
    [InlineData(9, 45)]   // раньше начала смены
    [InlineData(13, 0)]   // не успеет закончиться до 14:00
    public async Task Save_OutsideShift_IsRejected(int hour, int minute) =>
        await Assert.ThrowsAsync<SalonException>(() => _service.SaveAsync(At(hour, minute)));

    [Fact]
    public async Task Save_InThePast_IsRejected()
    {
        var late = new AppointmentService(_mem, new FixedClock(Monday.AddHours(12)));
        await Assert.ThrowsAsync<SalonException>(() => late.SaveAsync(At(10)));
    }

    [Fact]
    public async Task Save_MasterDoesNotPerformService_IsRejected()
    {
        var appointment = At(10);
        using (var db = _mem.CreateDbContext())
            appointment.ServiceId = db.Services.Single(s => s.Name == "Женская стрижка").Id;
        await Assert.ThrowsAsync<SalonException>(() => _service.SaveAsync(appointment));
    }

    [Fact]
    public async Task Move_ToOverlapWithItself_IsAllowed()
    {
        var appointment = At(10);
        await _service.SaveAsync(appointment);
        appointment.StartTime = Monday.AddHours(10.5); // пересекается только со своим старым временем

        await _service.SaveAsync(appointment);

        Assert.Equal(Monday.AddHours(10.5), Assert.Single(await _service.GetDayAsync(Day)).StartTime);
    }

    [Fact]
    public async Task Cancel_FreesTime()
    {
        var first = At(10);
        await _service.SaveAsync(first);
        await _service.CancelAsync(first.Id, "клиент заболел");

        await _service.SaveAsync(At(10));
        Assert.Single(await _service.GetDayAsync(Day));
    }

    [Fact]
    public async Task Cancel_WithoutReason_IsRejected()
    {
        var first = At(10);
        await _service.SaveAsync(first);
        await Assert.ThrowsAsync<SalonException>(() => _service.CancelAsync(first.Id, " "));
    }

    [Fact]
    public async Task FreeSlots_SkipBusyTime()
    {
        await _service.SaveAsync(At(11)); // занято 11:00–12:30

        var slots = await _service.FindFreeSlotsAsync(_manicure.Id, Day);

        // до записи услуга на 90 минут не помещается, после неё есть только 12:30
        Assert.Equal(new[] { Monday.AddHours(12.5) }, slots.Select(s => s.Start));
    }

    [Fact]
    public async Task FreeSlots_EmptyDay_GoEvery15Minutes()
    {
        var slots = await _service.FindFreeSlotsAsync(_manicure.Id, Day);

        Assert.Equal(11, slots.Count); // от 10:00 до 12:30
        Assert.Equal(Monday.AddHours(10), slots[0].Start);
        Assert.Equal(Monday.AddHours(12.5), slots[^1].Start);
    }
}
