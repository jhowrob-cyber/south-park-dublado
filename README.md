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

**Progresso:** 1.648 de 4.228 falas dubladas (39,0%) — 15 personagens.

---

## O que é este repositório

Só o **código do launcher** (`SouthParkDublado.exe`), em C# / WinForms:

- Detecta onde o jogo está instalado (registro da Steam → `libraryfolders.vdf`
  → `appmanifest_213670.acf`)
- Conta quantas falas do pacote já estão instaladas no jogo
- Instala/desinstala as vozes (copia os `.wem` para
  `<jogo>\data_en\global\audio\sound_bank\localization\`)
- Botão **JOGAR**, aba **DUBLAGEM** (instalar por personagem), **SOBRE** com os
  créditos — e um easter egg de voz 😉

As vozes (`.wem`) **não** ficam neste repositório — elas são distribuídas na
página do Nexus Mods, junto do launcher já compilado.

## Estrutura do projeto

| Arquivo | O que é |
|---|---|
| `Program.cs` | Todo o código do launcher (janela, instalação, detecção da Steam) |
| `Launcher.csproj` | Projeto .NET 8 (WinForms, executável único autocontido) |
| `fundo.jpg` | Arte de fundo da janela |
| `icone.ico` | Ícone do executável (chapéu de mago do Cartman) |
| `cartman-bundao.wav` | Áudio do easter egg da aba SOBRE |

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
- **Jogo e personagens:** Obsidian Entertainment, Ubisoft e South Park Studios
- **Ferramentas usadas no mod:** VoiceStudio (clonagem de voz), wav2wem
  (pas2k), ww2ogg, encoder Vorbis aoTuV, faster-whisper (transcrição)

## Licença

O código do launcher é [MIT](LICENSE) — use, modifique e compartilhe à
vontade, mantendo o aviso de copyright. A licença cobre **só o código**; o
jogo, os personagens e as vozes originais pertencem aos seus donos.
