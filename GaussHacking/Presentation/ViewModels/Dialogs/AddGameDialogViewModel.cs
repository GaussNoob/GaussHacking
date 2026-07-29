using System;
using System.IO;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GaussHacking.Application.Abstractions;
using GaussHacking.Application.Games;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Presentation.ViewModels.Dialogs
{
    /// <summary>Confirmação dos dados do jogo logo depois da escolha no explorador de arquivos.</summary>
    public sealed partial class AddGameDialogViewModel : ViewModelBase
    {
        private readonly ExecutableInfo _executable;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
        private string _name;

        [ObservableProperty]
        private string _description = string.Empty;

        public AddGameDialogViewModel(ExecutableInfo executable)
        {
            _executable = executable;
            _name = executable.SuggestedName;
            Icon = TryDecode(executable.IconPng);
        }

        public event Action<bool>? CloseRequested;

        public string ExecutablePath => _executable.Path;

        public string FileName => Path.GetFileName(_executable.Path);

        public string ProcessName => Path.GetFileNameWithoutExtension(_executable.Path);

        public string Publisher => string.IsNullOrWhiteSpace(_executable.Publisher)
            ? "Editora não informada"
            : _executable.Publisher;

        public Bitmap? Icon { get; }

        public bool HasIcon => Icon is not null;

        public bool HasNoIcon => Icon is null;

        public string ArchitectureText => _executable.Architecture switch
        {
            ProcessArchitecture.X64 => "64 bits",
            ProcessArchitecture.X86 => "32 bits",
            ProcessArchitecture.Arm64 => "ARM64",
            _ => "desconhecida",
        };

        public AddGameRequest ToRequest() =>
            new(Name, Description, _executable.Path, _executable.Architecture, _executable.IconPng);

        private bool CanConfirm() => !string.IsNullOrWhiteSpace(Name);

        [RelayCommand(CanExecute = nameof(CanConfirm))]
        private void Confirm() => CloseRequested?.Invoke(true);

        [RelayCommand]
        private void Cancel() => CloseRequested?.Invoke(false);

        private static Bitmap? TryDecode(byte[]? pngBytes)
        {
            if (pngBytes is null || pngBytes.Length == 0)
                return null;

            try
            {
                using var stream = new MemoryStream(pngBytes);
                return new Bitmap(stream);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
