namespace SalonManager.ViewModels.Pages;

/// <summary>Заглушка для разделов, которые будут сделаны позже.</summary>
public class StubPageViewModel : ViewModelBase
{
    public override Task InitializeAsync(object? param)
    {
        Title = param?.ToString() ?? "";
        return Task.CompletedTask;
    }
}
