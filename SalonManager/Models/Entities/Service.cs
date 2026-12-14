namespace SalonManager.Models.Entities;

public class Service
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public ServiceCategory Category { get; set; } = null!;
    public string Name { get; set; } = "";

    /// <summary>Длительность в минутах, кратна 15.</summary>
    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;

    public List<Employee> Masters { get; set; } = new();
}
