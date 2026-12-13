using SalonManager.Models.Entities;

namespace SalonManager.Services;

public interface IAuthService
{
    Employee? CurrentEmployee { get; }

    bool SignIn(string login, string password);

    void SignOut();
}
