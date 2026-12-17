using SalonManager.ViewModels.Base;

namespace SalonManager.Services;

public interface IDialogService
{
    void ShowMessage(string text);
    void ShowError(string text);

    /// <summary>Вопрос «Да/Нет», возвращает true при ответе «Да».</summary>
    bool Ask(string question);

    /// <summary>Открывает модальное окно. Возвращает true, если данные изменились.</summary>
    Task<bool> ShowDialogAsync<TViewModel>(object? param = null) where TViewModel : DialogViewModel;
}
