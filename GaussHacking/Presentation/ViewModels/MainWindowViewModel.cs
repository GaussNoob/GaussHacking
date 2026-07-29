using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GaussHacking.Presentation.Services;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Shell da aplicação: barra lateral, página ativa e barra de status.</summary>
    public sealed partial class MainWindowViewModel : ViewModelBase, IDisposable
    {
        private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(3);

        private readonly DispatcherTimer _heartbeat;

        [ObservableProperty]
        private PageViewModel _currentPage;

        public MainWindowViewModel(
            LibraryViewModel libraryPage,
            ProcessesViewModel processesPage,
            MemoryEditorViewModel memoryEditorPage,
            LogViewModel logPage,
            StatusNotifier status)
        {
            Status = status;

            Pages = new PageViewModel[] { libraryPage, processesPage, memoryEditorPage, logPage };
            _currentPage = libraryPage;
            libraryPage.IsActive = true;

            // Só a página visível recebe o pulso: nada de varrer processos em segundo plano.
            _heartbeat = new DispatcherTimer { Interval = HeartbeatInterval };
            _heartbeat.Tick += (_, _) => CurrentPage.OnHeartbeat();
        }

        public IReadOnlyList<PageViewModel> Pages { get; }

        public StatusNotifier Status { get; }

        public string ApplicationName => "GaussHacking";

        public string Tagline => "Editor de memória para jogos";

        public async Task StartAsync()
        {
            await CurrentPage.ActivateAsync();
            _heartbeat.Start();
        }

        public void Dispose() => _heartbeat.Stop();

        [RelayCommand]
        private async Task NavigateAsync(PageViewModel? page)
        {
            if (page is null || ReferenceEquals(page, CurrentPage))
                return;

            CurrentPage.IsActive = false;
            page.IsActive = true;
            CurrentPage = page;

            await page.ActivateAsync();
        }
    }
}
