using Microsoft.EntityFrameworkCore;
using SalonManager.Data;

namespace SalonManager.Tests;

public class DbSeederTests
{
    [Fact]
    public void Seed_EveryMasterHasServices()
    {
        using var mem = new MemoryDb();
        using var db = mem.CreateDbContext();

        var masters = db.Employees.Include(e => e.Services)
            .Where(e => e.Role == Models.Enums.EmployeeRole.Master).ToList();

        Assert.Equal(3, masters.Count);
        Assert.All(masters, m => Assert.NotEmpty(m.Services));
    }

    [Fact]
    public void Seed_ServiceDurationsAreMultipleOf15()
    {
        using var mem = new MemoryDb();
        using var db = mem.CreateDbContext();

        Assert.All(db.Services, s => Assert.Equal(0, s.DurationMinutes % 15));
    }

    [Fact]
    public void Seed_SecondRun_DoesNotDuplicate()
    {
        using var mem = new MemoryDb();
        using var db = mem.CreateDbContext();
        DbSeeder.Seed(db);

        Assert.Equal(5, db.Employees.Count());
        Assert.Equal(3, db.Settings.Count());
    }
}
