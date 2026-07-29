using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using GaussHacking.Application.Abstractions;
using GaussHacking.Presentation.Services;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Página que mostra os últimos eventos registrados pelo app.</summary>
    public sealed partial class LogViewModel : PageViewModel
    {
        private const int MaxEntries = 300;

        private readonly IAppLogger _logger;
        private readonly IDialogService _dialogs;

        public LogViewModel(IAppLogger logger, IDialogService dialogs)
            : base("Registro", "IconLog")
        {
            _logger = logger;
            _dialogs = dialogs;
        }

        public ObservableCollection<LogEntryViewModel> Entries { get; } = new();

        public bool IsEmpty => Entries.Count == 0;

        public override Task ActivateAsync() => ReloadAsync();

        [RelayCommand]
        private Task RefreshAsync() => ReloadAsync();

        [RelayCommand]
        private async Task ClearAsync()
        {
            bool confirmed = await _dialogs.ConfirmAsync(
                "Limpar registro",
                "Apagar todos os eventos registrados? Essa ação não pode ser desfeita.",
                "Limpar");

            if (!confirmed)
                return;

            await _logger.ClearAsync();
            await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            IReadOnlyList<LogEntry> entries = await _logger.ReadRecentAsync(MaxEntries);

            Entries.Clear();

            foreach (LogEntry entry in entries)
                Entries.Add(new LogEntryViewModel(entry));

            OnPropertyChanged(nameof(IsEmpty));
        }
    }
}
