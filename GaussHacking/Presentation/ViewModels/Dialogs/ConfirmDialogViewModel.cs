using System;
using CommunityToolkit.Mvvm.Input;

namespace GaussHacking.Presentation.ViewModels.Dialogs
{
    /// <summary>Pergunta de sim ou não usada antes de ações destrutivas.</summary>
    public sealed partial class ConfirmDialogViewModel : ViewModelBase
    {
        public ConfirmDialogViewModel(string title, string message, string confirmText)
        {
            Title = title;
            Message = message;
            ConfirmText = confirmText;
        }

        public event Action<bool>? CloseRequested;

        public string Title { get; }

        public string Message { get; }

        public string ConfirmText { get; }

        [RelayCommand]
        private void Confirm() => CloseRequested?.Invoke(true);

        [RelayCommand]
        private void Cancel() => CloseRequested?.Invoke(false);
    }
}
