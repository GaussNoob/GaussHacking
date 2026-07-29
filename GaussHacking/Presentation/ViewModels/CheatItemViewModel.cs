using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GaussHacking.Domain.Entities;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Presentation.ViewModels
{
    public sealed partial class CheatItemViewModel : ViewModelBase
    {
        private const string Unknown = "—";

        /// <summary>Valor lido da memória do jogo agora, ou o motivo de não ter sido possível.</summary>
        [ObservableProperty]
        private string _currentValue = Unknown;

        [ObservableProperty]
        private bool _isReadable;

        public CheatItemViewModel(Cheat cheat)
        {
            Id = cheat.Id;
            GameId = cheat.GameId;
            Name = cheat.Name;
            Pointer = cheat.Pointer;
            ValueType = cheat.ValueType;
            TargetValue = cheat.RawValue;
            TypeLabel = MemoryValueTypeOption.For(cheat.ValueType).Label;
        }

        public Guid Id { get; }

        public Guid GameId { get; }

        public string Name { get; }

        public string Pointer { get; }

        public MemoryValueType ValueType { get; }

        /// <summary>Valor que o cheat grava quando é aplicado.</summary>
        public string TargetValue { get; }

        public string TypeLabel { get; }

        public string Summary => $"{TypeLabel}  ·  alvo {TargetValue}";

        public void ReportCurrentValue(string value, bool readable)
        {
            CurrentValue = string.IsNullOrWhiteSpace(value) ? Unknown : value;
            IsReadable = readable;
        }

        public void ClearCurrentValue() => ReportCurrentValue(Unknown, readable: false);
    }
}
