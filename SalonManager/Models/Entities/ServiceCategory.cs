namespace SalonManager.Models.Entities;

/// <summary>Категория услуг: парикмахерские, ногтевой сервис, косметология…</summary>
public class ServiceCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Service> Services { get; set; } = new();
}
