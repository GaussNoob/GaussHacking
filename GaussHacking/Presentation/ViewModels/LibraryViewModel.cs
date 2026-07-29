using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GaussHacking.Application.Abstractions;
using GaussHacking.Application.Cheats;
using GaussHacking.Application.Games;
using GaussHacking.Application.Trainers;
using GaussHacking.Domain.Common;
using GaussHacking.Domain.Entities;
using GaussHacking.Domain.ValueObjects;
using GaussHacking.Presentation.Services;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Página da biblioteca: adiciona jogos pelo explorador de arquivos e lista os já cadastrados.</summary>
    public sealed partial class LibraryViewModel : PageViewModel
    {
        internal const string InvalidPointerMessage =
            "Ponteiro inválido. Use [jogo.exe + 0x0017E0A8] + 0xEC para seguir um ponteiro, " +
            "jogo.exe + 0x0017E0A8 para um endereço estático, ou abs:0x... para um endereço absoluto.";

        private readonly GameLibraryService _library;
        private readonly CheatService _cheats;
        private readonly TrainerGenerationService _trainers;
        private readonly GameOnboardingService _onboarding;
        private readonly IFileDialogs _fileDialogs;
        private readonly IProcessInspector _processInspector;
        private readonly IDialogService _dialogs;
        private readonly StatusNotifier _status;

        private IReadOnlyList<GameItemViewModel> _allGames = Array.Empty<GameItemViewModel>();

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelection))]
        private GameItemViewModel? _selectedGame;

        [ObservableProperty]
        private bool _isBusy;

        /// <summary>Embute o runtime .NET no trainer, para ele rodar em qualquer Windows.</summary>
        [ObservableProperty]
        private bool _selfContainedTrainer;

        [ObservableProperty]
        private string _newCheatName = string.Empty;

        [ObservableProperty]
        private string _newCheatPointer = string.Empty;

        [ObservableProperty]
        private string _newCheatValue = string.Empty;

        [ObservableProperty]
        private MemoryValueTypeOption _newCheatType = MemoryValueTypeOption.Default;

        /// <summary>Cheat que o formulário está reescrevendo, ou <c>null</c> quando ele cria um novo.</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditingCheat))]
        [NotifyPropertyChangedFor(nameof(CheatFormLabel))]
        [NotifyPropertyChangedFor(nameof(SaveCheatLabel))]
        private CheatItemViewModel? _editingCheat;

        public LibraryViewModel(
            GameLibraryService library,
            CheatService cheats,
            TrainerGenerationService trainers,
            GameOnboardingService onboarding,
            IFileDialogs fileDialogs,
            IProcessInspector processInspector,
            IDialogService dialogs,
            StatusNotifier status)
            : base("Biblioteca", "IconLibrary")
        {
            _library = library;
            _cheats = cheats;
            _trainers = trainers;
            _onboarding = onboarding;
            _fileDialogs = fileDialogs;
            _processInspector = processInspector;
            _dialogs = dialogs;
            _status = status;
        }

        public ObservableCollection<GameItemViewModel> Games { get; } = new();

        public IReadOnlyList<MemoryValueTypeOption> ValueTypes => MemoryValueTypeOption.All;

        public bool HasSelection => SelectedGame is not null;

        public bool LibraryIsEmpty => _allGames.Count == 0;

        public bool SearchFoundNothing => !LibraryIsEmpty && Games.Count == 0;

        public bool HasResults => Games.Count > 0;

        public bool IsEditingCheat => EditingCheat is not null;

        public string CheatFormLabel => EditingCheat is null
            ? "NOVO CHEAT"
            : $"EDITANDO \"{EditingCheat.Name}\"";

        public string SaveCheatLabel => EditingCheat is null ? "Salvar cheat" : "Salvar alterações";

        public string GameCountLabel => _allGames.Count switch
        {
            0 => "Nenhum jogo cadastrado",
            1 => "1 jogo cadastrado",
            _ => $"{_allGames.Count} jogos cadastrados",
        };

        public override Task ActivateAsync() => ReloadAsync();

        /// <summary>
        /// Atualiza quais jogos estão abertos e, para o jogo selecionado, lê da memória
        /// o valor atual de cada cheat — o equivalente à coluna "Value" do Cheat Engine.
        /// </summary>
        public override void OnHeartbeat()
        {
            foreach (GameItemViewModel game in _allGames)
                game.IsRunning = _processInspector.IsRunning(game.ProcessName);

            _ = RefreshCurrentValuesAsync();
        }

        [RelayCommand]
        private Task ReadCurrentValuesAsync() => RefreshCurrentValuesAsync();

        private async Task RefreshCurrentValuesAsync()
        {
            GameItemViewModel? game = SelectedGame;

            if (game is null || game.Cheats.Count == 0)
                return;

            if (!game.IsRunning)
            {
                foreach (CheatItemViewModel cheat in game.Cheats)
                    cheat.ClearCurrentValue();

                return;
            }

            foreach (CheatItemViewModel cheat in game.Cheats)
            {
                Result<MemoryValue> result = await _cheats.ReadCurrentAsync(cheat.GameId, cheat.Id);

                cheat.ReportCurrentValue(
                    result.Succeeded ? result.Value.Format() : "sem leitura",
                    result.Succeeded);
            }
        }

        [RelayCommand]
        private async Task AddGameAsync()
        {
            IsBusy = true;

            try
            {
                Guid? addedGameId = await _onboarding.PickAndAddAsync();

                if (addedGameId is null)
                    return;

                await ReloadAsync();
                SelectGame(Games.FirstOrDefault(game => game.Id == addedGameId));
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>Empacota os cheats do jogo escolhido em um executável independente.</summary>
        [RelayCommand]
        private async Task GenerateTrainerAsync()
        {
            if (SelectedGame is null)
                return;

            if (!SelectedGame.HasCheats)
            {
                _status.Report("Salve pelo menos um cheat antes de gerar o binário.", StatusKind.Error);
                return;
            }

            string? destination = await _fileDialogs.PickTrainerDestinationAsync(
                TrainerGenerationService.SuggestFileName(SelectedGame.Name));

            if (string.IsNullOrWhiteSpace(destination))
                return;

            IsBusy = true;
            _status.Report("Compilando o trainer, isso leva alguns segundos...");

            try
            {
                Result<string> result = await _trainers.GenerateAsync(
                    SelectedGame.Id,
                    destination,
                    new TrainerBuildOptions(SelfContainedTrainer));

                _status.Report(result);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void SelectGame(GameItemViewModel? game)
        {
            if (SelectedGame is not null)
                SelectedGame.IsSelected = false;

            SelectedGame = game;

            if (game is not null)
                game.IsSelected = true;

            ClearCheatForm();
        }

        [RelayCommand]
        private void CloseDetails() => SelectGame(null);

        [RelayCommand]
        private Task RefreshAsync() => ReloadAsync();

        [RelayCommand]
        private void ClearSearch() => SearchText = string.Empty;

        [RelayCommand]
        private async Task RemoveSelectedAsync()
        {
            if (SelectedGame is null)
                return;

            bool confirmed = await _dialogs.ConfirmAsync(
                "Remover jogo",
                $"Remover \"{SelectedGame.Name}\" da biblioteca? Os cheats salvos também serão apagados.",
                "Remover");

            if (!confirmed)
                return;

            Result result = await _library.RemoveAsync(SelectedGame.Id);
            _status.Report(result);

            if (result.Succeeded)
            {
                SelectGame(null);
                await ReloadAsync();
            }
        }

        /// <summary>Cria um cheat novo, ou regrava o que o lápis colocou no formulário.</summary>
        [RelayCommand]
        private async Task SaveCheatAsync()
        {
            if (SelectedGame is null)
                return;

            if (!MemoryPointer.TryParse(NewCheatPointer, out MemoryPointer pointer))
            {
                _status.Report(InvalidPointerMessage, StatusKind.Error);
                return;
            }

            if (!MemoryValue.TryParse(NewCheatValue, NewCheatType.Type, out MemoryValue value))
            {
                _status.Report($"O valor não é válido para o tipo {NewCheatType.Label}.", StatusKind.Error);
                return;
            }

            Guid gameId = SelectedGame.Id;

            Result<Cheat> result = EditingCheat is null
                ? await _cheats.AddAsync(gameId, NewCheatName, pointer, value)
                : await _cheats.UpdateAsync(gameId, EditingCheat.Id, NewCheatName, pointer, value);

            _status.Report(result);

            if (!result.Succeeded)
                return;

            ClearCheatForm();
            await ReloadAsync();
            SelectGame(Games.FirstOrDefault(game => game.Id == gameId));
        }

        /// <summary>Traz o cheat escolhido para o formulário, que passa a reescrevê-lo.</summary>
        [RelayCommand]
        private void EditCheat(CheatItemViewModel? cheat)
        {
            if (cheat is null)
                return;

            EditingCheat = cheat;
            NewCheatName = cheat.Name;
            NewCheatPointer = cheat.Pointer;
            NewCheatValue = cheat.TargetValue;
            NewCheatType = MemoryValueTypeOption.For(cheat.ValueType);
        }

        [RelayCommand]
        private void CancelCheatEdit() => ClearCheatForm();

        [RelayCommand]
        private async Task ApplyCheatAsync(CheatItemViewModel? cheat)
        {
            if (cheat is null)
                return;

            _status.Report(await _cheats.ApplyAsync(cheat.GameId, cheat.Id));
        }

        [RelayCommand]
        private async Task RemoveCheatAsync(CheatItemViewModel? cheat)
        {
            if (cheat is null)
                return;

            Result result = await _cheats.RemoveAsync(cheat.GameId, cheat.Id);
            _status.Report(result);

            if (!result.Succeeded)
                return;

            Guid gameId = cheat.GameId;
            await ReloadAsync();
            SelectGame(Games.FirstOrDefault(game => game.Id == gameId));
        }

        private async Task ReloadAsync()
        {
            Guid? previousSelection = SelectedGame?.Id;

            IReadOnlyList<Game> games = await _library.GetLibraryAsync();
            _allGames = games.Select(game => new GameItemViewModel(game)).ToList();

            OnHeartbeat();
            ApplyFilter();

            SelectGame(previousSelection is null
                ? null
                : Games.FirstOrDefault(game => game.Id == previousSelection));
        }

        private void ApplyFilter()
        {
            IEnumerable<GameItemViewModel> matches = string.IsNullOrWhiteSpace(SearchText)
                ? _allGames
                : _allGames.Where(Matches);

            Games.Clear();

            foreach (GameItemViewModel game in matches)
                Games.Add(game);

            OnPropertyChanged(nameof(LibraryIsEmpty));
            OnPropertyChanged(nameof(SearchFoundNothing));
            OnPropertyChanged(nameof(HasResults));
            OnPropertyChanged(nameof(GameCountLabel));
        }

        private bool Matches(GameItemViewModel game)
        {
            string term = SearchText.Trim();

            return game.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || game.ProcessName.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || (game.Description?.Contains(term, StringComparison.CurrentCultureIgnoreCase) ?? false);
        }

        private void ClearCheatForm()
        {
            EditingCheat = null;
            NewCheatName = string.Empty;
            NewCheatPointer = string.Empty;
            NewCheatValue = string.Empty;
        }

        partial void OnSelectedGameChanged(GameItemViewModel? value) => _ = RefreshCurrentValuesAsync();

        partial void OnSearchTextChanged(string value) => ApplyFilter();
    }
}
