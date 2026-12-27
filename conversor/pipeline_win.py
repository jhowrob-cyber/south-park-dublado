#!/usr/bin/env python3
"""Pipeline de dublagem do Stick of Truth - versao Windows.

Uso: python pipeline_win.py <wavs_gerados> <wem_originais> <saida>
         [--max-acelera 1.15] [--filtro-kenny] [--modo-antigo] [--jobs 4]

Baseado no pipeline.py do Mimo (mesma receita .wem). Diferencas:
  - ferramentas de Windows, na pasta tools ao lado deste arquivo
  - confere o cabecalho contra o das 1.648 falas aprovadas no jogo (estereo);
    os originais sao quase todos mono e nao servem de referencia
  - nao escreve nada na pasta dos originais
  - corta o silencio das pontas antes de medir a fala
  - acelera no maximo --max-acelera; se ainda sobrar, a fala fica mais longa
    que o original e o relatorio avisa (PASSOU)
  - fala curta: desacelera no maximo 10% e completa com silencio
  - --modo-antigo repete o ajuste de duracao original, para comparacao
"""
import argparse, csv, glob, os, struct, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor

BASE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.join(BASE, 'tools')
WAV2WEM = os.path.join(TOOLS, 'wav2wem.exe')
WW2OGG = os.path.join(TOOLS, 'ww2ogg.exe')
PCB = os.path.join(TOOLS, 'packed_codebooks_aoTuV_603.bin')
ENV = dict(os.environ, WAV2WEM_OGGENC=os.path.join(TOOLS, 'oggenc2.exe'))
SETUP = os.path.join(TOOLS, 'setup_aprovado.bin')
KENNY = 'lowpass=f=950:p=2,lowpass=f=950:p=2,volume=4dB'
CORTE = ('silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.03,areverse,'
         'silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.05,areverse')


def run(cmd):
    return subprocess.run(cmd, capture_output=True, text=True, env=ENV,
                          encoding='utf-8', errors='replace')


def ffmpeg(src, dst, *args):
    r = run(['ffmpeg', '-y', '-v', 'error', '-i', src, *args, dst])
    if r.returncode or not os.path.exists(dst):
        raise RuntimeError('ffmpeg: ' + r.stderr.strip()[-300:])


def dur(path):
    r = run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', path])
    return float(r.stdout.strip())


def decode_wem(wem, out_wav, tmp):
    """.wem -> wav mono 24k. Retorna a duracao, ou None se nao decodificar."""
    ogg = os.path.join(tmp, 'dec.ogg')
    for f in (ogg, out_wav):
        if os.path.exists(f):
            os.remove(f)
    r = run([WW2OGG, wem, '--pcb', PCB, '-o', ogg])
    if r.returncode or not os.path.exists(ogg):
        return None
    try:
        ffmpeg(ogg, out_wav, '-ac', '1', '-ar', '24000')
    except RuntimeError:
        return None
    return dur(out_wav)


def setup_of(wem):
    with open(wem, 'rb') as h:
        d = h.read()
    i = d.find(b'data')
    size = struct.unpack('<I', d[i + 4:i + 8])[0]
    data = d[i + 8:i + 8 + size]
    n = struct.unpack('<H', data[:2])[0]
    return data[2:2 + n]


def atempo(r):
    parts = []
    while r > 2.0:
        parts.append('atempo=2.0'); r /= 2.0
    while r < 0.5:
        parts.append('atempo=0.5'); r /= 0.5
    parts.append(f'atempo={r:.4f}')
    return ','.join(parts)


def process(wav_in, wem_orig, wem_out, op):
    """Retorna dict com status, alvo, final, ritmo e detalhe."""
    res = dict(arquivo=os.path.basename(wem_orig), status='FALHA', alvo='', final='', ritmo='', detalhe='')
    with tempfile.TemporaryDirectory(prefix='dub-') as tmp:
        p = lambda n: os.path.join(tmp, n)
        alvo = decode_wem(wem_orig, p('orig.wav'), tmp)
        if alvo is None:
            res['detalhe'] = 'nao decodifiquei o original'
            return res
        src = wav_in
        if not op.modo_antigo:
            ffmpeg(src, p('corte.wav'), '-af', CORTE)
            if dur(p('corte.wav')) > 0.1:
                src = p('corte.wav')
        ratio = dur(src) / alvo
        if op.modo_antigo:
            ritmo = 0.65 if ratio < 0.55 else ratio
            af = f'atempo=0.65,apad,atrim=0:{alvo:.3f}' if ratio < 0.55 else atempo(ratio)
            esperado = alvo
        else:
            ritmo = min(max(ratio, 0.90), op.max_acelera)
            af = atempo(ritmo)
            esperado = max(alvo, dur(src) / ritmo)
            if ratio < 0.90:
                af += f',apad,atrim=0:{alvo:.3f}'
        if op.filtro_kenny:
            af = KENNY + ',' + af
        ffmpeg(src, p('adj.wav'), '-af', af)
        ffmpeg(p('adj.wav'), p('est.wav'), '-ac', '2', '-ar', '48000')

        with open(SETUP, 'rb') as h:
            ref = h.read()
        res.update(alvo=f'{alvo:.2f}', ritmo=f'{ritmo:.2f}')
        for pad in range(0, 70, 10):
            fonte = p('est.wav')
            if pad:
                fonte = p('pad.wav')
                ffmpeg(p('est.wav'), fonte, '-af', f'apad=pad_dur={pad / 1000}')
            novo = p('novo.wem')
            if os.path.exists(novo):
                os.remove(novo)
            r = run([WAV2WEM, '-o', novo, '-q', '3', '-no-hash', fonte])
            if r.returncode or not os.path.exists(novo):
                res['detalhe'] = (r.stderr or r.stdout).strip()[-200:]
                continue
            got = decode_wem(novo, p('chk.wav'), tmp)
            if got is None:
                res['detalhe'] = 'ww2ogg nao validou'
                continue
            s = setup_of(novo)
            iguais = sum(a == b for a, b in zip(s, ref))
            res.update(final=f'{got:.2f}', detalhe=f'setup {iguais}/{len(ref)}')
            if abs(got - esperado) > 0.25 or s != ref:
                return res
            with open(novo, 'rb') as a, open(wem_out, 'wb') as b:
                b.write(a.read())
            res['status'] = 'PASSOU' if got > alvo + 0.25 else 'OK'
            return res
    return res


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('wavs'); ap.add_argument('originais'); ap.add_argument('saida')
    ap.add_argument('--max-acelera', type=float, default=1.15)
    ap.add_argument('--filtro-kenny', action='store_true')
    ap.add_argument('--modo-antigo', action='store_true')
    ap.add_argument('--jobs', type=int, default=4)
    op = ap.parse_args()
    os.makedirs(op.saida, exist_ok=True)
    wavs = sorted(glob.glob(os.path.join(op.wavs, '*.wav')))
    if not wavs:
        sys.exit('nenhum .wav na pasta de entrada')

    def um(wav):
        nome = os.path.splitext(os.path.basename(wav))[0] + '.wem'
        orig = os.path.join(op.originais, nome)
        if not os.path.exists(orig):
            return dict(arquivo=nome, status='FALHA', alvo='', final='', ritmo='', detalhe='original nao encontrado')
        try:
            return process(wav, orig, os.path.join(op.saida, nome), op)
        except Exception as e:
            return dict(arquivo=nome, status='FALHA', alvo='', final='', ritmo='', detalhe=str(e))

    res = []
    with ThreadPoolExecutor(op.jobs) as ex:
        for r in ex.map(um, wavs):
            res.append(r)
            print('{status} {arquivo}: alvo {alvo}s | final {final}s | ritmo {ritmo}x | {detalhe}'.format(**r), flush=True)
    with open(os.path.join(op.saida, 'relatorio.csv'), 'w', newline='', encoding='utf-8-sig') as h:
        w = csv.DictWriter(h, fieldnames=list(res[0])); w.writeheader(); w.writerows(res)
    falhas = sum(r['status'] == 'FALHA' for r in res)
    print(f'{len(res)} falas, {falhas} falhas, {sum(r["status"] == "PASSOU" for r in res)} mais longas que o original')
    sys.exit(1 if falhas else 0)


if __name__ == '__main__':
    main()
