#!/usr/bin/env python3
"""Procura defeitos comuns de voz gerada por IA em uma pasta de .wav.

Uso: python conferir_voz.py <pasta_wavs> [--referencia amostra.wav] [--limite 1.28]

Aponta:
  - SOM SOLTO: sonzinho curto, separado por silencio, no comeco ou no fim da
    fala (o famoso "ne, ne, ne"). Costuma aparecer quando se pede uma duracao
    longa demais para uma frase curta.
  - VOZ FINA: tom mediano acima de <limite> x o tom da referencia. Sem
    --referencia, compara com a mediana da propria pasta.

E um filtro, nao um juiz: frases que comecam com "Ei," ou "Ah," podem ser
apontadas sem ter defeito. Escute antes de refazer.

Precisa de numpy e do ffmpeg no PATH.
"""
import argparse, glob, os, subprocess, sys
import numpy as np

SR, PASSO = 16000, 320  # quadros de 20 ms


def ler(arq):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', arq, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'],
                       capture_output=True)
    if r.returncode:
        raise RuntimeError(r.stderr.decode(errors='replace')[-200:])
    return np.frombuffer(r.stdout, np.float32)


def trechos(d):
    """Trechos com som: lista de (inicio, fim) em segundos."""
    k = len(d) // PASSO
    if not k:
        return []
    e = np.sqrt((d[:k * PASSO].reshape(k, PASSO) ** 2).mean(1))
    som = e > max(e.max() * .05, .004)
    seg, i = [], 0
    while i < k:
        if not som[i]:
            i += 1
            continue
        j = i
        while j < k and som[j:j + 6].any():
            j += 1
        if j - i >= 2:
            seg.append((i / 50, j / 50))
        i = j
    return seg


def som_solto(d):
    s = trechos(d)
    if len(s) < 2:
        return ''
    onde = []
    if s[0][1] - s[0][0] < .4 and s[1][0] - s[0][1] > .2:
        onde.append('comeco')
    if s[-1][1] - s[-1][0] < .3 and s[-1][0] - s[-2][1] > .2:
        onde.append('fim')
    return '+'.join(onde)


def tom(d):
    """Tom mediano em Hz por autocorrelacao; 0 se nao der para medir."""
    n = (len(d) - 1024) // PASSO
    if n < 8:
        return 0.0
    q = np.stack([d[i * PASSO:i * PASSO + 1024] for i in range(n)])
    q = q - q.mean(1, keepdims=True)
    e = np.sqrt((q ** 2).mean(1))
    jan = np.hanning(1024)
    q = q[e > max(e.max() * .15, .01)] * jan
    if len(q) < 8:
        return 0.0
    ac = lambda x: np.fft.irfft(np.abs(np.fft.rfft(x, 4096)) ** 2)[..., :400]
    r, w = ac(q), ac(jan)
    r = r / (r[:, :1] + 1e-9) / (w / w[0])
    lo, hi = SR // 600, SR // 90
    r = r[:, lo:hi]
    m = r.max(1)
    b = np.argmax(r >= (m * .92)[:, None], 1)
    for i in range(len(b)):
        while b[i] + 1 < r.shape[1] and r[i, b[i] + 1] > r[i, b[i]]:
            b[i] += 1
    p = (SR / (b + lo))[m > .55]
    return float(np.median(p)) if len(p) >= 8 else 0.0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('pasta')
    ap.add_argument('--referencia')
    ap.add_argument('--limite', type=float, default=1.28)
    op = ap.parse_args()
    arqs = sorted(glob.glob(os.path.join(op.pasta, '*.wav')))
    if not arqs:
        sys.exit('nenhum .wav na pasta')
    med = []
    for f in arqs:
        d = ler(f)
        med.append((os.path.basename(f), som_solto(d), tom(d)))
    tons = [t for _, _, t in med if t]
    base = tom(ler(op.referencia)) if op.referencia else (float(np.median(tons)) if tons else 0.0)
    print(f'tom de comparacao: {base:.0f} Hz')
    ruins = 0
    for nome, solto, t in med:
        avisos = ([f'SOM SOLTO ({solto})'] if solto else []) + \
                 ([f'VOZ FINA ({t:.0f} Hz)'] if base and t > base * op.limite else [])
        if avisos:
            ruins += 1
            print(f'{nome}: ' + ', '.join(avisos))
    print(f'{len(med)} falas, {ruins} para escutar')


if __name__ == '__main__':
    main()
