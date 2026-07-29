using System;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Application.Games;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.Entities;
using GaussHacking.Presentation.ViewModels.Dialogs;

namespace GaussHacking.Presentation.Services
{
    /// <summary>
    /// Passo comum de cadastro de jogo: inspecionar o executável, confirmar no diálogo e salvar.
    /// Usado tanto pela Biblioteca (escolha no explorador) quanto pela lista de processos.
    /// </summary>
    public sealed class GameOnboardingService
    {
        private readonly GameLibraryService _library;
        private readonly IExecutableInspector _executableInspector;
        private readonly IFileDialogs _fileDialogs;
        private readonly IDialogService _dialogs;
        private readonly StatusNotifier _status;

        public GameOnboardingService(
            GameLibraryService library,
            IExecutableInspector executableInspector,
            IFileDialogs fileDialogs,
            IDialogService dialogs,
            StatusNotifier status)
        {
            _library = library;
            _executableInspector = executableInspector;
            _fileDialogs = fileDialogs;
            _dialogs = dialogs;
            _status = status;
        }

        /// <summary>Abre o explorador de arquivos e cadastra o executável escolhido.</summary>
        public async Task<Guid?> PickAndAddAsync()
        {
            string? executablePath = await _fileDialogs.PickExecutableAsync();

            return string.IsNullOrWhiteSpace(executablePath)
                ? null
                : await AddFromExecutableAsync(executablePath);
        }

        /// <summary>Cadastra um executável já conhecido, como o de um processo em execução.</summary>
        public async Task<Guid?> AddFromExecutableAsync(string executablePath)
        {
            ExecutableInfo executable = await _executableInspector.InspectAsync(executablePath);
            var dialog = new AddGameDialogViewModel(executable);

            if (!await _dialogs.ShowAddGameAsync(dialog))
                return null;

            Result<Game> result = await _library.AddAsync(dialog.ToRequest());
            _status.Report(result);

            return result.Succeeded ? result.Value!.Id : null;
        }
    }
}
