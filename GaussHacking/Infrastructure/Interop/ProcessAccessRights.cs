using System;

namespace GaussHacking.Infrastructure.Interop
{
    /// <summary>Direitos de acesso aceitos por <c>OpenProcess</c>.</summary>
    [Flags]
    internal enum ProcessAccessRights : uint
    {
        VirtualMemoryOperation = 0x0008,
        VirtualMemoryRead = 0x0010,
        VirtualMemoryWrite = 0x0020,
        QueryInformation = 0x0400,

        /// <summary>Basta para consultar caminho e arquitetura, e não exige elevação.</summary>
        QueryLimitedInformation = 0x1000,
    }
}
