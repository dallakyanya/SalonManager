using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SalonManager.Services;

namespace SalonManager.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    private readonly IAuthService _auth;

    /// <summary>Вход выполнен, окно входа можно закрывать.</summary>
    public event Action? Succeeded;

    [ObservableProperty]
    private string _login = "";

    [ObservableProperty]
    private string? _error;

    public LoginViewModel(IAuthService auth)
    {
        _auth = auth;
        Title = "Вход";
    }

    // Пароль передаётся из PasswordBox параметром команды и не хранится в свойстве вью-модели.
    [RelayCommand]
    private async Task SignInAsync(object? parameter)
    {
        var password = (parameter as PasswordBox)?.Password ?? "";
        if (string.IsNullOrWhiteSpace(Login) || password.Length == 0)
        {
            Error = "Введите логин и пароль";
            return;
        }

        IsBusy = true;
        try
        {
            if (!await _auth.SignInAsync(Login, password))
            {
                Error = "Неверный логин или пароль";
                return;
            }
        }
        finally
        {
            IsBusy = false;
        }

        Error = null;
        Succeeded?.Invoke();
    }
}
