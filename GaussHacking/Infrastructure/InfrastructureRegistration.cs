using GaussHacking.Application.Abstractions;
using GaussHacking.Infrastructure.Logging;
using GaussHacking.Infrastructure.Persistence;
using GaussHacking.Infrastructure.Platform;
using GaussHacking.Infrastructure.Processes;
using GaussHacking.Infrastructure.Trainers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GaussHacking.Infrastructure
{
    /// <summary>Liga cada porta da camada de aplicação ao seu adaptador concreto.</summary>
    public static class InfrastructureRegistration
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddDbContextFactory<GaussDbContext>(options =>
                options.UseSqlite($"Data Source={AppPaths.DatabaseFile}"));

            services.AddSingleton<DatabaseInitializer>();

            services.AddSingleton<IAppLogger>(_ => new FileAppLogger(AppPaths.LogFile));
            services.AddSingleton<IGameRepository, EfGameRepository>();
            services.AddSingleton<IGameArtworkStore, FileSystemArtworkStore>();
            services.AddSingleton<IProcessInspector, WindowsProcessInspector>();
            services.AddSingleton<IProcessMemoryAccessor, WindowsProcessMemoryAccessor>();
            services.AddSingleton<IExecutableInspector, WindowsExecutableInspector>();
            services.AddSingleton<ITrainerCompiler, DotnetTrainerCompiler>();

            return services;
        }
    }
}
