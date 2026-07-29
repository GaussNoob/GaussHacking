using System.Threading.Tasks;
using Avalonia.Controls;
using GaussHacking.Presentation.ViewModels.Dialogs;
using GaussHacking.Presentation.Views.Dialogs;

namespace GaussHacking.Presentation.Services
{
    public sealed class DialogService : IDialogService
    {
        private readonly MainWindowProvider _windowProvider;

        public DialogService(MainWindowProvider windowProvider) => _windowProvider = windowProvider;

        public Task<bool> ShowAddGameAsync(AddGameDialogViewModel viewModel) =>
            ShowAsync(new AddGameDialog(viewModel));

        public Task<bool> ConfirmAsync(string title, string message, string confirmText) =>
            ShowAsync(new ConfirmDialog(new ConfirmDialogViewModel(title, message, confirmText)));

        private async Task<bool> ShowAsync(Window dialog)
        {
            Window? owner = _windowProvider.Window;

            if (owner is null)
                return false;

            return await dialog.ShowDialog<bool>(owner);
        }
    }
}
