using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using GaussHacking.Domain.Entities;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Presentation.ViewModels
{
    /// <summary>Um jogo da biblioteca, pronto para ser exibido em um cartão.</summary>
    public sealed partial class GameItemViewModel : ViewModelBase
    {
        [ObservableProperty]
        private bool _isRunning;

        [ObservableProperty]
        private bool _isSelected;

        public GameItemViewModel(Game game)
        {
            Id = game.Id;
            Name = game.Name;
            Description = game.Description;
            ExecutablePath = game.ExecutablePath;
            ProcessName = game.ProcessName;
            ModuleName = game.ModuleName;
            Architecture = game.Architecture;
            Icon = TryLoadIcon(game.IconPath);
            Initials = BuildInitials(game.Name);

            Cheats = new ObservableCollection<CheatItemViewModel>(
                game.Cheats
                    .OrderBy(cheat => cheat.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(cheat => new CheatItemViewModel(cheat)));
        }

        public Guid Id { get; }

        public string Name { get; }

        public string? Description { get; }

        public string ExecutablePath { get; }

        public string ProcessName { get; }

        public string ModuleName { get; }

        /// <summary>Exemplo de ponteiro multinível já com o módulo deste jogo.</summary>
        public string PointerHint => $"[{ModuleName} + 0x0017E0A8] + 0xEC";

        public ProcessArchitecture Architecture { get; }

        /// <summary>Etiqueta curta da arquitetura, exibida no cartão do jogo.</summary>
        public string ArchitectureText => Architecture switch
        {
            ProcessArchitecture.X64 => "64 bits",
            ProcessArchitecture.X86 => "32 bits",
            ProcessArchitecture.Arm64 => "ARM64",
            _ => "Arquitetura desconhecida",
        };

        public bool HasKnownArchitecture => Architecture != ProcessArchitecture.Unknown;

        public Bitmap? Icon { get; }

        /// <summary>Iniciais usadas quando o executável não fornece um ícone.</summary>
        public string Initials { get; }

        public ObservableCollection<CheatItemViewModel> Cheats { get; }

        public bool HasIcon => Icon is not null;

        public bool HasNoIcon => Icon is null;

        public bool HasCheats => Cheats.Count > 0;

        public string StatusText => IsRunning ? "Em execução" : "Parado";

        public string Folder => Path.GetDirectoryName(ExecutablePath) ?? ExecutablePath;

        partial void OnIsRunningChanged(bool value) => OnPropertyChanged(nameof(StatusText));

        private static Bitmap? TryLoadIcon(string? iconPath)
        {
            if (string.IsNullOrWhiteSpace(iconPath) || !File.Exists(iconPath))
                return null;

            try
            {
                return new Bitmap(iconPath);
            }
            catch (Exception)
            {
                // Um ícone corrompido apenas faz o cartão cair no visual com iniciais.
                return null;
            }
        }

        private static string BuildInitials(string name)
        {
            string[] words = name.Split(
                new[] { ' ', '-', '_', ':' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return words.Length switch
            {
                0 => "?",
                1 => words[0][..Math.Min(2, words[0].Length)].ToUpperInvariant(),
                _ => $"{words[0][0]}{words[1][0]}".ToUpperInvariant(),
            };
        }
    }
}
