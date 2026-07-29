namespace GaussHacking.Domain.ValueObjects
{
    /// <summary>Tamanho de ponteiro do executável, lido do cabeçalho PE.</summary>
    public enum ProcessArchitecture
    {
        Unknown = 0,
        X86 = 1,
        X64 = 2,
        Arm64 = 3,
    }
}
