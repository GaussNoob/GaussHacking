using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;

namespace GaussHacking.Infrastructure.Platform
{
    /// <summary>Salva os ícones como PNG na pasta do usuário; o banco guarda apenas o caminho.</summary>
    public sealed class FileSystemArtworkStore : IGameArtworkStore
    {
        private readonly IAppLogger _logger;

        public FileSystemArtworkStore(IAppLogger logger) => _logger = logger;

        public async Task<string?> SaveIconAsync(
            Guid gameId,
            byte[] pngBytes,
            CancellationToken cancellationToken = default)
        {
            string path = Path.Combine(AppPaths.IconsDirectory, $"{gameId:N}.png");

            try
            {
                await File.WriteAllBytesAsync(path, pngBytes, cancellationToken);
                return path;
            }
            catch (Exception exception)
            {
                await _logger.WriteAsync(
                    LogLevel.Warning,
                    $"Não foi possível salvar o ícone do jogo: {exception.Message}",
                    cancellationToken);

                return null;
            }
        }

        public void DeleteIcon(string? iconPath)
        {
            if (string.IsNullOrWhiteSpace(iconPath))
                return;

            try
            {
                File.Delete(iconPath);
            }
            catch (Exception)
            {
                // Um ícone órfão não impede o usuário de seguir usando o app.
            }
        }
    }
}
