# South Park Dublado — Launcher (código aberto)

Código-fonte do launcher do mod **South Park Dublado**: uma dublagem de fã, feita
com vozes de IA, que coloca **South Park: The Stick of Truth (PC/Steam)** em
português brasileiro.

🎮 **Página do mod (download das vozes + launcher pronto):**
https://www.nexusmods.com/southparkthestickoftruth/mods/122

> Projeto de fã, não oficial, sem fins lucrativos. O jogo nunca teve dublagem
> oficial em PT-BR — este mod preenche a lacuna com vozes clonadas por IA a
> partir da dublagem brasileira da série de TV. A dublagem por IA **não
> substitui** os dubladores de verdade: todo o respeito e agradecimento ao
> elenco brasileiro de South Park.

📦 **Também dá para baixar pelo GitHub:** [Releases](https://github.com/jhowrob-cyber/south-park-dublado/releases) (launcher pronto + vozes)

**Progresso:** 1.916 de 4.228 falas de história dubladas (45,3%) — 27 personagens.

## Novidades da v8.4.1

- **Cena de abertura e cenas em casa:** mais 36 falas dos pais do novato em português
- **61 falas que saíam na voz do Cartman por engano** agora estão na voz certa: Butters, Stan, Kyle, Jimmy e Clyde

## Novidades da v8.4

- **10 personagens novos** (81 falas): Garrison, Diretora Victoria, Sharon, Gerald, Prefeita, Linda, Stephen, Chef e os pais do novato
- **459 falas aceleradas refeitas:** Stan, Kyle, Randy, Jimmy, Wendy, Craig, Clyde, Hankey e Liane
- O launcher é o mesmo da v8.3; só as vozes mudaram

## Novidades da v8.3.1

- **Token** (24 falas) e **Mackey** (14 falas) dublados
- **Cartman:** 114 falas que ainda estavam em inglês e 473 refeitas com uma amostra de voz melhor
- **Butters, Annie, Scott e Tweek** refeitos: fim das falas aceleradas
- Frases compridas foram encurtadas para caber no tempo da cena sem correr
- O launcher é o mesmo da v8.3; só as vozes mudaram

**Ainda em inglês:** falas de luta e reações na rua (ficam em subpastas que o launcher ainda
não instala), parte dos personagens secundários e algumas falas curtas de cenas em grupo.

---

## O que é este repositório

O **código do launcher** (`SouthParkDublado.exe`), em C# / WinForms, e o
[**conversor de vozes**](conversor/) usado para criar os `.wem`. O launcher:

- Detecta onde o jogo está instalado (registro da Steam → `libraryfolders.vdf`
  → `appmanifest_213670.acf`)
- Conta quantas falas do pacote já estão instaladas no jogo
- Instala/desinstala as vozes (copia os `.wem` para
  `<jogo>\data_en\global\audio\sound_bank\localization\`)
- Botão **JOGAR**, aba **DUBLAGEM** (instalar por personagem), **SOBRE** com os
  créditos — e um easter egg de voz 😉

As vozes (`.wem`) **não** ficam junto do código — elas são distribuídas na
página do Nexus Mods e nas [Releases](https://github.com/jhowrob-cyber/south-park-dublado/releases),
junto do launcher já compilado.

## Estrutura do projeto

| Arquivo | O que é |
|---|---|
| `Program.cs` | Todo o código do launcher (janela, instalação, detecção da Steam) |
| `Launcher.csproj` | Projeto .NET 8 (WinForms, executável único autocontido) |
| `fundo.jpg` | Arte de fundo da janela |
| `icone.ico` | Ícone do executável (chapéu de mago do Cartman) |
| `cartman-bundao.wav` | Áudio do easter egg da aba SOBRE |
| `conversor/` | Conversão de `.wav` para `.wem` e conferência das vozes |

---

## Como compilar (tutorial)

### 1. Requisitos

- Windows 10 ou 11
- **.NET SDK 8** — baixe em https://dotnet.microsoft.com/pt-br/download/dotnet/8.0
  (instale o **SDK**, não só o Runtime)
- Opcional: Git, para clonar o repositório

### 2. Baixe o código

Pelo Git:

```
git clone https://github.com/jhowrob-cyber/south-park-dublado.git
```

Ou clique em **Code → Download ZIP** nesta página e extraia.

### 3. Compile

Abra o **Prompt de Comando** (ou PowerShell) dentro da pasta do projeto e rode:

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

O que esse comando faz:

- `-c Release` — compilação otimizada
- `-r win-x64` — Windows 64 bits
- `--self-contained` + `PublishSingleFile` — gera **um único .exe** que já
  carrega o .NET dentro (quem recebe não precisa instalar nada)

### 4. Resultado

O executável sai em:

```
publish\SouthParkDublado.exe
```

Para o launcher funcionar, a pasta `vozes\` (com os `.wem`, baixada do Nexus)
precisa ficar **ao lado do .exe**, assim:

```
SouthPark-Dublado\
├─ SouthParkDublado.exe
└─ vozes\
   ├─ Cartman\
   ├─ Butters\
   └─ ...
```

### 5. Erros comuns

- **`dotnet` não é reconhecido** — o SDK não foi instalado ou o terminal já
  estava aberto; feche e abra o terminal de novo.
- **Erro de Windows Forms ao compilar** — confira que instalou o SDK 8
  completo (ele já traz o pacote de desktop do Windows).
- **O launcher não acha o jogo** — ele procura a Steam pelo registro do
  Windows; se o jogo estiver em outra biblioteca, ele lê o
  `libraryfolders.vdf` automaticamente.

---

## Créditos

- **Projeto:** JhowRob & MIMO
- **Ajuda de IA:** Claude (Anthropic) — tradução, geração e conferência das vozes
- **Jogo e personagens:** Obsidian Entertainment, Ubisoft e South Park Studios
- **Ferramentas usadas no mod:** VoiceStudio (clonagem de voz), wav2wem
  (pas2k), ww2ogg, encoder Vorbis aoTuV, faster-whisper (transcrição)

## Licença

O código do launcher é [MIT](LICENSE) — use, modifique e compartilhe à
vontade, mantendo o aviso de copyright. A licença cobre **só o código**; o
jogo, os personagens e as vozes originais pertencem aos seus donos.

Exceção: a pasta `conversor/wav2wem-modificado/` é derivada do
[wav2wem](https://github.com/pas2k/wav2wem) e segue a **GPL-2.0**.
