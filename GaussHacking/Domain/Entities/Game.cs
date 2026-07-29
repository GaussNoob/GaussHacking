using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaussHacking.Domain.ValueObjects;

namespace GaussHacking.Domain.Entities
{
    /// <summary>
    /// Um jogo cadastrado na biblioteca, identificado pelo executável escolhido pelo usuário.
    /// </summary>
    public sealed class Game
    {
        private readonly List<Cheat> _cheats = new();

        private Game()
        {
            Name = string.Empty;
            ExecutablePath = string.Empty;
        }

        public Guid Id { get; private set; }

        public string Name { get; private set; }

        public string? Description { get; private set; }

        /// <summary>Caminho completo do executável selecionado no explorador de arquivos.</summary>
        public string ExecutablePath { get; private set; }

        /// <summary>Caminho do PNG com o ícone extraído do executável, quando disponível.</summary>
        public string? IconPath { get; private set; }

        /// <summary>Tamanho de ponteiro do jogo, lido do cabeçalho PE do executável.</summary>
        public ProcessArchitecture Architecture { get; private set; }

        public DateTimeOffset AddedAt { get; private set; }

        public IReadOnlyList<Cheat> Cheats => _cheats;

        /// <summary>Nome do processo usado pelo Windows: o executável sem extensão.</summary>
        public string ProcessName => Path.GetFileNameWithoutExtension(ExecutablePath);

        /// <summary>Nome do módulo principal, usado como base de ponteiros relativos.</summary>
        public string ModuleName => Path.GetFileName(ExecutablePath);

        public static Game Create(
            string name,
            string? description,
            string executablePath,
            ProcessArchitecture architecture = ProcessArchitecture.Unknown,
            string? iconPath = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("O nome do jogo é obrigatório.", nameof(name));

            if (string.IsNullOrWhiteSpace(executablePath))
                throw new ArgumentException("O caminho do executável é obrigatório.", nameof(executablePath));

            return new Game
            {
                Id = Guid.NewGuid(),
                Name = name.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                ExecutablePath = executablePath.Trim(),
                Architecture = architecture,
                IconPath = iconPath,
                AddedAt = DateTimeOffset.Now,
            };
        }

        public void Rename(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("O nome do jogo é obrigatório.", nameof(name));

            Name = name.Trim();
        }

        public void Describe(string? description) =>
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        public void SetIcon(string? iconPath) => IconPath = iconPath;

        public Cheat AddCheat(string name, MemoryPointer pointer, MemoryValue value)
        {
            // Se o usuário digitou só o offset, o módulo do jogo é o padrão.
            var cheat = Cheat.Create(Id, name, pointer.WithDefaultModule(ModuleName), value);
            _cheats.Add(cheat);
            return cheat;
        }

        /// <summary>Reescreve um cheat existente; devolve <c>null</c> se ele não pertence ao jogo.</summary>
        public Cheat? UpdateCheat(Guid cheatId, string name, MemoryPointer pointer, MemoryValue value)
        {
            Cheat? cheat = _cheats.FirstOrDefault(c => c.Id == cheatId);

            cheat?.Update(name, pointer.WithDefaultModule(ModuleName), value);
            return cheat;
        }

        public bool RemoveCheat(Guid cheatId)
        {
            Cheat? cheat = _cheats.FirstOrDefault(c => c.Id == cheatId);
            return cheat is not null && _cheats.Remove(cheat);
        }
    }
}
