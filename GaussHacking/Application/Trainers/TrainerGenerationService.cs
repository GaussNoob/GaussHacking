using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.Entities;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Application.Trainers
{
    /// <summary>
    /// Caso de uso que empacota os cheats de um jogo em um executável independente,
    /// que aplica os valores sem precisar do GaussHacking instalado.
    /// </summary>
    public sealed class TrainerGenerationService
    {
        private readonly IGameRepository _repository;
        private readonly ITrainerCompiler _compiler;
        private readonly IAppLogger _logger;

        public TrainerGenerationService(
            IGameRepository repository,
            ITrainerCompiler compiler,
            IAppLogger logger)
        {
            _repository = repository;
            _compiler = compiler;
            _logger = logger;
        }

        /// <summary>Nome de arquivo sugerido no diálogo de salvar.</summary>
        public static string SuggestFileName(string gameName)
        {
            string safe = new string(gameName
                .Select(character => char.IsLetterOrDigit(character) ? character : '-')
                .ToArray());

            safe = string.Join('-', safe.Split('-', StringSplitOptions.RemoveEmptyEntries));

            return string.IsNullOrEmpty(safe) ? "trainer.exe" : $"{safe}-trainer.exe";
        }

        public async Task<Result<string>> GenerateAsync(
            Guid gameId,
            string destinationPath,
            TrainerBuildOptions options,
            CancellationToken cancellationToken = default)
        {
            Game? game = await _repository.FindAsync(gameId, cancellationToken);

            if (game is null)
                return Result<string>.Failure("Jogo não encontrado.");

            if (game.Cheats.Count == 0)
                return Result<string>.Failure("Salve pelo menos um cheat antes de gerar o binário.");

            TrainerCheat[] cheats = game.Cheats
                .Select(ToTrainerCheat)
                .OfType<TrainerCheat>()
                .ToArray();

            if (cheats.Length == 0)
                return Result<string>.Failure("Nenhum cheat salvo tem um ponteiro válido.");

            var blueprint = new TrainerBlueprint(game.Name, game.ProcessName, game.ModuleName, cheats);

            await _logger.WriteAsync(
                LogLevel.Info,
                $"Gerando trainer de \"{game.Name}\" com {cheats.Length} cheat(s).",
                cancellationToken);

            Result<string> result = await _compiler.CompileAsync(
                blueprint,
                options,
                destinationPath,
                cancellationToken);

            await _logger.WriteAsync(
                result.Succeeded ? LogLevel.Success : LogLevel.Error,
                $"Trainer de \"{game.Name}\": {result.Message}",
                cancellationToken);

            return result;
        }

        private static TrainerCheat? ToTrainerCheat(Cheat cheat) =>
            cheat.TryGetPointer(out MemoryPointer pointer) && cheat.TryGetValue(out MemoryValue value)
                ? new TrainerCheat(cheat.Name, pointer.ToString(), value.ToArray(), value.Format())
                : null;
    }
}
