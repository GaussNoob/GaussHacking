using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Trainers;
using GaussHacking.Domain.Common;

namespace GaussHacking.Application.Abstractions
{
    /// <summary>Transforma um <see cref="TrainerBlueprint"/> em um executável no disco.</summary>
    public interface ITrainerCompiler
    {
        /// <summary>Retorna o caminho do binário gerado.</summary>
        Task<Result<string>> CompileAsync(
            TrainerBlueprint blueprint,
            TrainerBuildOptions options,
            string destinationPath,
            CancellationToken cancellationToken = default);
    }
}
