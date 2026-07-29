using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GaussHacking.Domain.ValueObjects
{
    /// <summary>
    /// Onde escrever na memória do jogo, na mesma notação do Cheat Engine.
    /// <para>Colchetes significam "leia o ponteiro guardado aqui":</para>
    /// <list type="bullet">
    ///   <item><c>ac_client.exe + 0x0017E0A8</c> — endereço estático dentro do módulo;</item>
    ///   <item><c>[ac_client.exe + 0x0017E0A8] + 0xEC</c> — lê o ponteiro do LocalPlayer
    ///         e soma o offset do campo, que é o caso comum de vida e munição;</item>
    ///   <item><c>[[ac_client.exe + 0x0017E0A8] + 0x10] + 0xEC</c> — cadeia de vários níveis;</item>
    ///   <item><c>0x0017E0A8</c> — só o offset, relativo ao módulo do jogo;</item>
    ///   <item><c>abs:0x7FF6A1B2C3D4</c> — endereço absoluto desta execução.</item>
    /// </list>
    /// A base é sempre relativa ao módulo por padrão porque o ASLR carrega o jogo em um
    /// endereço diferente a cada partida.
    /// </summary>
    public readonly record struct MemoryPointer
    {
        private const string HexPrefix = "0x";
        private const string AbsolutePrefix = "abs:";
        private const char OffsetSeparator = '+';
        private const char DereferenceOpen = '[';
        private const char DereferenceClose = ']';

        /// <summary>Maior endereço de modo usuário no Windows x64.</summary>
        private const ulong MaxUserModeAddress = 0x7FFF_FFFF_FFFF;

        /// <summary>Impede que uma expressão maliciosa ou errada gere uma cadeia sem fim.</summary>
        private const int MaxDereferenceLevels = 8;

        private readonly long[]? _offsets;

        private MemoryPointer(string? module, bool isAbsoluteBase, long baseOffset, long[]? offsets)
        {
            Module = module;
            IsAbsoluteBase = isAbsoluteBase;
            BaseOffset = baseOffset;
            _offsets = offsets;
        }

        /// <summary>Módulo de referência, ou <c>null</c> quando é o módulo principal do processo.</summary>
        public string? Module { get; }

        /// <summary>Quando verdadeiro, <see cref="BaseOffset"/> já é o endereço final da base.</summary>
        public bool IsAbsoluteBase { get; }

        /// <summary>Deslocamento da base dentro do módulo, ou o endereço absoluto.</summary>
        public long BaseOffset { get; }

        /// <summary>
        /// Deslocamentos aplicados depois de cada dereferência. Vazio significa endereço
        /// estático, sem nenhuma leitura intermediária.
        /// </summary>
        public IReadOnlyList<long> Offsets => _offsets ?? Array.Empty<long>();

        public bool IsModuleRelative => !IsAbsoluteBase;

        public bool HasDereferences => Offsets.Count > 0;

        public static bool TryParse(string? text, out MemoryPointer pointer)
        {
            pointer = default;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string expression = RemoveWhitespace(text);

            return expression.Length != 0 && TryParseExpression(expression, out pointer);
        }

        /// <summary>
        /// Comparação estrutural: o registro gerado compararia o vetor de offsets por
        /// referência, o que faria dois ponteiros iguais parecerem diferentes.
        /// </summary>
        public bool Equals(MemoryPointer other) =>
            IsAbsoluteBase == other.IsAbsoluteBase
            && BaseOffset == other.BaseOffset
            && string.Equals(Module, other.Module, StringComparison.OrdinalIgnoreCase)
            && Offsets.SequenceEqual(other.Offsets);

        public override int GetHashCode()
        {
            var hash = new HashCode();

            hash.Add(IsAbsoluteBase);
            hash.Add(BaseOffset);
            hash.Add(Module, StringComparer.OrdinalIgnoreCase);

            foreach (long offset in Offsets)
                hash.Add(offset);

            return hash.ToHashCode();
        }

        /// <summary>
        /// Preenche o módulo principal quando o usuário informou só o offset, para que o
        /// ponteiro salvo continue legível fora do contexto em que foi criado.
        /// </summary>
        public MemoryPointer WithDefaultModule(string moduleName)
        {
            if (IsAbsoluteBase || !string.IsNullOrWhiteSpace(Module) || string.IsNullOrWhiteSpace(moduleName))
                return this;

            return new MemoryPointer(moduleName.Trim(), IsAbsoluteBase, BaseOffset, _offsets);
        }

        /// <summary>Endereço de onde a cadeia começa, antes de qualquer dereferência.</summary>
        public bool TryResolveBase(long moduleBaseAddress, out long address)
        {
            address = 0;

            if (IsAbsoluteBase)
            {
                address = BaseOffset;
                return IsUserModeAddress(address);
            }

            if (moduleBaseAddress <= 0)
                return false;

            try
            {
                address = checked(moduleBaseAddress + BaseOffset);
            }
            catch (OverflowException)
            {
                return false;
            }

            return IsUserModeAddress(address);
        }

        public static bool IsUserModeAddress(long address) =>
            address > 0 && (ulong)address <= MaxUserModeAddress;

        /// <summary>Forma canônica, que volta a ser aceita por <see cref="TryParse"/>.</summary>
        public override string ToString()
        {
            string text = IsAbsoluteBase
                ? $"{AbsolutePrefix}{HexPrefix}{BaseOffset:X}"
                : $"{Module}{OffsetSeparator}{HexPrefix}{BaseOffset:X}";

            foreach (long offset in Offsets)
                text = $"{DereferenceOpen}{text}{DereferenceClose}{OffsetSeparator}{HexPrefix}{offset:X}";

            return text;
        }

        private static string RemoveWhitespace(string text) =>
            new(text.Where(character => !char.IsWhiteSpace(character)).ToArray());

        /// <summary>
        /// Analisa <c>termo ('+' termo)*</c>. O primeiro termo define a base — podendo ser
        /// uma dereferência entre colchetes — e os demais são somados a ela.
        /// </summary>
        private static bool TryParseExpression(string expression, out MemoryPointer pointer)
        {
            pointer = default;

            IReadOnlyList<string>? terms = SplitTopLevel(expression);

            if (terms is null || terms.Count == 0)
                return false;

            if (!TryParseTrailingOffsets(terms, out long addedOffset, out string? module))
                return false;

            string head = terms[0];

            if (IsDereference(head))
            {
                if (module is not null)
                    return false;

                if (!TryParseExpression(head[1..^1], out MemoryPointer inner))
                    return false;

                return TryAppendDereference(inner, addedOffset, out pointer);
            }

            return TryBuildBase(head, module, addedOffset, out pointer);
        }

        /// <summary>Soma os termos depois do primeiro; um deles pode ser o nome do módulo.</summary>
        private static bool TryParseTrailingOffsets(
            IReadOnlyList<string> terms,
            out long addedOffset,
            out string? module)
        {
            addedOffset = 0;
            module = null;

            for (int index = 1; index < terms.Count; index++)
            {
                string term = terms[index];

                if (TryParseNumber(term, out long value))
                {
                    addedOffset += value;
                    continue;
                }

                // "ac_client.exe" pode aparecer depois de um "+", mas só uma vez.
                if (module is not null || IsDereference(term) || !IsModuleName(term))
                    return false;

                module = term;
            }

            return true;
        }

        private static bool TryBuildBase(
            string head,
            string? trailingModule,
            long addedOffset,
            out MemoryPointer pointer)
        {
            pointer = default;

            bool isAbsolute = head.StartsWith(AbsolutePrefix, StringComparison.OrdinalIgnoreCase);
            string leaf = isAbsolute ? head[AbsolutePrefix.Length..] : head;

            if (TryParseNumber(leaf, out long headValue))
            {
                long total = headValue + addedOffset;

                if (isAbsolute && !IsUserModeAddress(total))
                    return false;

                pointer = new MemoryPointer(trailingModule, isAbsolute, total, null);
                return true;
            }

            if (isAbsolute || trailingModule is not null || !IsModuleName(leaf))
                return false;

            pointer = new MemoryPointer(leaf, isAbsoluteBase: false, addedOffset, null);
            return true;
        }

        private static bool TryAppendDereference(MemoryPointer inner, long offset, out MemoryPointer pointer)
        {
            pointer = default;

            if (inner.Offsets.Count >= MaxDereferenceLevels)
                return false;

            long[] offsets = new long[inner.Offsets.Count + 1];

            for (int index = 0; index < inner.Offsets.Count; index++)
                offsets[index] = inner.Offsets[index];

            offsets[^1] = offset;

            pointer = new MemoryPointer(inner.Module, inner.IsAbsoluteBase, inner.BaseOffset, offsets);
            return true;
        }

        /// <summary>Quebra em '+' ignorando os que estão dentro de colchetes.</summary>
        private static IReadOnlyList<string>? SplitTopLevel(string expression)
        {
            var terms = new List<string>();
            var current = new StringBuilder();
            int depth = 0;

            foreach (char character in expression)
            {
                switch (character)
                {
                    case DereferenceOpen:
                        depth++;
                        current.Append(character);
                        break;

                    case DereferenceClose:
                        depth--;

                        if (depth < 0)
                            return null;

                        current.Append(character);
                        break;

                    case OffsetSeparator when depth == 0:
                        if (current.Length == 0)
                            return null;

                        terms.Add(current.ToString());
                        current.Clear();
                        break;

                    default:
                        current.Append(character);
                        break;
                }
            }

            if (depth != 0 || current.Length == 0)
                return null;

            terms.Add(current.ToString());
            return terms;
        }

        private static bool IsDereference(string term) =>
            term.Length >= 2
            && term[0] == DereferenceOpen
            && term[^1] == DereferenceClose
            && SplitTopLevel(term[1..^1]) is not null;

        private static bool IsModuleName(string term) =>
            term.Length > 0
            && term.All(character =>
                char.IsLetterOrDigit(character)
                || character is '.' or '_' or '-');

        /// <summary>
        /// Lê o número como <c>ulong</c> para aceitar os 16 dígitos hexadecimais de um
        /// endereço de 64 bits sem estourar o sinal de <c>long</c>.
        /// </summary>
        private static bool TryParseNumber(string text, out long value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string digits = text;
            NumberStyles styles = NumberStyles.Integer;

            if (digits.StartsWith(HexPrefix, StringComparison.OrdinalIgnoreCase))
            {
                digits = digits[HexPrefix.Length..];
                styles = NumberStyles.HexNumber;
            }

            if (digits.Length == 0)
                return false;

            if (!ulong.TryParse(digits, styles, CultureInfo.InvariantCulture, out ulong parsed) || parsed > long.MaxValue)
                return false;

            value = (long)parsed;
            return true;
        }
    }
}
