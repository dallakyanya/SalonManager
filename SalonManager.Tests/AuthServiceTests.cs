using Microsoft.EntityFrameworkCore;
using SalonManager.Models.Enums;
using SalonManager.Services;

namespace SalonManager.Tests;

public class AuthServiceTests
{
    [Theory]
    [InlineData("owner", "owner", EmployeeRole.Owner)]
    [InlineData("admin", "admin", EmployeeRole.Administrator)]
    [InlineData("Master", "master", EmployeeRole.Master)]
    public async Task SignIn_SeededEmployees_CanLogIn(string login, string password, EmployeeRole role)
    {
        using var mem = new MemoryDb();
        var auth = new AuthService(mem);

        Assert.True(await auth.SignInAsync(login, password));
        Assert.Equal(role, auth.CurrentEmployee!.Role);
    }

    [Fact]
    public async Task SignIn_WrongPassword_Fails()
    {
        using var mem = new MemoryDb();
        var auth = new AuthService(mem);

        Assert.False(await auth.SignInAsync("admin", "owner"));
        Assert.Null(auth.CurrentEmployee);
    }

    [Fact]
    public async Task SignIn_DeactivatedEmployee_Fails()
    {
        using var mem = new MemoryDb();
        await using (var db = mem.CreateDbContext())
        {
            await db.Employees.Where(e => e.Login == "master")
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.IsActive, false));
        }

        Assert.False(await new AuthService(mem).SignInAsync("master", "master"));
    }

    [Fact]
    public async Task SignOut_ClearsCurrentEmployee()
    {
        using var mem = new MemoryDb();
        var auth = new AuthService(mem);
        await auth.SignInAsync("owner", "owner");

        auth.SignOut();

        Assert.Null(auth.CurrentEmployee);
    }
}
