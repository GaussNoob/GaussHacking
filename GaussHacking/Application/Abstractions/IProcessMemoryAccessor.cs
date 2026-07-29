using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Domain.Common;

namespace GaussHacking.Application.Abstractions
{
    /// <summary>
    /// Leitura e escrita na memória de outro processo. Trabalha em bytes crus para não
    /// amarrar a infraestrutura aos tipos que a interface oferece.
    /// </summary>
    public interface IProcessMemoryAccessor
    {
        Task<Result> WriteAsync(
            string processName,
            long address,
            byte[] bytes,
            CancellationToken cancellationToken = default);

        Task<Result<byte[]>> ReadAsync(
            string processName,
            long address,
            int length,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Percorre uma cadeia de ponteiros: a cada passo lê o ponteiro guardado no endereço
        /// atual e soma o deslocamento seguinte. É o que transforma
        /// <c>[base] + 0xEC</c> no endereço real do campo.
        /// </summary>
        /// <param name="pointerSize">4 para alvos de 32 bits, 8 para 64 bits.</param>
        Task<Result<long>> FollowPointerChainAsync(
            string processName,
            long startAddress,
            IReadOnlyList<long> offsets,
            int pointerSize,
            CancellationToken cancellationToken = default);
    }
}
