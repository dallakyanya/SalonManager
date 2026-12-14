namespace SalonManager.Models.Entities;

/// <summary>Расходный материал: краска, гель-лак, перчатки…</summary>
public class Material
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>Единица измерения: шт, мл, г, уп.</summary>
    public string Unit { get; set; } = "";

    public decimal Quantity { get; set; }
    public decimal MinQuantity { get; set; }

    public List<MaterialMovement> Movements { get; set; } = new();

    public bool IsLow() => Quantity < MinQuantity;
}
