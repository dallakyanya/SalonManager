namespace SalonManager.Services;

/// <summary>Действие запрещено правилами салона. Сообщение выводится пользователю.</summary>
public class SalonException : Exception
{
    public SalonException(string message) : base(message)
    {
    }
}
