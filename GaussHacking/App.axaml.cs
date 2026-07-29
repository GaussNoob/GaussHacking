using System;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using GaussHacking.Application;
using GaussHacking.Application.Abstractions;
using GaussHacking.Infrastructure;
using GaussHacking.Infrastructure.Persistence;
using GaussHacking.Presentation;
using GaussHacking.Presentation.Services;
using GaussHacking.Presentation.ViewModels;
using GaussHacking.Presentation.Views;
using Microsoft.Extensions.DependencyInjection;

namespace GaussHacking
{
    /// <summary>
    /// Raiz de composição: é o único ponto onde as quatro camadas se encontram.
    /// </summary>
    public partial class App : Avalonia.Application
    {
        private ServiceProvider? _services;

        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                _services = BuildServiceProvider();
                desktop.MainWindow = CreateMainWindow(_services);
                desktop.ShutdownRequested += (_, _) => _services?.Dispose();
            }

            base.OnFrameworkInitializationCompleted();
        }

        private static ServiceProvider BuildServiceProvider() =>
            new ServiceCollection()
                .AddInfrastructure()
                .AddApplication()
                .AddPresentation()
                .BuildServiceProvider();

        private static MainWindow CreateMainWindow(IServiceProvider services)
        {
            var viewModel = services.GetRequiredService<MainWindowViewModel>();
            var window = new MainWindow { DataContext = viewModel };

            services.GetRequiredService<MainWindowProvider>().Window = window;
            window.Opened += (_, _) => Dispatcher.UIThread.Post(() => _ = StartAsync(services, viewModel));

            return window;
        }

        /// <summary>Prepara o banco e carrega a primeira página com a janela já visível.</summary>
        private static async Task StartAsync(IServiceProvider services, MainWindowViewModel viewModel)
        {
            var status = services.GetRequiredService<StatusNotifier>();

            try
            {
                await services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
                await viewModel.StartAsync();
                status.Report("Pronto. Adicione um jogo para começar.");
            }
            catch (Exception exception)
            {
                status.Report($"Falha ao iniciar: {exception.Message}", StatusKind.Error);

                await services.GetRequiredService<IAppLogger>()
                    .WriteAsync(LogLevel.Error, $"Falha na inicialização: {exception}");
            }
        }
    }
}
