using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GaussHacking.Application.Abstractions;
using GaussHacking.Application.Games;
using GaussHacking.Application.Memory;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.Entities;
using GaussHacking.Domain.ValueObjects;
using GaussHacking.Presentation.Services;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Página para ler e gravar um inteiro em um ponteiro do processo escolhido.</summary>
    public sealed partial class MemoryEditorViewModel : PageViewModel
    {
        private const string NoValue = "—";

        private readonly GameLibraryService _library;
        private readonly MemoryEditorService _memoryEditor;
        private readonly IProcessInspector _processInspector;
        private readonly StatusNotifier _status;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasTarget))]
        private GameItemViewModel? _target;

        [ObservableProperty]
        private string _pointerText = string.Empty;

        [ObservableProperty]
        private string _valueText = string.Empty;

        [ObservableProperty]
        private string _lastReadValue = NoValue;

        [ObservableProperty]
        private string _resolvedAddress = NoValue;

        [ObservableProperty]
        private MemoryValueTypeOption _valueType = MemoryValueTypeOption.Default;

        public MemoryEditorViewModel(
            GameLibraryService library,
            MemoryEditorService memoryEditor,
            IProcessInspector processInspector,
            StatusNotifier status)
            : base("Editor de memória", "IconMemory")
        {
            _library = library;
            _memoryEditor = memoryEditor;
            _processInspector = processInspector;
            _status = status;
        }

        public ObservableCollection<GameItemViewModel> Games { get; } = new();

        public bool HasTarget => Target is not null;

        public bool LibraryIsEmpty => Games.Count == 0;

        public IReadOnlyList<MemoryValueTypeOption> ValueTypes => MemoryValueTypeOption.All;

        /// <summary>Exemplo de ponteiro já com o módulo do alvo escolhido.</summary>
        public string PointerHint => Target?.PointerHint ?? "[modulo.exe + 0x0017E0A8] + 0xEC";

        public override async Task ActivateAsync()
        {
            Guid? previousTarget = Target?.Id;

            IReadOnlyList<Game> games = await _library.GetLibraryAsync();

            Games.Clear();

            foreach (Game game in games)
            {
                Games.Add(new GameItemViewModel(game)
                {
                    IsRunning = _processInspector.IsRunning(game.ProcessName),
                });
            }

            OnPropertyChanged(nameof(LibraryIsEmpty));
            SelectTarget(Games.FirstOrDefault(game => game.Id == previousTarget) ?? Games.FirstOrDefault());
        }

        public override void OnHeartbeat()
        {
            foreach (GameItemViewModel game in Games)
                game.IsRunning = _processInspector.IsRunning(game.ProcessName);
        }

        [RelayCommand]
        private void SelectTarget(GameItemViewModel? game)
        {
            if (Target is not null)
                Target.IsSelected = false;

            Target = game;

            if (game is not null)
                game.IsSelected = true;

            LastReadValue = NoValue;
            ResolvedAddress = NoValue;
            OnPropertyChanged(nameof(PointerHint));
        }

        [RelayCommand]
        private async Task WriteAsync()
        {
            if (!TryBuildRequest(out string processName, out MemoryPointer pointer))
                return;

            if (!MemoryValue.TryParse(ValueText, ValueType.Type, out MemoryValue value))
            {
                _status.Report($"O valor não é válido para o tipo {ValueType.Label}.", StatusKind.Error);
                return;
            }

            await UpdateResolvedAddressAsync(processName, pointer);
            _status.Report(await _memoryEditor.WriteAsync(processName, pointer, value));
        }

        [RelayCommand]
        private async Task ReadAsync()
        {
            if (!TryBuildRequest(out string processName, out MemoryPointer pointer))
                return;

            await UpdateResolvedAddressAsync(processName, pointer);
            Result<MemoryValue> result = await _memoryEditor.ReadAsync(processName, pointer, ValueType.Type);

            if (result.Succeeded)
            {
                LastReadValue = result.Value.Format();
                _status.Report($"Valor lido em {pointer}: {LastReadValue}", StatusKind.Success);
                return;
            }

            LastReadValue = NoValue;
            _status.Report(result);
        }

        private bool TryBuildRequest(out string processName, out MemoryPointer pointer)
        {
            processName = Target?.ProcessName ?? string.Empty;
            pointer = default;

            if (Target is null)
            {
                _status.Report("Escolha o jogo alvo na lista à esquerda.", StatusKind.Error);
                return false;
            }

            if (!MemoryPointer.TryParse(PointerText, out pointer))
            {
                _status.Report(LibraryViewModel.InvalidPointerMessage, StatusKind.Error);
                return false;
            }

            return true;
        }

        /// <summary>Mostra em qual endereço o ponteiro caiu nesta execução do jogo.</summary>
        private async Task UpdateResolvedAddressAsync(string processName, MemoryPointer pointer)
        {
            Result<long> resolved = await _memoryEditor.ResolveAsync(processName, pointer);
            ResolvedAddress = resolved.Succeeded ? $"0x{resolved.Value:X}" : NoValue;
        }
    }
}
