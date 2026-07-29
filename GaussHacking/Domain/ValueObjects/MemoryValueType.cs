namespace GaussHacking.Domain.ValueObjects
{
    /// <summary>
    /// Tipos aceitos ao ler e gravar na memória, equivalentes ao "Value Type" do Cheat Engine.
    /// </summary>
    public enum MemoryValueType
    {
        Byte = 0,
        Int16 = 1,
        Int32 = 2,
        Int64 = 3,
        Float = 4,
        Double = 5,
        StringUtf8 = 6,
        StringUtf16 = 7,
    }
}
