using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Application.Abstractions
{
    /// <summary>Metadados lidos de um executável escolhido no explorador de arquivos.</summary>
    /// <param name="Path">Caminho completo do executável.</param>
    /// <param name="SuggestedName">Nome do produto declarado no binário, ou o nome do arquivo.</param>
    /// <param name="Publisher">Empresa declarada no binário, quando informada.</param>
    /// <param name="Architecture">Tamanho de ponteiro lido do cabeçalho PE.</param>
    /// <param name="IconPng">Ícone do executável codificado em PNG, quando foi possível extrair.</param>
    public sealed record ExecutableInfo(
        string Path,
        string SuggestedName,
        string? Publisher,
        ProcessArchitecture Architecture,
        byte[]? IconPng);

    /// <summary>Lê nome, editora, arquitetura e ícone de um executável.</summary>
    public interface IExecutableInspector
    {
        Task<ExecutableInfo> InspectAsync(string executablePath, CancellationToken cancellationToken = default);
    }
}
