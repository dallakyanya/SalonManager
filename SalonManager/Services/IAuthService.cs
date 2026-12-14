using SalonManager.Models.Entities;

namespace SalonManager.Services;

public interface IAuthService
{
    Employee? CurrentEmployee { get; }

    Task<bool> SignInAsync(string login, string password);

    void SignOut();
}
