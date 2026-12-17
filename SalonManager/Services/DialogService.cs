using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SalonManager.ViewModels.Base;
using SalonManager.Views;

namespace SalonManager.Services;

public class DialogService : IDialogService
{
    private const string AppName = "Салон-Менеджер";

    private readonly IServiceProvider _provider;

    public DialogService(IServiceProvider provider) => _provider = provider;

    public void ShowMessage(string text) =>
        MessageBox.Show(text, AppName, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string text) =>
        MessageBox.Show(text, AppName, MessageBoxButton.OK, MessageBoxImage.Warning);

    public bool Ask(string question) =>
        MessageBox.Show(question, AppName, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public async Task<bool> ShowDialogAsync<TViewModel>(object? param = null) where TViewModel : DialogViewModel
    {
        var viewModel = _provider.GetRequiredService<TViewModel>();
        await viewModel.InitializeAsync(param);

        var owner = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault();
        var window = new DialogWindow { DataContext = viewModel, Owner = owner };
        viewModel.Closing += changed => window.DialogResult = changed;
        return window.ShowDialog() == true;
    }
}
