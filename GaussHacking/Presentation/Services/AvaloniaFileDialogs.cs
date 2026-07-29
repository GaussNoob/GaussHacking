using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using GaussHacking.Application.Abstractions;

namespace GaussHacking.Presentation.Services
{
    /// <summary>Diálogos de arquivo pelo StorageProvider do Avalonia.</summary>
    public sealed class AvaloniaFileDialogs : IFileDialogs
    {
        private static readonly FilePickerFileType ExecutableFileType = new("Jogos e programas")
        {
            Patterns = new[] { "*.exe" },
            MimeTypes = new[] { "application/vnd.microsoft.portable-executable" },
        };

        private readonly MainWindowProvider _windowProvider;

        public AvaloniaFileDialogs(MainWindowProvider windowProvider) => _windowProvider = windowProvider;

        public async Task<string?> PickExecutableAsync(CancellationToken cancellationToken = default)
        {
            IStorageProvider? storage = _windowProvider.Window?.StorageProvider;

            if (storage is null)
                return null;

            IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Selecione o executável do jogo",
                AllowMultiple = false,
                FileTypeFilter = new[] { ExecutableFileType, FilePickerFileTypes.All },
                SuggestedStartLocation = await TryGetStartLocationAsync(storage),
            });

            return files.Count == 0 ? null : files[0].TryGetLocalPath();
        }

        public async Task<string?> PickTrainerDestinationAsync(
            string suggestedFileName,
            CancellationToken cancellationToken = default)
        {
            IStorageProvider? storage = _windowProvider.Window?.StorageProvider;

            if (storage is null)
                return null;

            IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Salvar o trainer",
                SuggestedFileName = suggestedFileName,
                DefaultExtension = "exe",
                FileTypeChoices = new[] { ExecutableFileType },
                ShowOverwritePrompt = true,
                SuggestedStartLocation = await TryGetStartLocationAsync(storage),
            });

            return file?.TryGetLocalPath();
        }

        private static async Task<IStorageFolder?> TryGetStartLocationAsync(IStorageProvider storage)
        {
            try
            {
                return await storage.TryGetWellKnownFolderAsync(WellKnownFolder.Desktop);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
