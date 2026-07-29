using System;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Application.Memory
{
    /// <summary>
    /// Casos de uso de leitura e escrita na memória de um processo.
    /// A resolução do ponteiro acontece a cada operação porque tanto a base do módulo
    /// quanto os ponteiros intermediários mudam a cada partida.
    /// </summary>
    public sealed class MemoryEditorService
    {
        private const int PointerSize32 = 4;
        private const int PointerSize64 = 8;

        private readonly IProcessMemoryAccessor _memory;
        private readonly IProcessInspector _processes;
        private readonly IAppLogger _logger;

        public MemoryEditorService(
            IProcessMemoryAccessor memory,
            IProcessInspector processes,
            IAppLogger logger)
        {
            _memory = memory;
            _processes = processes;
            _logger = logger;
        }

        public async Task<Result> WriteAsync(
            string processName,
            MemoryPointer pointer,
            MemoryValue value,
            CancellationToken cancellationToken = default)
        {
            Result<long> resolved = await ResolveAsync(processName, pointer, cancellationToken);

            if (!resolved.Succeeded)
                return Result.Failure(resolved.Message);

            Result result = await _memory.WriteAsync(
                processName,
                resolved.Value,
                value.ToArray(),
                cancellationToken);

            await _logger.WriteAsync(
                result.Succeeded ? LogLevel.Success : LogLevel.Error,
                $"Escrita em {processName} {pointer} (0x{resolved.Value:X}) = {value.Format()}: {result.Message}",
                cancellationToken);

            return result;
        }

        /// <summary>Lê o valor que está agora na memória do jogo.</summary>
        public async Task<Result<MemoryValue>> ReadAsync(
            string processName,
            MemoryPointer pointer,
            MemoryValueType valueType,
            CancellationToken cancellationToken = default)
        {
            Result<long> resolved = await ResolveAsync(processName, pointer, cancellationToken);

            if (!resolved.Succeeded)
                return Result<MemoryValue>.Failure(resolved.Message);

            Result<byte[]> bytes = await _memory.ReadAsync(
                processName,
                resolved.Value,
                MemoryValue.ReadLengthFor(valueType),
                cancellationToken);

            if (!bytes.Succeeded)
                return Result<MemoryValue>.Failure(bytes.Message);

            return MemoryValue.TryFromBytes(bytes.Value, valueType, out MemoryValue value)
                ? Result<MemoryValue>.Success(value, $"Lido em 0x{resolved.Value:X}.")
                : Result<MemoryValue>.Failure("Os bytes lidos não formam um valor válido para esse tipo.");
        }

        /// <summary>Converte o ponteiro no endereço absoluto válido para esta execução do jogo.</summary>
        public async Task<Result<long>> ResolveAsync(
            string processName,
            MemoryPointer pointer,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(processName))
                return Result<long>.Failure("Informe o processo alvo.");

            if (!_processes.IsRunning(processName))
                return Result<long>.Failure($"O processo \"{processName}\" não está em execução.");

            Result<long> start = ResolveBase(processName, pointer);

            if (!start.Succeeded || !pointer.HasDereferences)
                return start;

            return await _memory.FollowPointerChainAsync(
                processName,
                start.Value,
                pointer.Offsets,
                GetPointerSize(processName),
                cancellationToken);
        }

        private Result<long> ResolveBase(string processName, MemoryPointer pointer)
        {
            long moduleBase = 0;

            if (pointer.IsModuleRelative)
            {
                long? found = _processes.TryGetModuleBaseAddress(processName, pointer.Module);

                if (found is null)
                {
                    string module = pointer.Module ?? "principal";
                    return Result<long>.Failure($"Módulo \"{module}\" não encontrado no processo em execução.");
                }

                moduleBase = found.Value;
            }

            return pointer.TryResolveBase(moduleBase, out long address)
                ? Result<long>.Success(address)
                : Result<long>.Failure("O endereço da base ficou fora do espaço de memória do processo.");
        }

        private int GetPointerSize(string processName) =>
            _processes.GetArchitecture(processName) == ProcessArchitecture.X86
                ? PointerSize32
                : PointerSize64;
    }
}
