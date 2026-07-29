using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.Entities;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Application.Games
{
    /// <summary>Dados informados no diálogo que confirma a inclusão de um jogo.</summary>
    public sealed record AddGameRequest(
        string Name,
        string? Description,
        string ExecutablePath,
        ProcessArchitecture Architecture,
        byte[]? IconPng);

    /// <summary>Casos de uso da biblioteca: listar, adicionar e remover jogos.</summary>
    public sealed class GameLibraryService
    {
        private readonly IGameRepository _repository;
        private readonly IGameArtworkStore _artworkStore;
        private readonly IAppLogger _logger;

        public GameLibraryService(
            IGameRepository repository,
            IGameArtworkStore artworkStore,
            IAppLogger logger)
        {
            _repository = repository;
            _artworkStore = artworkStore;
            _logger = logger;
        }

        public Task<IReadOnlyList<Game>> GetLibraryAsync(CancellationToken cancellationToken = default) =>
            _repository.ListAsync(cancellationToken);

        public async Task<Result<Game>> AddAsync(
            AddGameRequest request,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return Result<Game>.Failure("Informe um nome para o jogo.");

            if (string.IsNullOrWhiteSpace(request.ExecutablePath))
                return Result<Game>.Failure("Selecione o executável do jogo.");

            if (await _repository.ExistsByExecutableAsync(request.ExecutablePath, cancellationToken))
                return Result<Game>.Failure("Esse executável já está na biblioteca.");

            Game game = Game.Create(
                request.Name,
                request.Description,
                request.ExecutablePath,
                request.Architecture);

            if (request.IconPng is { Length: > 0 })
                game.SetIcon(await _artworkStore.SaveIconAsync(game.Id, request.IconPng, cancellationToken));

            try
            {
                await _repository.AddAsync(game, cancellationToken);
            }
            catch (Exception exception)
            {
                _artworkStore.DeleteIcon(game.IconPath);
                await _logger.WriteAsync(LogLevel.Error, $"Falha ao salvar o jogo: {exception.Message}", cancellationToken);
                return Result<Game>.Failure("Não foi possível salvar o jogo no banco de dados.");
            }

            await _logger.WriteAsync(LogLevel.Success, $"Jogo \"{game.Name}\" adicionado à biblioteca.", cancellationToken);
            return Result<Game>.Success(game, $"\"{game.Name}\" adicionado à biblioteca.");
        }

        public async Task<Result> RemoveAsync(Guid gameId, CancellationToken cancellationToken = default)
        {
            Game? game = await _repository.FindAsync(gameId, cancellationToken);

            if (game is null)
                return Result.Failure("Jogo não encontrado.");

            await _repository.RemoveAsync(game, cancellationToken);
            _artworkStore.DeleteIcon(game.IconPath);

            await _logger.WriteAsync(LogLevel.Info, $"Jogo \"{game.Name}\" removido da biblioteca.", cancellationToken);
            return Result.Success($"\"{game.Name}\" removido da biblioteca.");
        }

        public async Task<Result> UpdateDetailsAsync(
            Guid gameId,
            string name,
            string? description,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result.Failure("Informe um nome para o jogo.");

            Game? game = await _repository.FindAsync(gameId, cancellationToken);

            if (game is null)
                return Result.Failure("Jogo não encontrado.");

            game.Rename(name);
            game.Describe(description);
            await _repository.UpdateAsync(game, cancellationToken);

            return Result.Success("Alterações salvas.");
        }
    }
}
