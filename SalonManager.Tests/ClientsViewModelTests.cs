using SalonManager.Models.Entities;
using SalonManager.Services;
using SalonManager.ViewModels.Base;
using SalonManager.ViewModels.Pages;

namespace SalonManager.Tests;

public class ClientsViewModelTests
{
    private class SilentDialogs : IDialogService
    {
        public void ShowMessage(string text) { }
        public void ShowError(string text) { }
        public bool Ask(string question) => true;
        public Task<bool> ShowDialogAsync<TViewModel>(object? param = null) where TViewModel : DialogViewModel => Task.FromResult(false);
    }

    [Fact]
    public async Task NewClient_AfterOpeningCard_CanBeSaved()
    {
        using var mem = new MemoryDb();
        var service = new ClientService(mem);
        await service.SaveAsync(new Client { FullName = "Анна", Phone = "9135550011" });
        var vm = new ClientsViewModel(service, new SilentDialogs());
        await vm.InitializeAsync(null);
        vm.Selected = vm.Clients[0];

        await vm.AddCommand.ExecuteAsync(null);
        Assert.True(vm.SaveCommand.CanExecute(null));

        // пустую форму сохранить нельзя: появляются ошибки и кнопка выключается
        await vm.SaveCommand.ExecuteAsync(null);
        Assert.False(vm.SaveCommand.CanExecute(null));

        vm.FullName = "Мария";
        vm.Phone = "8 923 777-00-22";
        Assert.True(vm.SaveCommand.CanExecute(null));
        await vm.SaveCommand.ExecuteAsync(null);
        Assert.Equal(2, vm.Clients.Count);
    }
}
