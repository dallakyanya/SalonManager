namespace SalonManager.Models.Entities;

public class Client
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";

    /// <summary>Телефон в формате +7XXXXXXXXXX, по нему ищут клиента.</summary>
    public string Phone { get; set; } = "";

    public DateTime? BirthDate { get; set; }
    public string? Email { get; set; }

    /// <summary>Персональная скидка в процентах.</summary>
    public decimal DiscountPercent { get; set; }

    /// <summary>Аллергии, предпочтения и другие заметки администратора.</summary>
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<Appointment> Appointments { get; set; } = new();
}
