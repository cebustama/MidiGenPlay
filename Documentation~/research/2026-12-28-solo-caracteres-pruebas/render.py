# SOLO-2: caracteres del solo, con el sinte aprobado y sus variantes. `python render.py` → build.py → smoke.js
import json, pathlib, subprocess, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
D = pathlib.Path(__file__).parent; sys.path.insert(0, str(D.parent/'2026-12-27-solo-sibi-pruebas'))
import importlib.util
_s = importlib.util.spec_from_file_location('solo1', D.parent/'2026-12-27-solo-sibi-pruebas'/'render.py'); R1 = importlib.util.module_from_spec(_s); _s.loader.exec_module(R1)
from sf2 import *
CAN, BUCLE, PAD = R1.CAN, R1.BUCLE, .25; ESC = {'eolico': [0, 2, 3, 5, 7, 8, 10], 'dorico': [0, 2, 3, 5, 7, 9, 10]}
acorde = lambda c, b: CAN[c]['ac'][int(b//4+1e-9) % 4]
def sinte(c, N, ataque=.006, suelta=.006, fcaida=.28, fenv=4200, ftecla=1.6, q2=2.2, vib=.3, vibt=.22, vibhz=5.3, glide=.022, todas=False, bend=0, sierra=1, cuad=0, sub=.5):
    q = 60/CAN[c]['bpm']; L = round(BUCLE*q*SR); T = L+SR; t = np.arange(T)/SR; p = np.full(T, float(N[0][2])); amp = np.zeros(T); fe = np.zeros(T); vb = np.zeros(T); on = 0
    for i, (b, d, m, v, s) in enumerate(N):
        a = int(b*q*SR); e = min(T, int((b+d)*q*SR)); lig = s and i and abs(N[i-1][0]+N[i-1][1]-b) < 1e-3; u = (np.arange(a, T)-a)/SR; larga = d*q > .5
        p[a:] = m+((N[i-1][2]-m)*np.exp(-u/glide) if i and (lig or todas) else 0)
        if bend and larga and not lig: p[a:] -= bend*(1-np.clip(u/.2, 0, 1)**2*(3-2*np.clip(u/.2, 0, 1)))
        if not lig: on = v/127; fe[a:] = np.exp(-u/fcaida)*(1-np.exp(-u/ataque))*on
        amp[a:e] = on; vb[a:e] = np.clip((u[:e-a]-vibt)/.3, 0, 1) if larga else 0
    y = np.empty(T); z = 0.; ka, ks = 1-np.exp(-1/(ataque*SR)), 1-np.exp(-1/(suelta*SR))
    for i, x in enumerate(amp.tolist()): z += (ka if x > z else ks)*(x-z); y[i] = z
    p = p+vib*vb*np.sin(2*np.pi*vibhz*t)
    def osc(m, cu=False):
        dt = 440*2**((m-69)/12)/SR; ph = np.cumsum(dt) % 1
        bl = lambda x: np.where(x < dt, -(x/dt-1)**2, np.where(x > 1-dt, ((x-1)/dt+1)**2, 0)); o = 2*ph-1-bl(ph); h = (ph+.5) % 1; return o-(2*h-1-bl(h)) if cu else o
    x = sierra*(osc(p-.05)+osc(p+.05))+(cuad*osc(p, True) if cuad else 0)+sub*osc(p-12, True)
    fc = np.minimum(9000, 440*2**((p-69)/12)*ftecla+fenv*fe+700*vb); x = paso_bajo(paso_bajo(x, fc, .8), fc, q2)*y; buf = np.zeros(L); R1.mezcla(buf, x, 0, L); return buf
def eco(c, N, cada, g):   # el eco escrito en notas: solo repite lo que cabe en el acorde que suena entonces
    E = sorted([(b+cada) % BUCLE, min(d, .6), m, v*g, 0] for b, d, m, v, s in N if m % 12 in acorde(c, (b+cada) % BUCLE)); return E
def tercera(c, m):   # una tercera de la escala por debajo
    S = ESC[c]; i = S.index(m % 12); return m-(m % 12)+S[(i-2) % 7]-(12 if i < 2 else 0)
# Frases originales del agente (tiempo, duración, nota; «s» = ligada a la anterior), con los rasgos de cada referencia. No las compone el motor.
FRASES = {
 'flotante': '1 3 67, 5 .5 68, 5.5 .5 70 s, 6 2 72 s, 9 1.5 70, 10.5 1.2 67 s, 12.5 2.7 65, 17 3 67, 21 .5 72, 21.5 .5 74 s, 22 2 75 s, 24.5 .5 77, 25 .5 79 s, 25.5 2.5 82 s, 28.5 .5 80, 29 2.6 77 s',
 'eco': '0 .4 72, .5 .4 75, 1.5 .4 79, 4 .4 80, 4.5 .4 75, 5.5 .4 72, 8 .4 70, 8.5 .4 75, 9.5 .4 79, 12 .4 77, 12.5 .4 74, 13.5 1 70, 16 .4 72, 16.5 .4 75, 17.5 .4 79, 18.25 .4 84, 20 .4 80, 20.5 .4 84, 21.5 .4 75, 24 .4 82, 24.5 .4 79, 25.5 .4 75, 28 .4 77, 28.5 .4 82, 29.5 1.2 86',
 'funk': '0 .25 72, .75 .25 70, 1 .5 72, 2.25 .25 67, 2.5 .25 70, 3 .25 72, 3.5 .25 75, 4 .75 77, 5.25 .25 75, 5.5 .25 72, 6 .25 69, 6.75 .25 72, 8 .25 72, 8.75 .25 70, 9 .5 72, 10.25 .25 67, 10.5 .25 70, 11 .25 72, 11.5 .25 75, 12 .25 77, 12.25 .25 79, 12.75 .25 77, 13.25 .25 75, 13.5 .5 72, 14.5 .25 69, 15 .25 72, 15.5 .25 74, 16 .25 72, 16.75 .25 70, 17 .5 72, 18.25 .25 67, 18.5 .25 70, 19 .25 72, 19.5 .25 75, 20 .75 81, 21.25 .25 79, 21.5 .25 77, 22 .25 75, 22.75 .25 72, 24 .25 72, 24.25 .25 74, 24.5 .25 75, 24.75 .25 77, 25.25 .5 79, 26.25 .25 82, 26.5 .25 79, 27 .25 77, 27.5 .25 75, 28 .25 77, 28.75 .25 74, 29 .5 72, 30 1.2 72',
 'monstruo': '0 .5 48, .5 .25 48, 1 .5 51, 1.5 2 55, 4 .5 53, 4.5 .25 53, 5 .5 57, 5.5 2 60, 8 .5 48, 8.5 .25 48, 9 .5 51, 9.5 2 55, 12 .5 60, 12.5 .5 57, 13 .5 53, 13.5 2.2 57, 16 .5 60, 16.5 .25 60, 17 .5 63, 17.5 2 67, 20 .5 65, 20.5 .25 65, 21 .5 69, 21.5 2.2 72, 24 .5 75, 24.5 .5 72, 25 .5 70, 25.5 2.2 67, 28 .5 65, 28.5 .5 63, 29 .5 57, 29.5 2.2 60',
 'gesto': '0 3.6 48, 4 3.6 51, 8 3.6 55, 12 4 50, 16 4 72, 20 2 75, 22 2 80, 24 4 79, 28 2 77, 30 1.8 74'}
def frase(k):
    N = []
    for z in FRASES[k].split(','): w = z.split(); d = float(w[1]); N.append([float(w[0]), d, int(w[2]), 104 if d >= 1 or float(w[0]) % 4 == 0 else 88, int(len(w) > 3)])
    return N
def pistas():
    P1 = R1.pistas(); E, X = P1['eol-fig'][1], P1['dor-fig'][1]   # los solos aprobados en SOLO-1, los mismos
    dos = [[b, d, tercera('eolico', m), v*.75, s] for b, d, m, v, s in E if b >= 16]; ec = frase('eco')
    return {'eol-base': ('eolico', [E], {}), 'dor-base': ('dorico', [X], {}),
        'flotante': ('eolico', [frase('flotante')], dict(ataque=.09, suelta=.12, fcaida=1.1, fenv=2200, q2=1.3, vib=.45, vibt=.45, vibhz=4.8, glide=.07)),
        'eco': ('eolico', [ec, eco('eolico', ec, .75, .6), eco('eolico', ec, 1.5, .36), eco('eolico', ec, 2.25, .2)], dict(fcaida=.16, suelta=.03)),
        'funk': ('dorico', [frase('funk')], dict(fcaida=.09, fenv=5200, ftecla=1.2, q2=4, vib=.2, sierra=.6, cuad=.8)),
        'monstruo': ('dorico', [frase('monstruo')], dict(fcaida=.4, fenv=3400, ftecla=1.8, q2=4.5, vib=.5, bend=2, cuad=.6, sub=.9)),
        'gesto': ('eolico', [frase('gesto')], dict(ataque=.015, suelta=.06, fcaida=.8, fenv=3000, q2=1.6, vib=.35, vibt=.4, glide=.13, todas=True, sierra=.4, cuad=1, sub=.6)),
        'bend': ('eolico', [E], dict(bend=2)), 'dos': ('eolico', [E, dos], {})}
def hacer(k):
    if k.startswith('banda-'): c = k[6:]; x = R1.banda(Banco(R1.BANCO), c); x *= .055/R1.nivel(x)
    else: c, V, par = pistas()[k]; x = sum(sinte(c, N, **par) for N in V if N); x *= .1/R1.nivel(x)
    p = int(PAD*SR); y = np.concatenate([x[-p:], x, x[:p]]); (D/'audio').mkdir(exist_ok=True)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-b:a', '96k', str(D/'audio'/(k+'.mp3'))], input=y.astype('f4').tobytes(), check=True)
    return k, float(abs(x).max()), len(x)/SR
if __name__ == '__main__':
    P = pistas()
    for k, (c, V, _) in P.items(): print('%-9s rango %d..%d' % (k, min(x[2] for N in V for x in N), max(x[2] for N in V for x in N)), 'voces', [len(N) for N in V], 'solapes', sum(p[0]+p[1] > n[0]+1e-6 for p, n in zip(V[0], V[0][1:])), 'fuera de escala', sum(x[2] % 12 not in ESC[c] for N in V for x in N),
        'fuera del acorde %.0f %%' % (100*sum(x[1] for x in V[0] if x[2] % 12 not in acorde(c, x[0]))/sum(x[1] for x in V[0])), 'del tiempo suena %.0f %%' % (100*sum(x[1] for x in V[0])/32))
    with ProcessPoolExecutor(6) as ex: R = list(ex.map(hacer, ['banda-eolico', 'banda-dorico', *P]))
    for r in R: print('%-13s pico %.2f  %.2f s' % r)
    json.dump({'pad': PAD, 'dur': {k: d for k, _, d in R}, 'notas': {k: (sorted(v[1][0]+v[1][1]) if k == 'dos' else v[1][0]) for k, v in P.items()}, 'bpm': {c: v['bpm'] for c, v in CAN.items()}}, open(D/'casos.json', 'w'))
