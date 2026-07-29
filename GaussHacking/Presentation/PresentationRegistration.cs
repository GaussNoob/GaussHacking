using GaussHacking.Application.Abstractions;
using GaussHacking.Presentation.Services;
using GaussHacking.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace GaussHacking.Presentation
{
    /// <summary>Registra os view models e os adaptadores que dependem da janela do Avalonia.</summary>
    public static class PresentationRegistration
    {
        public static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            services.AddSingleton<MainWindowProvider>();
            services.AddSingleton<StatusNotifier>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IFileDialogs, AvaloniaFileDialogs>();
            services.AddSingleton<GameOnboardingService>();

            services.AddSingleton<LibraryViewModel>();
            services.AddSingleton<ProcessesViewModel>();
            services.AddSingleton<MemoryEditorViewModel>();
            services.AddSingleton<LogViewModel>();
            services.AddSingleton<MainWindowViewModel>();

            return services;
        }
    }
}
