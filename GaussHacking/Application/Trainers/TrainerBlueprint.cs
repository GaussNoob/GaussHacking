using System.Collections.Generic;

namespace GaussHacking.Application.Trainers
{
    /// <summary>Um cheat como ele será gravado dentro do binário gerado.</summary>
    /// <param name="Name">Rótulo mostrado no menu do trainer.</param>
    /// <param name="Pointer">Ponteiro na forma canônica, com ou sem dereferências.</param>
    /// <param name="Bytes">Valor já convertido para os bytes que vão para a memória.</param>
    /// <param name="ValueLabel">Como o valor aparece no menu do trainer.</param>
    public sealed record TrainerCheat(string Name, string Pointer, byte[] Bytes, string ValueLabel);

    /// <summary>Tudo que o compilador precisa para produzir o trainer de um jogo.</summary>
    /// <param name="GameName">Nome exibido no cabeçalho do trainer.</param>
    /// <param name="ProcessName">Processo que o trainer vai procurar, sem extensão.</param>
    /// <param name="ModuleName">Módulo principal, base dos ponteiros relativos.</param>
    /// <param name="Cheats">Cheats embutidos no binário.</param>
    public sealed record TrainerBlueprint(
        string GameName,
        string ProcessName,
        string ModuleName,
        IReadOnlyList<TrainerCheat> Cheats);

    /// <summary>Como o binário deve ser produzido.</summary>
    /// <param name="SelfContained">
    /// Quando verdadeiro, embute o runtime .NET no executável: o arquivo fica bem maior,
    /// mas roda em qualquer Windows, mesmo sem o .NET instalado.
    /// </param>
    public sealed record TrainerBuildOptions(bool SelfContained = false);
}
