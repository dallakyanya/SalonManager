namespace SalonManager.Models.Entities;

/// <summary>Смена мастера на конкретный день.</summary>
public class WorkShift
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    /// <summary>Помещается ли интервал целиком в смену.</summary>
    public bool Contains(DateTime start, DateTime end) =>
        DateOnly.FromDateTime(start) == Date &&
        TimeOnly.FromDateTime(start) >= StartTime &&
        end <= Date.ToDateTime(EndTime);
}
