namespace SalonManager.Models.Enums;

public enum AppointmentStatus
{
    Scheduled,  // запланирована
    Completed,  // выполнена и оплачена
    Cancelled,  // отменена
    NoShow      // клиент не пришёл
}
