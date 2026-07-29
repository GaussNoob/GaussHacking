using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GaussHacking.Application.Abstractions;
using GaussHacking.Presentation.Services;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>
    /// Página no estilo gerenciador de tarefas: mostra o que está rodando no PC e
    /// permite cadastrar o jogo direto do processo, sem procurar o arquivo.
    /// </summary>
    public sealed partial class ProcessesViewModel : PageViewModel
    {
        private readonly IProcessInspector _processInspector;
        private readonly GameOnboardingService _onboarding;
        private readonly StatusNotifier _status;

        private IReadOnlyList<RunningProcessViewModel> _allProcesses =
            Array.Empty<RunningProcessViewModel>();

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelection))]
        private RunningProcessViewModel? _selectedProcess;

        [ObservableProperty]
        private bool _isLoading;

        public ProcessesViewModel(
            IProcessInspector processInspector,
            GameOnboardingService onboarding,
            StatusNotifier status)
            : base("Processos", "IconProcesses")
        {
            _processInspector = processInspector;
            _onboarding = onboarding;
            _status = status;
        }

        public ObservableCollection<RunningProcessViewModel> Processes { get; } = new();

        public bool HasSelection => SelectedProcess is not null;

        public bool HasResults => Processes.Count > 0;

        public string ProcessCountLabel => _allProcesses.Count == 1
            ? "1 processo em execução"
            : $"{_allProcesses.Count} processos em execução";

        public override Task ActivateAsync() => ReloadAsync();

        [RelayCommand]
        private Task RefreshAsync() => ReloadAsync();

        [RelayCommand]
        private void ClearSearch() => SearchText = string.Empty;

        [RelayCommand]
        private void SelectProcess(RunningProcessViewModel? process)
        {
            if (SelectedProcess is not null)
                SelectedProcess.IsSelected = false;

            SelectedProcess = process;

            if (process is not null)
                process.IsSelected = true;
        }

        [RelayCommand]
        private async Task AddSelectedToLibraryAsync()
        {
            if (SelectedProcess is null)
                return;

            if (!SelectedProcess.CanBeAdded)
            {
                _status.Report(
                    "O Windows não permite ler o caminho desse processo. Rode o app como administrador ou escolha o executável pela Biblioteca.",
                    StatusKind.Error);

                return;
            }

            await _onboarding.AddFromExecutableAsync(SelectedProcess.ExecutablePath!);
        }

        private async Task ReloadAsync()
        {
            IsLoading = true;

            try
            {
                int? previousSelection = SelectedProcess?.Id;

                IReadOnlyList<RunningProcess> processes =
                    await Task.Run(_processInspector.ListRunningProcesses);

                _allProcesses = processes.Select(process => new RunningProcessViewModel(process)).ToList();

                ApplyFilter();
                SelectProcess(Processes.FirstOrDefault(process => process.Id == previousSelection));
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ApplyFilter()
        {
            IEnumerable<RunningProcessViewModel> matches = string.IsNullOrWhiteSpace(SearchText)
                ? _allProcesses
                : _allProcesses.Where(Matches);

            Processes.Clear();

            foreach (RunningProcessViewModel process in matches)
                Processes.Add(process);

            OnPropertyChanged(nameof(HasResults));
            OnPropertyChanged(nameof(ProcessCountLabel));
        }

        private bool Matches(RunningProcessViewModel process)
        {
            string term = SearchText.Trim();

            return process.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || process.ProcessId.Contains(term, StringComparison.Ordinal)
                || (process.WindowTitle?.Contains(term, StringComparison.CurrentCultureIgnoreCase) ?? false);
        }

        partial void OnSearchTextChanged(string value) => ApplyFilter();
    }
}
