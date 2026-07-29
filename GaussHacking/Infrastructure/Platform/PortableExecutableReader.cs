using System;
using System.IO;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Infrastructure.Platform
{
    /// <summary>
    /// Lê a arquitetura no cabeçalho PE do executável. Funciona com o jogo fechado,
    /// diferente das APIs que exigem um processo em execução.
    /// </summary>
    internal static class PortableExecutableReader
    {
        private const int DosHeaderPointerOffset = 0x3C;
        private const uint PeSignature = 0x0000_4550; // "PE\0\0"

        private const ushort MachineI386 = 0x014C;
        private const ushort MachineAmd64 = 0x8664;
        private const ushort MachineArm64 = 0xAA64;

        public static ProcessArchitecture ReadArchitecture(string executablePath)
        {
            try
            {
                using var stream = new FileStream(
                    executablePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite);

                using var reader = new BinaryReader(stream);

                if (stream.Length <= DosHeaderPointerOffset + sizeof(int))
                    return ProcessArchitecture.Unknown;

                stream.Seek(DosHeaderPointerOffset, SeekOrigin.Begin);
                int peHeaderOffset = reader.ReadInt32();

                if (peHeaderOffset <= 0 || peHeaderOffset + 6 > stream.Length)
                    return ProcessArchitecture.Unknown;

                stream.Seek(peHeaderOffset, SeekOrigin.Begin);

                if (reader.ReadUInt32() != PeSignature)
                    return ProcessArchitecture.Unknown;

                return reader.ReadUInt16() switch
                {
                    MachineI386 => ProcessArchitecture.X86,
                    MachineAmd64 => ProcessArchitecture.X64,
                    MachineArm64 => ProcessArchitecture.Arm64,
                    _ => ProcessArchitecture.Unknown,
                };
            }
            catch (Exception)
            {
                return ProcessArchitecture.Unknown;
            }
        }
    }
}
