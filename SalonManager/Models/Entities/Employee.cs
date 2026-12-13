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
}
