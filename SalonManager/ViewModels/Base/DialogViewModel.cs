namespace SalonManager.ViewModels.Base;

/// <summary>Основа для модальных окон.</summary>
public abstract class DialogViewModel : ViewModelBase
{
    /// <summary>Просьба закрыть окно. true — данные изменились и журнал нужно обновить.</summary>
    public event Action<bool>? Closing;

    protected void Close(bool changed) => Closing?.Invoke(changed);
}
