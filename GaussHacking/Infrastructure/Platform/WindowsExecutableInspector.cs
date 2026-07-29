using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Infrastructure.Platform
{
    /// <summary>Lê nome, editora e ícone do executável escolhido no explorador de arquivos.</summary>
    public sealed class WindowsExecutableInspector : IExecutableInspector
    {
        private const int IconSize = 128;

        public Task<ExecutableInfo> InspectAsync(
            string executablePath,
            CancellationToken cancellationToken = default) =>
            Task.Run(() => Inspect(executablePath), cancellationToken);

        private static ExecutableInfo Inspect(string executablePath)
        {
            (string suggestedName, string? publisher) = ReadVersionInfo(executablePath);
            ProcessArchitecture architecture = PortableExecutableReader.ReadArchitecture(executablePath);
            byte[]? icon = ExecutableIconExtractor.TryExtractPng(executablePath, IconSize);

            return new ExecutableInfo(executablePath, suggestedName, publisher, architecture, icon);
        }

        private static (string Name, string? Publisher) ReadVersionInfo(string executablePath)
        {
            string fileName = Path.GetFileNameWithoutExtension(executablePath);

            try
            {
                FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(executablePath);

                string name =
                    Trimmed(versionInfo.ProductName) ??
                    Trimmed(versionInfo.FileDescription) ??
                    fileName;

                return (name, Trimmed(versionInfo.CompanyName));
            }
            catch (Exception)
            {
                // Sem metadados de versão, o nome do arquivo já identifica o jogo.
                return (fileName, null);
            }
        }

        private static string? Trimmed(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
