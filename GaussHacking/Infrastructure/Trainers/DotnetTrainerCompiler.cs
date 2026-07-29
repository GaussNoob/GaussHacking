using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Application.Trainers;
using GaussHacking.Domain.Common;

namespace GaussHacking.Infrastructure.Trainers
{
    /// <summary>
    /// Compila o trainer publicando um projeto temporário com o SDK do .NET.
    /// Exige o SDK instalado na máquina, o que é reportado como falha comum.
    /// </summary>
    public sealed class DotnetTrainerCompiler : ITrainerCompiler
    {
        private static readonly TimeSpan BuildTimeout = TimeSpan.FromMinutes(5);

        private const string AssemblyName = "trainer";
        private const string BuildFolderName = "trainer-build";

        public async Task<Result<string>> CompileAsync(
            TrainerBlueprint blueprint,
            TrainerBuildOptions options,
            string destinationPath,
            CancellationToken cancellationToken = default)
        {
            string workingDirectory = Path.Combine(
                AppPaths.RootDirectory,
                BuildFolderName,
                Guid.NewGuid().ToString("N"));

            try
            {
                string projectPath = WriteProject(workingDirectory, blueprint, options);
                string publishDirectory = Path.Combine(workingDirectory, "publish");

                Result publish = await PublishAsync(projectPath, publishDirectory, cancellationToken);

                if (!publish.Succeeded)
                    return Result<string>.Failure(publish.Message);

                string builtExecutable = Path.Combine(publishDirectory, $"{AssemblyName}.exe");

                if (!File.Exists(builtExecutable))
                    return Result<string>.Failure("A publicação terminou sem produzir o executável.");

                File.Copy(builtExecutable, destinationPath, overwrite: true);

                return Result<string>.Success(
                    destinationPath,
                    $"Trainer gerado em {Path.GetFileName(destinationPath)}.");
            }
            catch (OperationCanceledException)
            {
                return Result<string>.Failure("Geração cancelada.");
            }
            catch (Exception exception)
            {
                return Result<string>.Failure($"Falha ao gerar o binário: {exception.Message}");
            }
            finally
            {
                TryDeleteDirectory(workingDirectory);
            }
        }

        private static string WriteProject(
            string workingDirectory,
            TrainerBlueprint blueprint,
            TrainerBuildOptions options)
        {
            Directory.CreateDirectory(workingDirectory);

            string projectPath = Path.Combine(workingDirectory, $"{AssemblyName}.csproj");

            File.WriteAllText(
                projectPath,
                TrainerSourceWriter.BuildProjectFile(AssemblyName, options.SelfContained),
                Encoding.UTF8);

            File.WriteAllText(
                Path.Combine(workingDirectory, "Program.cs"),
                TrainerSourceWriter.BuildProgramFile(blueprint),
                Encoding.UTF8);

            return projectPath;
        }

        private static async Task<Result> PublishAsync(
            string projectPath,
            string publishDirectory,
            CancellationToken cancellationToken)
        {
            var startInfo = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = Path.GetDirectoryName(projectPath)!,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            startInfo.ArgumentList.Add("publish");
            startInfo.ArgumentList.Add(projectPath);
            startInfo.ArgumentList.Add("-c");
            startInfo.ArgumentList.Add("Release");
            startInfo.ArgumentList.Add("-o");
            startInfo.ArgumentList.Add(publishDirectory);
            startInfo.ArgumentList.Add("--nologo");
            startInfo.ArgumentList.Add("-v");
            startInfo.ArgumentList.Add("quiet");

            using var process = new Process { StartInfo = startInfo };

            try
            {
                process.Start();
            }
            catch (Exception)
            {
                return Result.Failure(
                    "O SDK do .NET não foi encontrado. Instale o .NET SDK para gerar binários de trainer.");
            }

            Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(BuildTimeout);

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                TryKill(process);
                return Result.Failure("A compilação do trainer passou do tempo limite.");
            }

            if (process.ExitCode == 0)
                return Result.Success();

            string details = Summarize(await error, await output);
            return Result.Failure($"A compilação falhou: {details}");
        }

        /// <summary>Extrai a primeira linha útil da saída do compilador, para caber na barra de status.</summary>
        private static string Summarize(string error, string output)
        {
            string combined = string.IsNullOrWhiteSpace(error) ? output : error;

            foreach (string line in combined.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = line.Trim();

                if (trimmed.Length > 0)
                    return trimmed.Length > 300 ? trimmed[..300] : trimmed;
            }

            return "sem detalhes do compilador.";
        }

        private static void TryKill(Process process)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (Exception)
            {
                // O processo pode ter terminado sozinho enquanto era encerrado.
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, recursive: true);
            }
            catch (Exception)
            {
                // Sobras em pasta temporária não impedem o usuário de seguir.
            }
        }
    }
}
