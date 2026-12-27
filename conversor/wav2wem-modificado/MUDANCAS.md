# Mudancas em relacao ao original

Baseado em https://github.com/pas2k/wav2wem (GPL-2.0). Modificado em dezembro de 2026 por JhowRob & MIMO
para gerar arquivos aceitos por South Park: The Stick of Truth.

- `wem.go`: sem seek table; identificador de codebook igual ao dos originais do jogo; suporte a estereo.
- `encoder.go`: usa o `oggenc` indicado na variavel `WAV2WEM_OGGENC` (ou o do PATH), em vez de extrair o embutido.

O teste `TestGoldenWem` do projeto original nao passa nesta versao, porque ele espera a seek table.
Os demais arquivos estao iguais ao original.
