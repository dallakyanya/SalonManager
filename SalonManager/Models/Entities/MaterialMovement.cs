using SalonManager.Models.Enums;

namespace SalonManager.Models.Entities;

/// <summary>Приход или списание материала.</summary>
public class MaterialMovement
{
    public int Id { get; set; }
    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public MovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public DateTime Date { get; set; }
    public string? Comment { get; set; }
}
