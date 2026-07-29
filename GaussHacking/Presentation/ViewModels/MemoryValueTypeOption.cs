using System.Collections.Generic;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Opção do seletor de tipo, com o mesmo vocabulário do Cheat Engine.</summary>
    public sealed record MemoryValueTypeOption(MemoryValueType Type, string Label)
    {
        public static IReadOnlyList<MemoryValueTypeOption> All { get; } = new[]
        {
            new MemoryValueTypeOption(MemoryValueType.Int32, "4 bytes (int)"),
            new MemoryValueTypeOption(MemoryValueType.Float, "Float"),
            new MemoryValueTypeOption(MemoryValueType.Double, "Double"),
            new MemoryValueTypeOption(MemoryValueType.Int64, "8 bytes (long)"),
            new MemoryValueTypeOption(MemoryValueType.Int16, "2 bytes (short)"),
            new MemoryValueTypeOption(MemoryValueType.Byte, "1 byte"),
            new MemoryValueTypeOption(MemoryValueType.StringUtf8, "Texto (UTF-8)"),
            new MemoryValueTypeOption(MemoryValueType.StringUtf16, "Texto (UTF-16)"),
        };

        public static MemoryValueTypeOption Default => All[0];

        public static MemoryValueTypeOption For(MemoryValueType type)
        {
            foreach (MemoryValueTypeOption option in All)
            {
                if (option.Type == type)
                    return option;
            }

            return Default;
        }

        public override string ToString() => Label;
    }
}
