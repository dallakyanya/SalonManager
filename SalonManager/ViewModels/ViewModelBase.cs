using CommunityToolkit.Mvvm.ComponentModel;

namespace SalonManager.ViewModels;

/// <summary>
/// Общий предок вью-моделей. Наследуется от ObservableValidator,
/// чтобы во всех формах работала проверка полей атрибутами.
/// </summary>
public abstract partial class ViewModelBase : ObservableValidator
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _title = "";

    /// <summary>Загрузка данных при открытии экрана.</summary>
    public virtual Task InitializeAsync(object? param) => Task.CompletedTask;
}
