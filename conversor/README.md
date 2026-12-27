# Conversor de vozes (Windows)

Transforma os `.wav` da dublagem em `.wem` que o jogo aceita e confere o resultado.

| Arquivo | O que faz |
|---|---|
| `pipeline_win.py` | Converte `.wav` → `.wem`, ajusta a duração à fala original e valida cada arquivo |
| `conferir_voz.py` | Aponta sons soltos ("né, né, né") e voz fina demais |
| `setup_aprovado.bin` | Cabeçalho Vorbis das falas já testadas no jogo, usado na validação |
| `wav2wem-modificado/` | Código do `wav2wem` com as mudanças que o jogo exige (GPL-2.0) |

## O que precisa ter

- Python 3 e **ffmpeg** no PATH (`conferir_voz.py` também usa `numpy`)
- Uma pasta `tools\` ao lado do `pipeline_win.py` com:
  - `wav2wem.exe`: compile o código de `wav2wem-modificado\` com o [Go](https://go.dev/dl/):
    `go build -o ..\tools\wav2wem.exe .\cmd\wav2wem`
  - `ww2ogg.exe`: do [ww2ogg](https://github.com/hcs64/ww2ogg)
  - `packed_codebooks_aoTuV_603.bin`: copie de `wav2wem-modificado\assets\`
  - `oggenc2.exe` e `libFLAC.dll`: copie de `wav2wem-modificado\assets\`
  - `setup_aprovado.bin`: copie desta pasta

## Como usar

```
python pipeline_win.py <pasta_wavs> <pasta_wem_originais> <pasta_saida>
python conferir_voz.py <pasta_wavs> --referencia amostra.wav
```

Cada `.wav` precisa ter o mesmo nome do `.wem` original. Os originais são só lidos.
Eles vêm da sua própria cópia do jogo e não estão neste repositório.

Opções úteis do `pipeline_win.py`:

- `--max-acelera 1.15`: limite de aceleração. Se a fala não couber, encurte a frase em vez de acelerar.
- `--filtro-kenny`: voz abafada da parka.

## O que aprendemos

- Fala acelerada quase sempre é **texto comprido demais**. Até uns 20 caracteres por segundo soa natural.
- Pedir duração longa para frase curta faz a voz inventar sons. Peça só o tempo de que a frase precisa.
- Gere três ou mais tentativas e escolha pelo texto, pelos sons soltos e pelo tom.

## Licença

Os scripts seguem a licença [MIT](../LICENSE) do repositório. A pasta `wav2wem-modificado/`
é um trabalho derivado de [pas2k/wav2wem](https://github.com/pas2k/wav2wem) e continua sob a
**GPL-2.0** (veja o `LICENSE` dentro dela).
