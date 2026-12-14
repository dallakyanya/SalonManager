using SalonManager.Models.Enums;

namespace SalonManager.Models.Entities;

/// <summary>Запись клиента к мастеру на одну услугу.</summary>
public class Appointment
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;

    /// <summary>Итоговая цена (может отличаться от цены услуги из-за скидки).</summary>
    public decimal Price { get; set; }

    public string? Comment { get; set; }
    public Payment? Payment { get; set; }

    /// <summary>Пересекается ли запись с интервалом [start; end).</summary>
    public bool Overlaps(DateTime start, DateTime end) => StartTime < end && start < EndTime;
}
