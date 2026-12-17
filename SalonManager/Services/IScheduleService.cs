using SalonManager.Models.Entities;

namespace SalonManager.Services;

public record SalonHours(TimeOnly Open, TimeOnly Close);

/// <summary>График работы мастеров.</summary>
public interface IScheduleService
{
    Task<SalonHours> GetSalonHoursAsync();

    Task<List<WorkShift>> GetShiftsAsync(DateOnly from, DateOnly to);

    /// <summary>Создаёт смену или меняет время существующей.</summary>
    Task SaveShiftAsync(int employeeId, DateOnly date, TimeOnly start, TimeOnly end);

    Task DeleteShiftAsync(int employeeId, DateOnly date);

    /// <summary>Копирует смены прошлой недели. Дни, где смена уже есть, не меняются.</summary>
    /// <returns>Количество добавленных смен.</returns>
    Task<int> CopyPreviousWeekAsync(DateOnly monday);
}
