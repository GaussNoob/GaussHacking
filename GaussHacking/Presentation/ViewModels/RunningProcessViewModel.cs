using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Uma linha da lista de processos em execução.</summary>
    public sealed partial class RunningProcessViewModel : ViewModelBase
    {
        private const double BytesPerMegabyte = 1024d * 1024d;

        [ObservableProperty]
        private bool _isSelected;

        public RunningProcessViewModel(RunningProcess process)
        {
            Id = process.Id;
            Name = process.Name;
            ExecutablePath = process.ExecutablePath;
            WindowTitle = process.WindowTitle;
            Architecture = process.Architecture;
            Memory = FormatMemory(process.MemoryBytes);
        }

        public int Id { get; }

        public string Name { get; }

        public string? ExecutablePath { get; }

        public string? WindowTitle { get; }

        public ProcessArchitecture Architecture { get; }

        public string Memory { get; }

        public string ProcessId => Id.ToString(CultureInfo.InvariantCulture);

        public string Subtitle => WindowTitle ?? ExecutablePath ?? "Caminho não disponível";

        /// <summary>Só dá para adicionar à biblioteca quando o caminho do binário é acessível.</summary>
        public bool CanBeAdded => !string.IsNullOrWhiteSpace(ExecutablePath);

        public string ArchitectureText => Architecture switch
        {
            ProcessArchitecture.X64 => "64 bits",
            ProcessArchitecture.X86 => "32 bits",
            ProcessArchitecture.Arm64 => "ARM64",
            _ => "—",
        };

        private static string FormatMemory(long bytes) =>
            bytes <= 0
                ? "—"
                : (bytes / BytesPerMegabyte).ToString("N0", CultureInfo.CurrentCulture) + " MB";
    }
}
