using System.Collections.Generic;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Application.Abstractions
{
    /// <summary>Um processo em execução, como aparece na lista de processos do app.</summary>
    /// <param name="Id">PID atribuído pelo sistema operacional.</param>
    /// <param name="Name">Nome do processo, sem a extensão.</param>
    /// <param name="ExecutablePath">Caminho do binário, quando o sistema permite consultá-lo.</param>
    /// <param name="WindowTitle">Título da janela principal, quando o processo tem uma.</param>
    /// <param name="MemoryBytes">Memória de trabalho ocupada.</param>
    /// <param name="Architecture">Tamanho de ponteiro do processo.</param>
    public sealed record RunningProcess(
        int Id,
        string Name,
        string? ExecutablePath,
        string? WindowTitle,
        long MemoryBytes,
        ProcessArchitecture Architecture);

    /// <summary>Consulta processos em execução no sistema operacional.</summary>
    public interface IProcessInspector
    {
        bool IsRunning(string processName);

        /// <summary>Retorna o id do processo, ou <c>null</c> quando ele não está em execução.</summary>
        int? TryGetProcessId(string processName);

        /// <summary>Lista tudo que está rodando, para o usuário escolher o alvo sem procurar o arquivo.</summary>
        IReadOnlyList<RunningProcess> ListRunningProcesses();

        /// <summary>
        /// Arquitetura do processo em execução. Define o tamanho dos ponteiros lidos ao
        /// percorrer uma cadeia: 4 bytes em jogos de 32 bits, 8 bytes em jogos de 64 bits.
        /// </summary>
        ProcessArchitecture GetArchitecture(string processName);

        /// <summary>
        /// Endereço em que o módulo foi carregado nesta execução, base dos ponteiros relativos.
        /// Passe <c>null</c> em <paramref name="moduleName"/> para o módulo principal.
        /// </summary>
        long? TryGetModuleBaseAddress(string processName, string? moduleName);
    }
}
