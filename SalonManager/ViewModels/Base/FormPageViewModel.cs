using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SalonManager.Services;

namespace SalonManager.ViewModels.Base;

/// <summary>
/// Страница «список слева, форма справа». Наследник заполняет поля формы
/// и реализует сохранение, а общая логика проверки и ошибок находится здесь.
/// </summary>
public abstract partial class FormPageViewModel : ViewModelBase
{
    [ObservableProperty]
    private bool _isFormOpen;

    [ObservableProperty]
    private string _formTitle = "";

    [ObservableProperty]
    private string? _formError;

    protected FormPageViewModel()
    {
        ErrorsChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Открывает форму. Ошибки прошлой записи убираются, чтобы новая форма не была красной.</summary>
    protected void OpenForm(string title)
    {
        FormTitle = title;
        FormError = null;
        ClearErrors();
        // ClearErrors сообщает об изменениях раньше, чем сбрасывает HasErrors, поэтому обновляем кнопку сами
        SaveCommand.NotifyCanExecuteChanged();
        IsFormOpen = true;
    }

    [RelayCommand]
    protected void CloseForm() => IsFormOpen = false;

    private bool CanSave() => !HasErrors;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        ValidateAllProperties();
        if (HasErrors)
            return;

        FormError = null;
        try
        {
            await SaveFormAsync();
        }
        catch (SalonException ex)
        {
            FormError = ex.Message;
        }
    }

    protected abstract Task SaveFormAsync();
}
