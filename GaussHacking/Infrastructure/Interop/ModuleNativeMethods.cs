using System;
using System.Runtime.InteropServices;

namespace GaussHacking.Infrastructure.Interop
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct ModuleEntry32
    {
        internal const int MaxModuleName = 256;
        internal const int MaxPath = 260;

        public uint Size;
        public uint ModuleId;
        public uint ProcessId;
        public uint GlobalUsageCount;
        public uint ProcessUsageCount;
        public IntPtr BaseAddress;
        public uint BaseSize;
        public IntPtr Handle;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxModuleName)]
        public string ModuleName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxPath)]
        public string ExecutablePath;
    }

    /// <summary>
    /// Enumeração de módulos pela API ToolHelp32.
    /// É a única que enumera os módulos de 32 bits de um jogo rodando sob WOW64 quando
    /// quem pergunta é um processo de 64 bits — caso em que <c>Process.Modules</c> falha.
    /// </summary>
    internal static class ModuleNativeMethods
    {
        internal const uint SnapModule = 0x00000008;
        internal const uint SnapModule32 = 0x00000010;

        /// <summary>O snapshot ainda está sendo montado; a documentação manda tentar de novo.</summary>
        internal const int ErrorBadLength = 24;

        internal static readonly IntPtr InvalidHandle = new(-1);

        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern IntPtr CreateToolhelp32Snapshot(uint flags, int processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "Module32FirstW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool Module32First(IntPtr snapshot, ref ModuleEntry32 entry);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "Module32NextW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool Module32Next(IntPtr snapshot, ref ModuleEntry32 entry);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool CloseHandle(IntPtr handle);
    }
}
