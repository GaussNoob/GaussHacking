using System;
using System.Threading;
using System.Threading.Tasks;

namespace GaussHacking.Application.Abstractions
{
    /// <summary>Guarda as artes dos jogos fora do banco, devolvendo o caminho do arquivo salvo.</summary>
    public interface IGameArtworkStore
    {
        Task<string?> SaveIconAsync(Guid gameId, byte[] pngBytes, CancellationToken cancellationToken = default);

        void DeleteIcon(string? iconPath);
    }
}
