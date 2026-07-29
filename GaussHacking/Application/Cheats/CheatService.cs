using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Application.Memory;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.Entities;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Application.Cheats
{
    /// <summary>Casos de uso dos cheats salvos de um jogo.</summary>
    public sealed class CheatService
    {
        private readonly IGameRepository _repository;
        private readonly MemoryEditorService _memoryEditor;

        public CheatService(IGameRepository repository, MemoryEditorService memoryEditor)
        {
            _repository = repository;
            _memoryEditor = memoryEditor;
        }

        public async Task<Result<Cheat>> AddAsync(
            Guid gameId,
            string name,
            MemoryPointer pointer,
            MemoryValue value,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result<Cheat>.Failure("Informe um nome para o cheat.");

            Game? game = await _repository.FindAsync(gameId, cancellationToken);

            if (game is null)
                return Result<Cheat>.Failure("Jogo não encontrado.");

            Cheat cheat = game.AddCheat(name, pointer, value);
            await _repository.UpdateAsync(game, cancellationToken);

            return Result<Cheat>.Success(cheat, $"Cheat \"{cheat.Name}\" salvo.");
        }

        public async Task<Result<Cheat>> UpdateAsync(
            Guid gameId,
            Guid cheatId,
            string name,
            MemoryPointer pointer,
            MemoryValue value,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result<Cheat>.Failure("Informe um nome para o cheat.");

            Game? game = await _repository.FindAsync(gameId, cancellationToken);

            if (game is null)
                return Result<Cheat>.Failure("Jogo não encontrado.");

            Cheat? cheat = game.UpdateCheat(cheatId, name, pointer, value);

            if (cheat is null)
                return Result<Cheat>.Failure("Cheat não encontrado.");

            await _repository.UpdateAsync(game, cancellationToken);

            return Result<Cheat>.Success(cheat, $"Cheat \"{cheat.Name}\" atualizado.");
        }

        public async Task<Result> RemoveAsync(
            Guid gameId,
            Guid cheatId,
            CancellationToken cancellationToken = default)
        {
            Game? game = await _repository.FindAsync(gameId, cancellationToken);

            if (game is null || !game.RemoveCheat(cheatId))
                return Result.Failure("Cheat não encontrado.");

            await _repository.UpdateAsync(game, cancellationToken);
            return Result.Success("Cheat removido.");
        }

        public async Task<Result> ApplyAsync(
            Guid gameId,
            Guid cheatId,
            CancellationToken cancellationToken = default)
        {
            Result<CheatTarget> target = await ResolveTargetAsync(gameId, cheatId, cancellationToken);

            if (!target.Succeeded)
                return Result.Failure(target.Message);

            (Game game, Cheat cheat, MemoryPointer pointer) = target.Value;

            if (!cheat.TryGetValue(out MemoryValue value))
                return Result.Failure($"O valor salvo em \"{cheat.Name}\" é inválido.");

            Result result = await _memoryEditor.WriteAsync(game.ProcessName, pointer, value, cancellationToken);

            return result.Succeeded
                ? Result.Success($"Cheat \"{cheat.Name}\" aplicado.")
                : result;
        }

        /// <summary>Consulta o valor que está agora na memória do jogo para esse cheat.</summary>
        public async Task<Result<MemoryValue>> ReadCurrentAsync(
            Guid gameId,
            Guid cheatId,
            CancellationToken cancellationToken = default)
        {
            Result<CheatTarget> target = await ResolveTargetAsync(gameId, cheatId, cancellationToken);

            if (!target.Succeeded)
                return Result<MemoryValue>.Failure(target.Message);

            (Game game, Cheat cheat, MemoryPointer pointer) = target.Value;

            return await _memoryEditor.ReadAsync(game.ProcessName, pointer, cheat.ValueType, cancellationToken);
        }

        private async Task<Result<CheatTarget>> ResolveTargetAsync(
            Guid gameId,
            Guid cheatId,
            CancellationToken cancellationToken)
        {
            Game? game = await _repository.FindAsync(gameId, cancellationToken);
            Cheat? cheat = game?.Cheats.FirstOrDefault(candidate => candidate.Id == cheatId);

            if (game is null || cheat is null)
                return Result<CheatTarget>.Failure("Cheat não encontrado.");

            if (!cheat.TryGetPointer(out MemoryPointer pointer))
                return Result<CheatTarget>.Failure($"O ponteiro salvo em \"{cheat.Name}\" é inválido.");

            return Result<CheatTarget>.Success(new CheatTarget(game, cheat, pointer));
        }

        private readonly record struct CheatTarget(Game Game, Cheat Cheat, MemoryPointer Pointer);
    }
}
