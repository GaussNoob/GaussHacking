using System;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Domain.Entities
{
    /// <summary>
    /// Um valor gravado em um ponto fixo da memória do jogo, salvo para reaplicar depois.
    /// Ponteiro e valor ficam em forma textual: o ponteiro para preservar expressões
    /// relativas a módulo, e o valor para aceitar qualquer tipo sem uma coluna por tipo.
    /// </summary>
    public sealed class Cheat
    {
        private Cheat()
        {
            Name = string.Empty;
            Pointer = string.Empty;
            RawValue = string.Empty;
        }

        public Guid Id { get; private set; }

        public Guid GameId { get; private set; }

        public string Name { get; private set; }

        public string Pointer { get; private set; }

        public MemoryValueType ValueType { get; private set; }

        public string RawValue { get; private set; }

        /// <summary>Reconstrói o ponteiro salvo; falha se o registro estiver corrompido.</summary>
        public bool TryGetPointer(out MemoryPointer pointer) =>
            MemoryPointer.TryParse(Pointer, out pointer);

        /// <summary>Reconstrói o valor salvo com o tipo em que ele foi criado.</summary>
        public bool TryGetValue(out MemoryValue value) =>
            MemoryValue.TryFromStorageString(RawValue, ValueType, out value);

        internal static Cheat Create(Guid gameId, string name, MemoryPointer pointer, MemoryValue value)
        {
            var cheat = new Cheat
            {
                Id = Guid.NewGuid(),
                GameId = gameId,
            };

            cheat.Update(name, pointer, value);
            return cheat;
        }

        /// <summary>
        /// Regrava os campos editáveis mantendo o mesmo identificador, para que o cheat
        /// corrigido continue sendo o mesmo registro salvo.
        /// </summary>
        internal void Update(string name, MemoryPointer pointer, MemoryValue value)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("O nome do cheat é obrigatório.", nameof(name));

            Name = name.Trim();
            Pointer = pointer.ToString();
            ValueType = value.Type;
            RawValue = value.ToStorageString();
        }
    }
}
