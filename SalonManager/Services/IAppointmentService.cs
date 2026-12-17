using SalonManager.Models.Entities;

namespace SalonManager.Services;

/// <summary>Свободное окно мастера.</summary>
public record Slot(Employee Master, DateTime Start, DateTime End);

public interface IAppointmentService
{
    /// <summary>Записи на день, кроме отменённых.</summary>
    Task<List<Appointment>> GetDayAsync(DateOnly date);

    /// <summary>
    /// Ближайшие свободные окна под услугу, начиная с указанного дня. Поиск идёт на две недели вперёд.
    /// </summary>
    /// <param name="serviceId">Услуга.</param>
    /// <param name="from">С какого дня искать.</param>
    /// <param name="masterId">Только у этого мастера или null, если подойдёт любой.</param>
    Task<List<Slot>> FindFreeSlotsAsync(int serviceId, DateOnly from, int? masterId = null);

    /// <summary>Создаёт запись или сохраняет перенос существующей. Все правила проверяются здесь.</summary>
    Task SaveAsync(Appointment appointment);

    Task CancelAsync(int appointmentId, string reason);

    Task MarkNoShowAsync(int appointmentId);
}
