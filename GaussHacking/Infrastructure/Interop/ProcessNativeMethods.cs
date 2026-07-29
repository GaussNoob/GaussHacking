using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace GaussHacking.Infrastructure.Interop
{
    /// <summary>Funções de kernel32.dll usadas para ler e escrever na memória de outro processo.</summary>
    internal static class ProcessNativeMethods
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern SafeProcessHandle OpenProcess(
            ProcessAccessRights desiredAccess,
            [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
            int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool WriteProcessMemory(
            SafeProcessHandle process,
            IntPtr baseAddress,
            byte[] buffer,
            nuint size,
            out nuint bytesWritten);

        /// <summary>
        /// Caminho do executável do processo. Funciona sem elevação, diferente de
        /// <c>Process.MainModule</c>, que falha em boa parte dos processos do sistema.
        /// </summary>
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool QueryFullProcessImageName(
            SafeProcessHandle process,
            uint flags,
            StringBuilder imageName,
            ref uint size);

        /// <summary>
        /// Descobre se o processo roda sob WOW64. Quando <paramref name="processMachine"/> volta
        /// como <c>IMAGE_FILE_MACHINE_UNKNOWN</c> (0), o processo é nativo da máquina.
        /// </summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsWow64Process2(
            SafeProcessHandle process,
            out ushort processMachine,
            out ushort nativeMachine);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ReadProcessMemory(
            SafeProcessHandle process,
            IntPtr baseAddress,
            byte[] buffer,
            nuint size,
            out nuint bytesRead);
    }
}
