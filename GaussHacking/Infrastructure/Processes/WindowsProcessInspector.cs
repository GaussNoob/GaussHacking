using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.ValueObjects;
using GaussHacking.Infrastructure.Interop;
using Microsoft.Win32.SafeHandles;

namespace GaussHacking.Infrastructure.Processes
{
    public sealed class WindowsProcessInspector : IProcessInspector
    {
        private const int MaxPathLength = 1024;
        private const int SnapshotAttempts = 5;
        private const int SnapshotRetryDelayMilliseconds = 40;

        private const ushort MachineUnknown = 0x0000;
        private const ushort MachineI386 = 0x014C;
        private const ushort MachineAmd64 = 0x8664;
        private const ushort MachineArm64 = 0xAA64;

        public bool IsRunning(string processName) => TryGetProcessId(processName) is not null;

        public int? TryGetProcessId(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName))
                return null;

            Process[] processes = Process.GetProcessesByName(processName);

            try
            {
                return processes.Length == 0 ? null : processes[0].Id;
            }
            finally
            {
                DisposeAll(processes);
            }
        }

        public IReadOnlyList<RunningProcess> ListRunningProcesses()
        {
            Process[] processes = Process.GetProcesses();

            try
            {
                return processes
                    .Select(Describe)
                    .OfType<RunningProcess>()
                    .OrderBy(process => process.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(process => process.Id)
                    .ToList();
            }
            finally
            {
                DisposeAll(processes);
            }
        }

        public ProcessArchitecture GetArchitecture(string processName)
        {
            int? processId = TryGetProcessId(processName);

            if (processId is null)
                return ProcessArchitecture.Unknown;

            using SafeProcessHandle handle = ProcessNativeMethods.OpenProcess(
                ProcessAccessRights.QueryLimitedInformation,
                false,
                processId.Value);

            return handle.IsInvalid ? ProcessArchitecture.Unknown : ReadArchitecture(handle);
        }

        public long? TryGetModuleBaseAddress(string processName, string? moduleName)
        {
            int? processId = TryGetProcessId(processName);

            return processId is null
                ? null
                : FindModuleBase(processId.Value, moduleName, processName);
        }

        /// <summary>
        /// Varre os módulos com ToolHelp32. O primeiro módulo do snapshot é sempre o
        /// executável do processo, que é a referência quando nenhum módulo é informado.
        /// </summary>
        private static long? FindModuleBase(int processId, string? moduleName, string processName)
        {
            IntPtr snapshot = OpenModuleSnapshot(processId);

            if (snapshot == ModuleNativeMethods.InvalidHandle)
                return null;

            try
            {
                var entry = new ModuleEntry32 { Size = (uint)Marshal.SizeOf<ModuleEntry32>() };

                if (!ModuleNativeMethods.Module32First(snapshot, ref entry))
                    return null;

                // Sem nome informado, vale o executável do próprio jogo.
                if (string.IsNullOrWhiteSpace(moduleName))
                    return entry.BaseAddress.ToInt64();

                do
                {
                    if (MatchesModule(entry.ModuleName, moduleName, processName))
                        return entry.BaseAddress.ToInt64();
                }
                while (ModuleNativeMethods.Module32Next(snapshot, ref entry));

                return null;
            }
            finally
            {
                ModuleNativeMethods.CloseHandle(snapshot);
            }
        }

        /// <summary>
        /// Aceita "ac_client.exe", "ac_client" e o nome do processo, porque o usuário copia
        /// o módulo do Cheat Engine e nem sempre com a extensão.
        /// </summary>
        private static bool MatchesModule(string candidate, string requested, string processName)
        {
            if (string.Equals(candidate, requested, StringComparison.OrdinalIgnoreCase))
                return true;

            string candidateStem = Path.GetFileNameWithoutExtension(candidate);
            string requestedStem = Path.GetFileNameWithoutExtension(requested);

            return string.Equals(candidateStem, requestedStem, StringComparison.OrdinalIgnoreCase)
                || string.Equals(requestedStem, processName, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(candidateStem, processName, StringComparison.OrdinalIgnoreCase);
        }

        private static IntPtr OpenModuleSnapshot(int processId)
        {
            const uint flags = ModuleNativeMethods.SnapModule | ModuleNativeMethods.SnapModule32;

            // ERROR_BAD_LENGTH significa que o snapshot ainda estava sendo montado.
            for (int attempt = 0; attempt < SnapshotAttempts; attempt++)
            {
                IntPtr snapshot = ModuleNativeMethods.CreateToolhelp32Snapshot(flags, processId);

                if (snapshot != ModuleNativeMethods.InvalidHandle)
                    return snapshot;

                if (Marshal.GetLastWin32Error() != ModuleNativeMethods.ErrorBadLength)
                    break;

                Thread.Sleep(SnapshotRetryDelayMilliseconds);
            }

            return ModuleNativeMethods.InvalidHandle;
        }

        private static RunningProcess? Describe(Process process)
        {
            try
            {
                if (process.Id <= 0 || string.IsNullOrWhiteSpace(process.ProcessName))
                    return null;

                using SafeProcessHandle handle = ProcessNativeMethods.OpenProcess(
                    ProcessAccessRights.QueryLimitedInformation,
                    false,
                    process.Id);

                return new RunningProcess(
                    process.Id,
                    process.ProcessName,
                    handle.IsInvalid ? null : ReadImagePath(handle),
                    ReadWindowTitle(process),
                    ReadMemory(process),
                    handle.IsInvalid ? ProcessArchitecture.Unknown : ReadArchitecture(handle));
            }
            catch (Exception)
            {
                // Um processo pode terminar entre a enumeração e a consulta.
                return null;
            }
        }

        private static string? ReadImagePath(SafeProcessHandle handle)
        {
            var buffer = new StringBuilder(MaxPathLength);
            uint size = MaxPathLength;

            return ProcessNativeMethods.QueryFullProcessImageName(handle, 0, buffer, ref size)
                ? buffer.ToString()
                : null;
        }

        private static ProcessArchitecture ReadArchitecture(SafeProcessHandle handle)
        {
            if (!ProcessNativeMethods.IsWow64Process2(handle, out ushort processMachine, out ushort nativeMachine))
                return ProcessArchitecture.Unknown;

            // Fora do WOW64 o processo é nativo, então quem manda é a arquitetura da máquina.
            ushort machine = processMachine == MachineUnknown ? nativeMachine : processMachine;

            return machine switch
            {
                MachineI386 => ProcessArchitecture.X86,
                MachineAmd64 => ProcessArchitecture.X64,
                MachineArm64 => ProcessArchitecture.Arm64,
                _ => ProcessArchitecture.Unknown,
            };
        }

        private static string? ReadWindowTitle(Process process)
        {
            try
            {
                return string.IsNullOrWhiteSpace(process.MainWindowTitle) ? null : process.MainWindowTitle;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static long ReadMemory(Process process)
        {
            try
            {
                return process.WorkingSet64;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static void DisposeAll(Process[] processes)
        {
            foreach (Process process in processes)
                process.Dispose();
        }
    }
}
