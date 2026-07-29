using Avalonia.Controls;
using GaussHacking.Presentation.ViewModels.Dialogs;

namespace GaussHacking.Presentation.Views.Dialogs
{
    public partial class AddGameDialog : Window
    {
        public AddGameDialog() => InitializeComponent();

        public AddGameDialog(AddGameDialogViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
            viewModel.CloseRequested += confirmed => Close(confirmed);
        }
    }
}
