using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.ValueObjects;
using GaussHacking.Infrastructure.Interop;
using Microsoft.Win32.SafeHandles;

namespace GaussHacking.Infrastructure.Processes
{
    /// <summary>Acessa a memória de um processo do Windows via kernel32.</summary>
    public sealed class WindowsProcessMemoryAccessor : IProcessMemoryAccessor
    {
        private readonly IProcessInspector _processes;

        public WindowsProcessMemoryAccessor(IProcessInspector processes) => _processes = processes;

        public Task<Result> WriteAsync(
            string processName,
            long address,
            byte[] bytes,
            CancellationToken cancellationToken = default) =>
            Task.Run(() => Write(processName, address, bytes), cancellationToken);

        public Task<Result<byte[]>> ReadAsync(
            string processName,
            long address,
            int length,
            CancellationToken cancellationToken = default) =>
            Task.Run(() => Read(processName, address, length), cancellationToken);

        public Task<Result<long>> FollowPointerChainAsync(
            string processName,
            long startAddress,
            IReadOnlyList<long> offsets,
            int pointerSize,
            CancellationToken cancellationToken = default) =>
            Task.Run(() => FollowPointerChain(processName, startAddress, offsets, pointerSize), cancellationToken);

        private Result Write(string processName, long address, byte[] bytes) =>
            WithProcess(
                processName,
                ProcessAccessRights.VirtualMemoryWrite | ProcessAccessRights.VirtualMemoryOperation,
                Result.Failure,
                handle =>
                {
                    bool written = ProcessNativeMethods.WriteProcessMemory(
                        handle,
                        new IntPtr(address),
                        bytes,
                        (nuint)bytes.Length,
                        out nuint bytesWritten);

                    if (!written)
                        return Result.Failure(DescribeLastError("Falha ao escrever na memória"));

                    return bytesWritten == (nuint)bytes.Length
                        ? Result.Success($"{bytesWritten} bytes gravados em 0x{address:X}.")
                        : Result.Failure($"Apenas {bytesWritten} de {bytes.Length} bytes foram gravados.");
                });

        private Result<byte[]> Read(string processName, long address, int length) =>
            WithProcess(
                processName,
                ProcessAccessRights.VirtualMemoryRead | ProcessAccessRights.QueryInformation,
                Result<byte[]>.Failure,
                handle =>
                {
                    byte[] buffer = new byte[length];

                    bool read = ProcessNativeMethods.ReadProcessMemory(
                        handle,
                        new IntPtr(address),
                        buffer,
                        (nuint)length,
                        out nuint bytesRead);

                    if (!read || bytesRead != (nuint)length)
                        return Result<byte[]>.Failure(DescribeLastError($"Falha ao ler {length} bytes em 0x{address:X}"));

                    return Result<byte[]>.Success(buffer, "Leitura concluída.");
                });

        /// <summary>Mantém um único handle aberto para toda a cadeia.</summary>
        private Result<long> FollowPointerChain(
            string processName,
            long startAddress,
            IReadOnlyList<long> offsets,
            int pointerSize) =>
            WithProcess(
                processName,
                ProcessAccessRights.VirtualMemoryRead | ProcessAccessRights.QueryInformation,
                Result<long>.Failure,
                handle =>
                {
                    long address = startAddress;
                    byte[] buffer = new byte[pointerSize];

                    for (int level = 0; level < offsets.Count; level++)
                    {
                        bool read = ProcessNativeMethods.ReadProcessMemory(
                            handle,
                            new IntPtr(address),
                            buffer,
                            (nuint)pointerSize,
                            out nuint bytesRead);

                        if (!read || bytesRead != (nuint)pointerSize)
                        {
                            return Result<long>.Failure(
                                $"Não foi possível ler o ponteiro do nível {level + 1} em 0x{address:X}. " +
                                "Confira o offset ou espere o jogo carregar a partida.");
                        }

                        long target = pointerSize == sizeof(int)
                            ? BitConverter.ToUInt32(buffer)
                            : BitConverter.ToInt64(buffer);

                        address = target + offsets[level];

                        if (!MemoryPointer.IsUserModeAddress(address))
                        {
                            return Result<long>.Failure(
                                $"O nível {level + 1} da cadeia apontou para 0x{address:X}, " +
                                "fora da memória do processo.");
                        }
                    }

                    return Result<long>.Success(address);
                });

        /// <summary>Abre o processo, executa a operação e garante o fechamento do handle.</summary>
        private TResult WithProcess<TResult>(
            string processName,
            ProcessAccessRights access,
            Func<string, TResult> onFailure,
            Func<SafeProcessHandle, TResult> operation)
        {
            int? processId = _processes.TryGetProcessId(processName);

            if (processId is null)
                return onFailure($"O processo \"{processName}\" não está em execução.");

            using SafeProcessHandle handle = ProcessNativeMethods.OpenProcess(access, false, processId.Value);

            return handle.IsInvalid
                ? onFailure(DescribeLastError("Não foi possível abrir o processo"))
                : operation(handle);
        }

        private static string DescribeLastError(string prefix)
        {
            int errorCode = Marshal.GetLastWin32Error();
            return $"{prefix}. Erro Win32 {errorCode}: {Marshal.GetPInvokeErrorMessage(errorCode)}";
        }
    }
}
