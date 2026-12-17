using Microsoft.EntityFrameworkCore;
using SalonManager.Models.Entities;
using SalonManager.Models.Enums;
using SalonManager.Services;

namespace SalonManager.Data;

/// <summary>
/// Тестовые данные для показа программы, включаются ключом запуска --demo:
/// 4 мастера, 20 услуг, 50 клиентов, смены и записи на прошлую и две следующие недели.
/// </summary>
public static class DemoSeeder
{
    private static readonly string[] Surnames =
        { "Лебедева", "Козлова", "Новикова", "Морозова", "Павлова", "Семёнова", "Голубева", "Виноградова", "Богданова", "Фёдорова" };
    private static readonly string[] Names = { "Анна", "Мария", "Ольга", "Екатерина", "Наталья" };

    /// <returns>false, если в базе уже есть клиенты и заполнять её нельзя.</returns>
    public static bool Fill(SalonDbContext db, DateTime now)
    {
        if (db.Clients.Any())
            return false;

        var random = new Random(15); // постоянное зерно, чтобы данные были одинаковыми при каждом заполнении
        AddServicesAndMaster(db);
        var clients = AddClients(db, random, now);
        db.SaveChanges();

        var masters = db.Employees.Include(e => e.Services).Where(e => e.Role == EmployeeRole.Master && e.IsActive).ToList();
        var today = DateOnly.FromDateTime(now);
        for (var i = 0; i < masters.Count; i++)
        {
            for (var day = today.AddDays(-7); day <= today.AddDays(14); day = day.AddDays(1))
            {
                // у каждого мастера свои два выходных подряд
                if (((int)day.DayOfWeek + i * 2) % 7 < 2)
                    continue;
                var shift = new WorkShift
                {
                    EmployeeId = masters[i].Id, Date = day,
                    StartTime = new TimeOnly(i % 2 == 0 ? 9 : 11, 0), EndTime = new TimeOnly(i % 2 == 0 ? 18 : 20, 0)
                };
                db.WorkShifts.Add(shift);
                AddAppointments(db, random, masters[i], shift, clients, now);
            }
        }
        db.SaveChanges();
        return true;
    }

    private static void AddServicesAndMaster(SalonDbContext db)
    {
        var categories = db.ServiceCategories.ToDictionary(c => c.Name);
        Service Add(string category, string name, int minutes, decimal price)
        {
            var service = new Service { Category = categories[category], Name = name, DurationMinutes = minutes, Price = price };
            db.Services.Add(service);
            return service;
        }

        const string hair = "Парикмахерские услуги", nails = "Ногтевой сервис", face = "Косметология", brows = "Брови и ресницы";
        var hairServices = new[]
        {
            Add(hair, "Детская стрижка", 30, 800), Add(hair, "Мелирование", 150, 4500),
            Add(hair, "Вечерняя причёска", 90, 3000), Add(hair, "Уход для волос", 45, 1700)
        };
        Add(nails, "Маникюр без покрытия", 45, 1200);
        Add(nails, "Снятие гель-лака", 15, 400);
        Add(face, "Уходовая маска", 30, 1300);
        Add(face, "Массаж лица", 30, 1500);
        Add(brows, "Окрашивание ресниц", 30, 700);
        Add(brows, "Долговременная укладка бровей", 60, 1900);

        db.Employees.Add(new Employee
        {
            FullName = "Соколов Артём Дмитриевич", Phone = "+79130000006", Position = "Парикмахер", Role = EmployeeRole.Master,
            CommissionPercent = 40, Services = hairServices.ToList()
        });
        db.SaveChanges();

        // новые услуги распределяем между мастерами, которые уже работают в этой категории
        var masters = db.Employees.Include(e => e.Services).Where(e => e.Role == EmployeeRole.Master).ToList();
        foreach (var service in db.Services.Include(s => s.Masters).Where(s => !s.Masters.Any()).ToList())
            masters.First(m => m.Services.Any(s => s.CategoryId == service.CategoryId)).Services.Add(service);
        var barber = masters.Single(m => m.Position == "Парикмахер");
        barber.Services.AddRange(db.Services.Where(s => s.Name == "Мужская стрижка" || s.Name == "Женская стрижка"));
    }

    private static List<Client> AddClients(SalonDbContext db, Random random, DateTime now)
    {
        var clients = Enumerable.Range(0, 50).Select(i => new Client
        {
            FullName = $"{Surnames[i / 5]} {Names[i % 5]}",
            Phone = $"+7923{1000000 + i * 13577}",
            BirthDate = new DateTime(random.Next(1965, 2006), random.Next(1, 13), random.Next(1, 28)),
            DiscountPercent = i % 10 == 0 ? 10 : i % 7 == 0 ? 5 : 0,
            Notes = i % 12 == 3 ? "Аллергия на аммиак" : null,
            CreatedAt = now.Date.AddDays(-random.Next(10, 400))
        }).ToList();
        db.Clients.AddRange(clients);
        return clients;
    }

    private static void AddAppointments(SalonDbContext db, Random random, Employee master, WorkShift shift, List<Client> clients, DateTime now)
    {
        var time = shift.Date.ToDateTime(shift.StartTime).AddMinutes(15 * random.Next(0, 5));
        while (true)
        {
            var service = master.Services[random.Next(master.Services.Count)];
            var end = time.AddMinutes(service.DurationMinutes);
            if (!shift.Contains(time, end))
                return;

            var client = clients[random.Next(clients.Count)];
            var appointment = new Appointment
            {
                Client = client, EmployeeId = master.Id, ServiceId = service.Id, StartTime = time, EndTime = end,
                Price = AppointmentService.PriceWithDiscount(service.Price, client.DiscountPercent)
            };
            if (end < now)
                Finish(appointment, service, random);
            db.Appointments.Add(appointment);

            // перерывы между записями, чтобы в журнале оставались свободные окна
            time = end.AddMinutes(15 * random.Next(0, 9));
        }
    }

    private static void Finish(Appointment appointment, Service service, Random random)
    {
        if (random.Next(12) == 0)
        {
            appointment.Status = AppointmentStatus.NoShow;
            return;
        }
        appointment.Status = AppointmentStatus.Completed;
        appointment.Payment = new Payment
        {
            Amount = appointment.Price,
            DiscountAmount = service.Price - appointment.Price,
            Method = (PaymentMethod)random.Next(3),
            PaidAt = appointment.EndTime
        };
    }
}
