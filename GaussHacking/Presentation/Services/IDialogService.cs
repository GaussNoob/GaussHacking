using System.Threading.Tasks;
using GaussHacking.Presentation.ViewModels.Dialogs;

namespace GaussHacking.Presentation.Services
{
    public interface IDialogService
    {
        Task<bool> ShowAddGameAsync(AddGameDialogViewModel viewModel);

        Task<bool> ConfirmAsync(string title, string message, string confirmText);
    }
}
