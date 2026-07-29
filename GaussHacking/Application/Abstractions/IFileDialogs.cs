using System.Threading;
using System.Threading.Tasks;

namespace GaussHacking.Application.Abstractions
{
    /// <summary>Diálogos de arquivo do sistema operacional.</summary>
    public interface IFileDialogs
    {
        /// <summary>
        /// Abre o explorador de arquivos para escolher o executável de um jogo.
        /// Retorna o caminho escolhido, ou <c>null</c> se o usuário cancelou.
        /// </summary>
        Task<string?> PickExecutableAsync(CancellationToken cancellationToken = default);

        /// <summary>Pergunta onde salvar o binário do trainer.</summary>
        Task<string?> PickTrainerDestinationAsync(
            string suggestedFileName,
            CancellationToken cancellationToken = default);
    }
}
