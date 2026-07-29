# GaussHacking

Editor de memória para jogos, no espírito do Cheat Engine, escrito em C# com Avalonia.
Cadastre o executável do jogo, salve cheats em notação de ponteiro e reaplique-os a
qualquer momento — ou empacote tudo em um trainer `.exe` independente.

## Demonstração

[![Assistir à demonstração do GaussHacking](docs/biblioteca.png)](https://github.com/GaussNoob/GaussHacking/releases/download/v1.0.0/gausshacking-demo.mp4)

▶️ **[Assistir ao vídeo de demonstração](https://github.com/GaussNoob/GaussHacking/releases/download/v1.0.0/gausshacking-demo.mp4)**
— clique na imagem acima ou no link (mp4, 88 MB). O GitHub não reproduz vídeo
embutido em README, então o arquivo abre no player do navegador.

## Baixar

O executável já compilado está na
[página de releases](https://github.com/GaussNoob/GaussHacking/releases/latest):

**[GaussHacking.exe](https://github.com/GaussNoob/GaussHacking/releases/download/v1.0.0/GaussHacking.exe)** — Windows 10/11 x64, arquivo único, sem instalação.

O binário é *self-contained*: traz o runtime do .NET embutido, então não é preciso
instalar nada. Se o jogo rodar como administrador, abra o GaussHacking como
administrador também — senão o Windows nega a leitura da memória do processo.

## O que ele faz

- **Biblioteca** — cadastra jogos pelo explorador de arquivos, extrai o ícone do
  executável e lê do cabeçalho PE se ele é de 32 ou 64 bits. Mostra em tempo real
  quais estão em execução.
- **Cheats salvos** — cada cheat guarda ponteiro, tipo e valor alvo. A coluna
  "no jogo" mostra o valor que está na memória agora, atualizado sozinho. Dá para
  aplicar, editar (✏️) ou remover cada um.
- **Editor de memória** — leitura e escrita avulsas, para testar um endereço antes
  de salvá-lo como cheat.
- **Processos** — lista os processos abertos com arquitetura e módulo principal.
- **Trainer** — gera um `.exe` isolado com todos os cheats de um jogo, que aplica os
  valores sem precisar do GaussHacking aberto. Exige o SDK do .NET instalado na hora
  de gerar (não na hora de rodar o trainer).
- **Registro** — histórico de cada leitura e escrita, com o endereço absoluto que o
  ponteiro resolveu.

## Notação de ponteiros

A mesma do Cheat Engine. Os colchetes significam *"leia o ponteiro guardado aqui"*:

| Expressão | Significado |
| --- | --- |
| `ac_client.exe + 0x0017E0A8` | endereço estático dentro do módulo |
| `[ac_client.exe + 0x0017E0A8] + 0xEC` | segue o ponteiro e soma o offset do campo |
| `[[ac_client.exe + 0x0017E0A8] + 0x10] + 0xEC` | cadeia de vários níveis |
| `0x0017E0A8` | só o offset, relativo ao módulo do jogo |
| `abs:0x7FF6A1B2C3D4` | endereço absoluto desta execução |

Só o **último** offset fica fora dos colchetes: `... + 0xEC`, nunca `... + [0xEC]`.

A base do módulo é resolvida na hora de aplicar, não na hora de salvar. É por isso
que o cheat continua valendo depois de reiniciar o jogo, mesmo com o ASLR carregando
o executável em um endereço diferente a cada partida.

## Como usar

1. **Adicionar jogo** e escolher o executável (ex.: `ac_client.exe`).
2. Com o jogo aberto, encontrar o endereço no Cheat Engine — ou no editor de memória
   do próprio GaussHacking.
3. No painel do jogo, preencher nome, ponteiro, tipo e valor alvo, e **Salvar cheat**.
4. Clicar no raio (⚡) para aplicar, ou gerar o binário do trainer para levar os
   cheats para outra máquina.

## Compilar do código-fonte

Requer o SDK do [.NET 10](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/GaussNoob/GaussHacking.git
cd GaussHacking
dotnet run --project GaussHacking
```

Para gerar o executável único distribuível:

```powershell
dotnet publish GaussHacking -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true
```

## Arquitetura

Arquitetura em camadas, com as dependências sempre apontando para dentro:

```
GaussHacking/
├── Domain/           entidades e objetos de valor (MemoryPointer, MemoryValue, Cheat, Game)
├── Application/      casos de uso e interfaces das dependências externas
├── Infrastructure/   EF Core + SQLite, P/Invoke do Windows, leitor de PE, compilador do trainer
└── Presentation/     Avalonia: views, view models e o tema
```

- **Interface**: Avalonia 12 com MVVM (CommunityToolkit.Mvvm) e compiled bindings.
- **Persistência**: EF Core sobre SQLite.
- **Memória**: `OpenProcess` / `ReadProcessMemory` / `WriteProcessMemory` via P/Invoke.
  O app é fixado em x64 porque um processo de 32 bits não consegue acessar a memória
  de um jogo de 64 bits.

Os dados ficam em `%LOCALAPPDATA%\GaussHacking` — banco, log e ícones extraídos.

## Aviso legal

Projeto de estudo sobre memória de processos no Windows. Use **somente em jogos
offline e de sua propriedade**. Usar isso em jogos online prejudica outras pessoas,
viola os termos de serviço e costuma render banimento.
