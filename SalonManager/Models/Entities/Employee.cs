using SalonManager.Models.Enums;

namespace SalonManager.Models.Entities;

/// <summary>Сотрудник салона. Если заполнен логин, сотрудник может входить в программу.</summary>
public class Employee
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Position { get; set; } = "";
    public decimal CommissionPercent { get; set; }
    public EmployeeRole Role { get; set; }
    public string? Login { get; set; }
    public string? PasswordHash { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Услуги, которые выполняет мастер.</summary>
    public List<Service> Services { get; set; } = new();
    public List<WorkShift> Shifts { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();

    public bool CanPerform(int serviceId) => Services.Any(s => s.Id == serviceId);
}
