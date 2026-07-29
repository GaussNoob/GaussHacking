using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GaussHacking.Domain.ValueObjects
{
    /// <summary>
    /// Um valor tipado pronto para ir ou vir da memória do processo.
    /// Guarda os bytes já no layout que o jogo espera, junto com o tipo que os interpreta.
    /// </summary>
    public readonly record struct MemoryValue
    {
        /// <summary>Quanto ler quando o tipo é texto e o tamanho real é desconhecido.</summary>
        public const int DefaultStringReadLength = 64;

        private readonly byte[]? _bytes;

        private MemoryValue(MemoryValueType type, byte[] bytes)
        {
            Type = type;
            _bytes = bytes;
        }

        public MemoryValueType Type { get; }

        public ReadOnlySpan<byte> Bytes => _bytes ?? Array.Empty<byte>();

        public int Length => _bytes?.Length ?? 0;

        /// <summary>Quantos bytes o tipo ocupa, ou <c>null</c> para texto, que é variável.</summary>
        public static int? SizeOf(MemoryValueType type) => type switch
        {
            MemoryValueType.Byte => sizeof(byte),
            MemoryValueType.Int16 => sizeof(short),
            MemoryValueType.Int32 => sizeof(int),
            MemoryValueType.Int64 => sizeof(long),
            MemoryValueType.Float => sizeof(float),
            MemoryValueType.Double => sizeof(double),
            _ => null,
        };

        public static bool IsText(MemoryValueType type) =>
            type is MemoryValueType.StringUtf8 or MemoryValueType.StringUtf16;

        /// <summary>Quantos bytes ler para conseguir montar um valor deste tipo.</summary>
        public static int ReadLengthFor(MemoryValueType type) =>
            SizeOf(type) ?? DefaultStringReadLength;

        /// <summary>
        /// Bytes prontos para gravar. Texto ganha o terminador nulo, senão sobra o resto
        /// do texto antigo depois do novo, como acontece ao trocar "Vida" por "HP".
        /// </summary>
        public byte[] ToArray()
        {
            if (_bytes is null)
                return Array.Empty<byte>();

            if (!IsText(Type))
                return (byte[])_bytes.Clone();

            int terminatorSize = Type == MemoryValueType.StringUtf16 ? 2 : 1;
            byte[] payload = new byte[_bytes.Length + terminatorSize];
            _bytes.CopyTo(payload, 0);

            return payload;
        }

        /// <summary>Converte o texto digitado pelo usuário nos bytes do tipo escolhido.</summary>
        public static bool TryParse(string? text, MemoryValueType type, out MemoryValue value)
        {
            value = default;

            if (text is null)
                return false;

            if (IsText(type))
            {
                value = new MemoryValue(type, EncodingFor(type).GetBytes(text));
                return true;
            }

            string candidate = text.Trim();

            if (candidate.Length == 0)
                return false;

            byte[]? bytes = ParseNumber(candidate, type);

            if (bytes is null)
                return false;

            value = new MemoryValue(type, bytes);
            return true;
        }

        /// <summary>Interpreta bytes lidos da memória como um valor do tipo indicado.</summary>
        public static bool TryFromBytes(ReadOnlySpan<byte> bytes, MemoryValueType type, out MemoryValue value)
        {
            value = default;

            int? size = SizeOf(type);

            if (size is not null && bytes.Length < size)
                return false;

            byte[] payload = size is null
                ? TrimAtTerminator(bytes, type)
                : bytes[..size.Value].ToArray();

            value = new MemoryValue(type, payload);
            return true;
        }

        /// <summary>Texto legível do valor, no mesmo formato que o usuário digitaria.</summary>
        public string Format()
        {
            if (_bytes is null || _bytes.Length == 0)
                return string.Empty;

            return Type switch
            {
                MemoryValueType.Byte => _bytes[0].ToString(CultureInfo.CurrentCulture),
                MemoryValueType.Int16 => BitConverter.ToInt16(_bytes).ToString(CultureInfo.CurrentCulture),
                MemoryValueType.Int32 => BitConverter.ToInt32(_bytes).ToString(CultureInfo.CurrentCulture),
                MemoryValueType.Int64 => BitConverter.ToInt64(_bytes).ToString(CultureInfo.CurrentCulture),
                MemoryValueType.Float => BitConverter.ToSingle(_bytes).ToString("0.####", CultureInfo.CurrentCulture),
                MemoryValueType.Double => BitConverter.ToDouble(_bytes).ToString("0.########", CultureInfo.CurrentCulture),
                _ => EncodingFor(Type).GetString(_bytes),
            };
        }

        /// <summary>
        /// Forma neutra de cultura, usada para persistir o valor do cheat sem depender
        /// do separador decimal da máquina onde ele foi criado.
        /// </summary>
        public string ToStorageString()
        {
            if (_bytes is null || _bytes.Length == 0)
                return string.Empty;

            return Type switch
            {
                MemoryValueType.Float => BitConverter.ToSingle(_bytes).ToString("R", CultureInfo.InvariantCulture),
                MemoryValueType.Double => BitConverter.ToDouble(_bytes).ToString("R", CultureInfo.InvariantCulture),
                _ when IsText(Type) => EncodingFor(Type).GetString(_bytes),
                _ => Format(),
            };
        }

        /// <summary>Reconstrói o valor a partir da forma persistida.</summary>
        public static bool TryFromStorageString(string? stored, MemoryValueType type, out MemoryValue value)
        {
            if (IsText(type))
                return TryParse(stored, type, out value);

            value = default;

            if (string.IsNullOrWhiteSpace(stored))
                return false;

            byte[]? bytes = ParseNumber(stored.Trim(), type, CultureInfo.InvariantCulture);

            if (bytes is null)
                return false;

            value = new MemoryValue(type, bytes);
            return true;
        }

        private static byte[]? ParseNumber(string text, MemoryValueType type, CultureInfo? culture = null)
        {
            IFormatProvider numberFormat = culture ?? CultureInfo.CurrentCulture;
            IFormatProvider integerFormat = CultureInfo.InvariantCulture;

            return type switch
            {
                MemoryValueType.Byte =>
                    byte.TryParse(text, NumberStyles.Integer, integerFormat, out byte parsed)
                        ? new[] { parsed }
                        : null,

                MemoryValueType.Int16 =>
                    short.TryParse(text, NumberStyles.Integer, integerFormat, out short parsed)
                        ? BitConverter.GetBytes(parsed)
                        : null,

                MemoryValueType.Int32 =>
                    int.TryParse(text, NumberStyles.Integer, integerFormat, out int parsed)
                        ? BitConverter.GetBytes(parsed)
                        : null,

                MemoryValueType.Int64 =>
                    long.TryParse(text, NumberStyles.Integer, integerFormat, out long parsed)
                        ? BitConverter.GetBytes(parsed)
                        : null,

                MemoryValueType.Float =>
                    TryParseDecimalNumber(text, numberFormat, out double parsed)
                        ? BitConverter.GetBytes((float)parsed)
                        : null,

                MemoryValueType.Double =>
                    TryParseDecimalNumber(text, numberFormat, out double parsed)
                        ? BitConverter.GetBytes(parsed)
                        : null,

                _ => null,
            };
        }

        /// <summary>Aceita vírgula ou ponto como separador decimal.</summary>
        private static bool TryParseDecimalNumber(string text, IFormatProvider format, out double value) =>
            double.TryParse(text, NumberStyles.Float, format, out value)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            || double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        /// <summary>Corta o texto no primeiro terminador nulo, como fazem as strings em C.</summary>
        private static byte[] TrimAtTerminator(ReadOnlySpan<byte> bytes, MemoryValueType type)
        {
            int step = type == MemoryValueType.StringUtf16 ? 2 : 1;

            for (int index = 0; index + step <= bytes.Length; index += step)
            {
                bool isTerminator = bytes.Slice(index, step).ToArray().All(value => value == 0);

                if (isTerminator)
                    return bytes[..index].ToArray();
            }

            return bytes.ToArray();
        }

        private static Encoding EncodingFor(MemoryValueType type) =>
            type == MemoryValueType.StringUtf16 ? Encoding.Unicode : Encoding.UTF8;
    }
}
