# SOLO-3: lo que compone el motor (motor.json) con los sonidos de SOLO-2. notas/ (dotnet run) → `python render.py` → build.py → smoke.js
import importlib.util, json, pathlib, subprocess, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
D = pathlib.Path(__file__).parent; sys.path.insert(0, str(D.parent/'2026-12-27-solo-sibi-pruebas'))
_s = importlib.util.spec_from_file_location('solo2', D.parent/'2026-12-28-solo-caracteres-pruebas'/'render.py'); R2 = importlib.util.module_from_spec(_s); _s.loader.exec_module(R2)
from sf2 import *
R1 = R2.R1; PAD = .25; R1.CAN['mayor'] = dict(bpm=108, ac=[[0, 4, 7], [7, 11, 2], [9, 0, 4], [5, 9, 0]], raiz=[0, 7, 9, 5]); R2.ESC['mayor'] = [0, 2, 4, 5, 7, 9, 11]
EN = {'flotante': 'Floating', 'eco': 'Echo', 'funk': 'Funk', 'monstruo': 'Monster', 'gesto': 'Gesture'}
def pistas():   # clave: (canción, [(personaje, notas)]). Semillas 1 y 2, sin elegir
    M = json.load(open(D/'motor.json')); m = lambda k, c, s: M[EN[k]+'-'+c][s-1]; P = {}
    for k, c in (('flotante', 'eolico'), ('eco', 'eolico'), ('funk', 'dorico'), ('monstruo', 'dorico'), ('gesto', 'eolico')):
        P[k+'-0'] = (c, [(k, R2.frase(k))]); P[k+'-1'] = (c, [(k, m(k, c, 1))]); P[k+'-2'] = (c, [(k, m(k, c, 2))])
    for k in ('flotante', 'funk', 'monstruo'): P[k+'-m'] = ('mayor', [(k, m(k, 'mayor', 1))])
    parte = lambda a, b, s: ('eolico', [(a, [x for x in m(a, 'eolico', s) if x[0] < 16]), (b, [x for x in m(b, 'eolico', s) if x[0] >= 16])])
    P['flo-mon'] = parte('flotante', 'monstruo', 1); P['ges-eco'] = parte('gesto', 'eco', 1); return P
SON = {k: v[2] for k, v in R2.pistas().items()}
def hacer(k):
    if k.startswith('banda-'): c = k[6:]; x = R1.banda(Banco(R1.BANCO), c); x *= .055/R1.nivel(x)
    else:
        c, V = pistas()[k]; x = 0
        for quien, N in V:
            voces = [N]+([R2.eco(c, N, .75*i, g) for i, g in ((1, .6), (2, .36), (3, .2))] if quien == 'eco' else [])
            y = sum(R2.sinte(c, n, **SON[quien]) for n in voces if n); x = x+y*.1/R1.nivel(y)
        x *= .1/R1.nivel(x)
    p = int(PAD*SR); y = np.concatenate([x[-p:], x, x[:p]]); (D/'audio').mkdir(exist_ok=True)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-b:a', '80k', str(D/'audio'/(k+'.mp3'))], input=y.astype('f4').tobytes(), check=True)
    return k, float(abs(x).max()), len(x)/SR
if __name__ == '__main__':
    P = pistas()
    with ProcessPoolExecutor(8) as ex: R = list(ex.map(hacer, ['banda-eolico', 'banda-dorico', 'banda-mayor', *P]))
    for r in R: print('%-13s pico %.2f  %.2f s' % r)
    json.dump({'pad': PAD, 'dur': {k: d for k, _, d in R}, 'notas': {k: [n for _, N in v[1] for n in N] for k, v in P.items()}}, open(D/'casos.json', 'w'))
