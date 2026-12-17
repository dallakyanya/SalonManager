using Microsoft.EntityFrameworkCore;
using SalonManager.Data;
using SalonManager.Models.Enums;

namespace SalonManager.Tests;

public class DemoSeederTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 12, 0, 0);

    [Fact]
    public void Fill_CreatesPromisedAmountOfData_OnlyOnce()
    {
        using var mem = new MemoryDb();
        using var db = mem.CreateDbContext();

        Assert.True(DemoSeeder.Fill(db, Now));
        Assert.Equal(4, db.Employees.Count(e => e.Role == EmployeeRole.Master));
        Assert.Equal(20, db.Services.Count());
        Assert.Equal(50, db.Clients.Count());
        Assert.False(DemoSeeder.Fill(db, Now));
    }

    [Fact]
    public void Fill_AppointmentsFollowTheRules()
    {
        using var mem = new MemoryDb();
        using (var db = mem.CreateDbContext())
            DemoSeeder.Fill(db, Now);

        using var check = mem.CreateDbContext();
        var shifts = check.WorkShifts.ToList();
        var masters = check.Employees.Include(e => e.Services).ToDictionary(e => e.Id);
        var appointments = check.Appointments.AsNoTracking().ToList();

        Assert.NotEmpty(appointments);
        Assert.All(appointments, a =>
        {
            Assert.True(masters[a.EmployeeId].CanPerform(a.ServiceId));
            Assert.Contains(shifts, s => s.EmployeeId == a.EmployeeId && s.Contains(a.StartTime, a.EndTime));
            Assert.DoesNotContain(appointments, b => b.Id != a.Id && b.EmployeeId == a.EmployeeId && b.Overlaps(a.StartTime, a.EndTime));
        });
    }
}
