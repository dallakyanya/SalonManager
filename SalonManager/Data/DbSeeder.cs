using Microsoft.EntityFrameworkCore;
using SalonManager.Helpers;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;

namespace SalonManager.Data;

/// <summary>Создаёт базу и заполняет её начальными данными при первом запуске.</summary>
public static class DbSeeder
{
    public static void Seed(SalonDbContext db)
    {
        db.Database.Migrate();

        if (!db.Settings.Any())
        {
            db.Settings.AddRange(
                new Setting { Key = "SalonName", Value = "Салон красоты" },
                new Setting { Key = "OpenTime", Value = "09:00" },
                new Setting { Key = "CloseTime", Value = "21:00" });
        }

        if (db.Employees.Any())
        {
            db.SaveChanges();
            return;
        }

        var hair = new ServiceCategory { Name = "Парикмахерские услуги" };
        var nails = new ServiceCategory { Name = "Ногтевой сервис" };
        var face = new ServiceCategory { Name = "Косметология" };
        var brows = new ServiceCategory { Name = "Брови и ресницы" };

        Service S(ServiceCategory c, string name, int minutes, decimal price) =>
            new() { Category = c, Name = name, DurationMinutes = minutes, Price = price };

        var haircutW = S(hair, "Женская стрижка", 60, 1800);
        var haircutM = S(hair, "Мужская стрижка", 45, 1000);
        var coloring = S(hair, "Окрашивание в один тон", 120, 3500);
        var styling = S(hair, "Укладка", 45, 1200);
        var manicure = S(nails, "Маникюр с покрытием гель-лаком", 90, 2000);
        var pedicure = S(nails, "Педикюр", 75, 2200);
        var cleaning = S(face, "Чистка лица", 60, 2800);
        var peeling = S(face, "Пилинг", 45, 2300);
        var browShape = S(brows, "Коррекция и окрашивание бровей", 45, 900);
        var lashes = S(brows, "Ламинирование ресниц", 60, 2100);

        db.Employees.AddRange(
            new Employee
            {
                FullName = "Орлова Марина Викторовна", Phone = "+79130000001", Position = "Управляющий",
                Role = EmployeeRole.Owner, Login = "owner", PasswordHash = PasswordHasher.Hash("owner")
            },
            new Employee
            {
                FullName = "Белова Анна Сергеевна", Phone = "+79130000002", Position = "Администратор",
                Role = EmployeeRole.Administrator, Login = "admin", PasswordHash = PasswordHasher.Hash("admin")
            },
            new Employee
            {
                FullName = "Ким Елена Олеговна", Phone = "+79130000003", Position = "Мастер ногтевого сервиса",
                Role = EmployeeRole.Master, CommissionPercent = 40, Login = "master", PasswordHash = PasswordHasher.Hash("master"),
                Services = { manicure, pedicure, browShape }
            },
            new Employee
            {
                FullName = "Смирнова Ольга Игоревна", Phone = "+79130000004", Position = "Парикмахер-стилист",
                Role = EmployeeRole.Master, CommissionPercent = 45,
                Services = { haircutW, haircutM, coloring, styling }
            },
            new Employee
            {
                FullName = "Гусева Дарья Андреевна", Phone = "+79130000005", Position = "Косметолог",
                Role = EmployeeRole.Master, CommissionPercent = 40,
                Services = { cleaning, peeling, browShape, lashes }
            });

        db.Materials.AddRange(
            new Material { Name = "Гель-лак базовый", Unit = "шт", Quantity = 12, MinQuantity = 5 },
            new Material { Name = "Краска для волос", Unit = "шт", Quantity = 20, MinQuantity = 8 },
            new Material { Name = "Перчатки нитриловые", Unit = "уп", Quantity = 3, MinQuantity = 4 },
            new Material { Name = "Шампунь профессиональный", Unit = "л", Quantity = 6, MinQuantity = 2 });

        db.SaveChanges();
    }
}
