using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Domain.Entities;

namespace GaussHacking.Application.Abstractions
{
    /// <summary>Persistência da biblioteca de jogos. Implementada pela camada de infraestrutura.</summary>
    public interface IGameRepository
    {
        Task<IReadOnlyList<Game>> ListAsync(CancellationToken cancellationToken = default);

        Task<Game?> FindAsync(Guid gameId, CancellationToken cancellationToken = default);

        Task<bool> ExistsByExecutableAsync(string executablePath, CancellationToken cancellationToken = default);

        Task AddAsync(Game game, CancellationToken cancellationToken = default);

        Task UpdateAsync(Game game, CancellationToken cancellationToken = default);

        Task RemoveAsync(Game game, CancellationToken cancellationToken = default);
    }
}
