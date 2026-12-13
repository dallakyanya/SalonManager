using System.Windows;

namespace SalonManager.Services;

public class DialogService : IDialogService
{
    private const string AppName = "Салон-Менеджер";

    public void ShowMessage(string text) =>
        MessageBox.Show(text, AppName, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string text) =>
        MessageBox.Show(text, AppName, MessageBoxButton.OK, MessageBoxImage.Warning);

    public bool Ask(string question) =>
        MessageBox.Show(question, AppName, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
