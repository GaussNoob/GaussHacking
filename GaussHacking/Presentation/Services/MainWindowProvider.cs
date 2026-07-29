using Avalonia.Controls;

namespace GaussHacking.Presentation.Services
{
    /// <summary>
    /// Guarda a janela principal para que diálogos e o seletor de arquivos tenham um dono,
    /// sem espalhar acesso estático ao ciclo de vida do Avalonia pelo código.
    /// </summary>
    public sealed class MainWindowProvider
    {
        public Window? Window { get; set; }
    }
}
