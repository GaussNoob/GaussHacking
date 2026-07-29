using System;
using System.Globalization;
using System.Linq;
using System.Text;
using GaussHacking.Application.Trainers;

namespace GaussHacking.Infrastructure.Trainers
{
    /// <summary>
    /// Escreve o projeto C# do trainer. O binário gerado é autossuficiente: ele repete
    /// a lógica mínima de leitura de ponteiro e escrita em memória para não depender
    /// de nenhuma biblioteca do GaussHacking.
    /// </summary>
    internal static class TrainerSourceWriter
    {
        public static string BuildProjectFile(string assemblyName, bool selfContained) =>
            ProjectTemplate
                .Replace("__ASSEMBLY_NAME__", assemblyName, StringComparison.Ordinal)
                .Replace("__SELF_CONTAINED__", selfContained ? "true" : "false", StringComparison.Ordinal);

        public static string BuildProgramFile(TrainerBlueprint blueprint) =>
            ProgramTemplate
                .Replace("__GAME_NAME__", Escape(blueprint.GameName), StringComparison.Ordinal)
                .Replace("__PROCESS_NAME__", Escape(blueprint.ProcessName), StringComparison.Ordinal)
                .Replace("__MODULE_NAME__", Escape(blueprint.ModuleName), StringComparison.Ordinal)
                .Replace("__CHEATS__", BuildCheatTable(blueprint), StringComparison.Ordinal);

        private static string BuildCheatTable(TrainerBlueprint blueprint)
        {
            var builder = new StringBuilder();

            foreach (TrainerCheat cheat in blueprint.Cheats)
            {
                builder.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "            new Cheat(\"{0}\", \"{1}\", new byte[] {{ {2} }}, \"{3}\"),",
                    Escape(cheat.Name),
                    Escape(cheat.Pointer),
                    FormatBytes(cheat.Bytes),
                    Escape(cheat.ValueLabel)));
            }

            return builder.ToString().TrimEnd();
        }

        private static string FormatBytes(byte[] bytes) =>
            string.Join(", ", bytes.Select(value => value.ToString(CultureInfo.InvariantCulture)));

        /// <summary>Deixa o texto seguro para virar um literal C# de aspas duplas.</summary>
        private static string Escape(string value) =>
            value
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\"", "\\\"", StringComparison.Ordinal)
                .Replace("\r", string.Empty, StringComparison.Ordinal)
                .Replace("\n", " ", StringComparison.Ordinal);

        private const string ProjectTemplate = """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <AssemblyName>__ASSEMBLY_NAME__</AssemblyName>
    <RootNamespace>GaussHackingTrainer</RootNamespace>
    <PlatformTarget>x64</PlatformTarget>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <SelfContained>__SELF_CONTAINED__</SelfContained>
    <PublishSingleFile>true</PublishSingleFile>
    <InvariantGlobalization>true</InvariantGlobalization>
    <SatelliteResourceLanguages>en</SatelliteResourceLanguages>
    <!-- A compressão do single file só é permitida quando o runtime vai embutido. -->
    <EnableCompressionInSingleFile Condition="'$(SelfContained)' == 'true'">true</EnableCompressionInSingleFile>
    <GenerateDocumentationFile>false</GenerateDocumentationFile>
  </PropertyGroup>
</Project>
""";

        private const string ProgramTemplate = """
// Trainer gerado pelo GaussHacking. Para mudar os cheats, gere o binário de novo.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace GaussHackingTrainer
{
    internal sealed record Cheat(string Name, string Pointer, byte[] Bytes, string ValueLabel);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct ModuleEntry32
    {
        public uint Size;
        public uint ModuleId;
        public uint ProcessId;
        public uint GlobalUsageCount;
        public uint ProcessUsageCount;
        public IntPtr BaseAddress;
        public uint BaseSize;
        public IntPtr Handle;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string ModuleName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string ExecutablePath;
    }

    internal static class Program
    {
        private const string GameName = "__GAME_NAME__";
        private const string ProcessName = "__PROCESS_NAME__";
        private const string ModuleName = "__MODULE_NAME__";
        private const int LoopIntervalMilliseconds = 250;

        private static readonly Cheat[] Cheats =
        {
__CHEATS__
        };

        private static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            WriteHeader();

            if (HasFlag(args, "--help"))
            {
                WriteHelp();
                return 0;
            }

            if (HasFlag(args, "--loop"))
                return RunLoop();

            if (HasFlag(args, "--all"))
                return ApplyAll() ? 0 : 1;

            return RunInteractive();
        }

        private static void WriteHeader()
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine();
            Console.WriteLine("  " + GameName + " - trainer");
            Console.ResetColor();
            Console.WriteLine("  processo alvo: " + ProcessName);
            Console.WriteLine();
        }

        private static void WriteHelp()
        {
            Console.WriteLine("  Uso:");
            Console.WriteLine("    --all     aplica todos os cheats uma vez e sai");
            Console.WriteLine("    --loop    reaplica todos continuamente (ctrl+c para parar)");
            Console.WriteLine("    --help    mostra esta ajuda");
            Console.WriteLine();
        }

        private static void WriteMenu()
        {
            for (int index = 0; index < Cheats.Length; index++)
            {
                Cheat cheat = Cheats[index];
                Console.WriteLine("  [" + (index + 1) + "] " + cheat.Name);
                Console.WriteLine("      " + cheat.Pointer + " = " + cheat.ValueLabel);
            }

            Console.WriteLine();
            Console.WriteLine("  numero = aplicar | a = aplicar todos | l = repetir | s = sair");
        }

        private static int RunInteractive()
        {
            while (true)
            {
                WriteMenu();
                Console.Write("  > ");
                string? input = Console.ReadLine()?.Trim();
                Console.WriteLine();

                if (string.IsNullOrEmpty(input) || input.Equals("s", StringComparison.OrdinalIgnoreCase))
                    return 0;

                if (input.Equals("a", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyAll();
                }
                else if (input.Equals("l", StringComparison.OrdinalIgnoreCase))
                {
                    RunLoop();
                }
                else if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int choice)
                    && choice >= 1
                    && choice <= Cheats.Length)
                {
                    Apply(Cheats[choice - 1]);
                }
                else
                {
                    WriteError("Opcao invalida.");
                }

                Console.WriteLine();
            }
        }

        private static int RunLoop()
        {
            Console.WriteLine("  Reaplicando a cada " + LoopIntervalMilliseconds + " ms. Ctrl+C para parar.");
            Console.WriteLine();

            using var stop = new ManualResetEventSlim(false);

            Console.CancelKeyPress += (sender, eventArgs) =>
            {
                eventArgs.Cancel = true;
                stop.Set();
            };

            while (!stop.IsSet)
            {
                foreach (Cheat cheat in Cheats)
                    TryWrite(cheat, out _);

                stop.Wait(LoopIntervalMilliseconds);
            }

            Console.WriteLine();
            Console.WriteLine("  Parado.");
            return 0;
        }

        private static bool ApplyAll()
        {
            bool allSucceeded = true;

            foreach (Cheat cheat in Cheats)
                allSucceeded &= Apply(cheat);

            return allSucceeded;
        }

        private static bool Apply(Cheat cheat)
        {
            if (TryWrite(cheat, out string message))
            {
                WriteSuccess(cheat.Name + ": " + message);
                return true;
            }

            WriteError(cheat.Name + ": " + message);
            return false;
        }

        private static bool TryWrite(Cheat cheat, out string message)
        {
            Process[] processes = Process.GetProcessesByName(ProcessName);

            try
            {
                if (processes.Length == 0)
                {
                    message = "o processo \"" + ProcessName + "\" nao esta em execucao.";
                    return false;
                }

                if (!TryResolve(processes[0], cheat.Pointer, out long address, out message))
                    return false;

                return TryWriteBytes(processes[0].Id, address, cheat.Bytes, out message);
            }
            catch (Exception exception)
            {
                message = exception.Message;
                return false;
            }
            finally
            {
                foreach (Process process in processes)
                    process.Dispose();
            }
        }

        /// Resolve a forma canonica gerada pelo GaussHacking: uma base
        /// ("modulo.exe+0x1A2B" ou "abs:0x7FF...") envolvida por zero ou mais niveis de
        /// dereferencia, cada um no formato "[base]+0xOFFSET".
        private static bool TryResolve(Process process, string pointer, out long address, out string message)
        {
            address = 0;
            message = string.Empty;

            string text = pointer.Trim();
            var offsets = new System.Collections.Generic.List<long>();

            // Descasca os colchetes de fora para dentro, guardando o offset de cada nivel.
            while (text.Length > 0 && text[0] == '[')
            {
                int close = FindMatchingBracket(text);

                if (close < 0)
                {
                    message = "ponteiro invalido: " + pointer;
                    return false;
                }

                string tail = text.Substring(close + 1).Trim();
                long levelOffset = 0;

                if (tail.StartsWith("+", StringComparison.Ordinal) && !TryParseNumber(tail.Substring(1), out levelOffset))
                {
                    message = "offset invalido em: " + pointer;
                    return false;
                }

                offsets.Insert(0, levelOffset);
                text = text.Substring(1, close - 1).Trim();
            }

            if (!TryResolveBase(process, text, out address, out message))
                return false;

            int pointerSize = GetPointerSize(process);

            for (int level = 0; level < offsets.Count; level++)
            {
                if (!TryReadPointer(process.Id, address, pointerSize, out long target))
                {
                    message = "falha ao ler o ponteiro do nivel " + (level + 1) + " em 0x" + address.ToString("X", CultureInfo.InvariantCulture) + ".";
                    return false;
                }

                address = target + offsets[level];
            }

            return true;
        }

        private static int FindMatchingBracket(string text)
        {
            int depth = 0;

            for (int index = 0; index < text.Length; index++)
            {
                if (text[index] == '[')
                    depth++;
                else if (text[index] == ']' && --depth == 0)
                    return index;
            }

            return -1;
        }

        private static bool TryResolveBase(Process process, string text, out long address, out string message)
        {
            address = 0;
            message = string.Empty;

            bool isAbsolute = text.StartsWith("abs:", StringComparison.OrdinalIgnoreCase);

            if (isAbsolute)
                text = text.Substring(4);

            string module = ModuleName;
            string offsetText = text;
            int separator = text.IndexOf('+');

            if (separator >= 0)
            {
                string left = text.Substring(0, separator).Trim();
                offsetText = text.Substring(separator + 1).Trim();

                if (left.Length > 0)
                    module = left;
            }

            if (!TryParseNumber(offsetText, out long offset))
            {
                message = "ponteiro invalido: " + text;
                return false;
            }

            if (isAbsolute)
            {
                address = offset;
                return true;
            }

            long? moduleBase = TryGetModuleBase(process, module);

            if (moduleBase is null)
            {
                message = "modulo \"" + module + "\" nao encontrado no processo.";
                return false;
            }

            address = moduleBase.Value + offset;
            return true;
        }

        /// Jogos de 32 bits guardam ponteiros de 4 bytes, os de 64 bits de 8 bytes.
        private static int GetPointerSize(Process process)
        {
            const uint QueryLimitedInformation = 0x1000;

            IntPtr handle = OpenProcess(QueryLimitedInformation, false, process.Id);

            if (handle == IntPtr.Zero)
                return IntPtr.Size;

            try
            {
                if (!IsWow64Process2(handle, out ushort processMachine, out ushort _))
                    return IntPtr.Size;

                // Fora do WOW64 (valor 0) o processo e nativo da maquina.
                return processMachine == 0 ? 8 : 4;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        private static bool TryReadPointer(int processId, long address, int pointerSize, out long target)
        {
            const uint VirtualMemoryRead = 0x0010;
            const uint QueryInformation = 0x0400;

            target = 0;
            IntPtr handle = OpenProcess(VirtualMemoryRead | QueryInformation, false, processId);

            if (handle == IntPtr.Zero)
                return false;

            try
            {
                byte[] buffer = new byte[pointerSize];
                bool read = ReadProcessMemory(handle, new IntPtr(address), buffer, (nuint)pointerSize, out nuint bytesRead);

                if (!read || bytesRead != (nuint)pointerSize)
                    return false;

                target = pointerSize == 4 ? BitConverter.ToUInt32(buffer, 0) : BitConverter.ToInt64(buffer, 0);
                return true;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        /// Usa ToolHelp32 porque Process.Modules nao enumera os modulos de 32 bits de um
        /// jogo em WOW64 quando quem pergunta e um processo de 64 bits.
        private static long? TryGetModuleBase(Process process, string moduleName)
        {
            const uint SnapModule = 0x00000008;
            const uint SnapModule32 = 0x00000010;

            IntPtr snapshot = CreateToolhelp32Snapshot(SnapModule | SnapModule32, process.Id);

            if (snapshot == new IntPtr(-1))
                return null;

            try
            {
                var entry = new ModuleEntry32();
                entry.Size = (uint)Marshal.SizeOf<ModuleEntry32>();

                if (!Module32FirstW(snapshot, ref entry))
                    return null;

                string requested = System.IO.Path.GetFileNameWithoutExtension(moduleName);

                do
                {
                    string current = System.IO.Path.GetFileNameWithoutExtension(entry.ModuleName);

                    if (string.Equals(current, requested, StringComparison.OrdinalIgnoreCase))
                        return entry.BaseAddress.ToInt64();
                }
                while (Module32NextW(snapshot, ref entry));

                return null;
            }
            finally
            {
                CloseHandle(snapshot);
            }
        }

        private static bool TryParseNumber(string text, out long value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string digits = text.Trim();
            NumberStyles styles = NumberStyles.Integer;

            if (digits.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                digits = digits.Substring(2);
                styles = NumberStyles.HexNumber;
            }

            if (!ulong.TryParse(digits, styles, CultureInfo.InvariantCulture, out ulong parsed) || parsed > long.MaxValue)
                return false;

            value = (long)parsed;
            return true;
        }

        private static bool TryWriteBytes(int processId, long address, byte[] buffer, out string message)
        {
            const uint VirtualMemoryOperation = 0x0008;
            const uint VirtualMemoryWrite = 0x0020;

            IntPtr handle = OpenProcess(VirtualMemoryWrite | VirtualMemoryOperation, false, processId);

            if (handle == IntPtr.Zero)
            {
                message = "nao foi possivel abrir o processo (erro Win32 " + Marshal.GetLastWin32Error() + "). Tente executar como administrador.";
                return false;
            }

            try
            {
                bool written = WriteProcessMemory(handle, new IntPtr(address), buffer, (nuint)buffer.Length, out nuint bytesWritten);

                if (!written || bytesWritten != (nuint)buffer.Length)
                {
                    message = "falha ao gravar (erro Win32 " + Marshal.GetLastWin32Error() + ").";
                    return false;
                }

                message = "gravado em 0x" + address.ToString("X", CultureInfo.InvariantCulture) + ".";
                return true;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        private static bool HasFlag(string[] args, string flag) =>
            args.Any(argument => string.Equals(argument, flag, StringComparison.OrdinalIgnoreCase));

        private static void WriteSuccess(string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("  ok  " + message);
            Console.ResetColor();
        }

        private static void WriteError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  --  " + message);
            Console.ResetColor();
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool WriteProcessMemory(IntPtr process, IntPtr baseAddress, byte[] buffer, nuint size, out nuint bytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReadProcessMemory(IntPtr process, IntPtr baseAddress, byte[] buffer, nuint size, out nuint bytesRead);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWow64Process2(IntPtr process, out ushort processMachine, out ushort nativeMachine);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint flags, int processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Module32FirstW(IntPtr snapshot, ref ModuleEntry32 entry);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Module32NextW(IntPtr snapshot, ref ModuleEntry32 entry);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);
    }
}
""";
    }
}
