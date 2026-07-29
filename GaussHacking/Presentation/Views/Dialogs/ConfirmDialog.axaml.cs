using Avalonia.Controls;
using GaussHacking.Presentation.ViewModels.Dialogs;

namespace GaussHacking.Presentation.Views.Dialogs
{
    public partial class ConfirmDialog : Window
    {
        public ConfirmDialog() => InitializeComponent();

        public ConfirmDialog(ConfirmDialogViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
            viewModel.CloseRequested += confirmed => Close(confirmed);
        }
    }
}
