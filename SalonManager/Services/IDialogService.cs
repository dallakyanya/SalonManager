namespace SalonManager.Services;

public interface IDialogService
{
    void ShowMessage(string text);
    void ShowError(string text);

    /// <summary>Вопрос «Да/Нет», возвращает true при ответе «Да».</summary>
    bool Ask(string question);
}
