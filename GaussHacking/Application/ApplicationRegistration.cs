using GaussHacking.Application.Cheats;
using GaussHacking.Application.Games;
using GaussHacking.Application.Memory;
using GaussHacking.Application.Trainers;
using Microsoft.Extensions.DependencyInjection;

namespace GaussHacking.Application
{
    /// <summary>Registra os casos de uso. Esta camada não conhece a interface nem o banco.</summary>
    public static class ApplicationRegistration
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddSingleton<GameLibraryService>();
            services.AddSingleton<MemoryEditorService>();
            services.AddSingleton<CheatService>();
            services.AddSingleton<TrainerGenerationService>();

            return services;
        }
    }
}
