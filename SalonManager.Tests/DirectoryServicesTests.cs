using Microsoft.EntityFrameworkCore;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;
using SalonManager.Services;

namespace SalonManager.Tests;

/// <summary>Клиенты, услуги и сотрудники.</summary>
public class DirectoryServicesTests
{
    [Fact]
    public async Task Client_SamePhoneInOtherFormat_IsRejected()
    {
        using var mem = new MemoryDb();
        var clients = new ClientService(mem);
        await clients.SaveAsync(new Client { FullName = "Анна", Phone = "+7 913 555-00-11" });

        await Assert.ThrowsAsync<SalonException>(() =>
            clients.SaveAsync(new Client { FullName = "Мария", Phone = "8 913 5550011" }));
    }

    [Theory]
    [InlineData("анн")]
    [InlineData("555-00")]
    [InlineData("8 913 555 00 11")]
    public async Task Client_Search_ByNameOrPhone(string text)
    {
        using var mem = new MemoryDb();
        var clients = new ClientService(mem);
        await clients.SaveAsync(new Client { FullName = "Анна Лебедева", Phone = "9135550011" });
        await clients.SaveAsync(new Client { FullName = "Мария Зуева", Phone = "9237770022" });

        Assert.Equal("Анна Лебедева", Assert.Single(await clients.SearchAsync(text)).FullName);
    }

    [Fact]
    public async Task Catalog_NewCategory_IsCreatedOnce()
    {
        using var mem = new MemoryDb();
        var catalog = new CatalogService(mem);
        await catalog.SaveAsync(new Service { Name = "Массаж лица", DurationMinutes = 30, Price = 1500 }, "Массаж");
        await catalog.SaveAsync(new Service { Name = "Массаж спины", DurationMinutes = 45, Price = 2500 }, " Массаж ");

        Assert.Single(await catalog.GetCategoriesAsync(), c => c.Name == "Массаж");
    }

    [Fact]
    public async Task Catalog_DurationNotMultipleOf15_IsRejected()
    {
        using var mem = new MemoryDb();
        await Assert.ThrowsAsync<SalonException>(() => new CatalogService(mem).SaveAsync(
            new Service { Name = "Тест", DurationMinutes = 50, Price = 100 }, "Массаж"));
    }

    [Fact]
    public async Task Catalog_Remove_UsedServiceIsOnlyDisabled()
    {
        using var mem = new MemoryDb();
        int usedId, freeId;
        using (var db = mem.CreateDbContext())
        {
            var master = db.Employees.Include(e => e.Services).First(e => e.Role == EmployeeRole.Master);
            usedId = master.Services[0].Id;
            freeId = master.Services[1].Id;
            db.Appointments.Add(new Appointment
            {
                Client = new Client { FullName = "Анна", Phone = "+79135550011" }, EmployeeId = master.Id, ServiceId = usedId,
                StartTime = new DateTime(2026, 12, 1, 10, 0, 0), EndTime = new DateTime(2026, 12, 1, 11, 0, 0)
            });
            db.SaveChanges();
        }
        var catalog = new CatalogService(mem);

        Assert.False(await catalog.RemoveAsync(usedId));
        Assert.True(await catalog.RemoveAsync(freeId));

        var left = await catalog.GetServicesAsync();
        Assert.False(left.Single(s => s.Id == usedId).IsActive);
        Assert.DoesNotContain(left, s => s.Id == freeId);
    }

    [Fact]
    public async Task Employee_NewMaster_GetsServicesAndCanLogIn()
    {
        using var mem = new MemoryDb();
        var service = (await new CatalogService(mem).GetServicesAsync())[0];
        var employees = new EmployeeService(mem);

        await employees.SaveAsync(new Employee { FullName = "Новый мастер", Role = EmployeeRole.Master, Login = "new", Phone = "+79130001122" },
            new[] { service.Id }, "pass1");

        Assert.True((await employees.GetMastersAsync()).Single(m => m.Login == "new").CanPerform(service.Id));
        Assert.True(await new AuthService(mem).SignInAsync("new", "pass1"));
    }

    [Fact]
    public async Task Employee_LastOwner_CannotBeDisabled()
    {
        using var mem = new MemoryDb();
        var employees = new EmployeeService(mem);
        var owner = (await employees.GetAllAsync()).Single(e => e.Role == EmployeeRole.Owner);
        owner.IsActive = false;

        await Assert.ThrowsAsync<SalonException>(() => employees.SaveAsync(owner, Array.Empty<int>(), null));
    }
}
