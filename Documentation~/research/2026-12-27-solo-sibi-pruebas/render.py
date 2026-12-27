# Toca los casos con el banco del juego y escribe audio/*.mp3 y casos.json. `python render.py` (menos de un minuto).
import json, pathlib, subprocess, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
from sf2 import *
D = pathlib.Path(__file__).parent; BANCO = D.parents[2]/'Soundfonts'/'ALWTTT.sf2'; PAD = .25
CAN = {'eolico': dict(bpm=100, ac=[[0, 3, 7], [8, 0, 3], [3, 7, 10], [10, 2, 5]], raiz=[0, 8, 3, 10]),
       'dorico': dict(bpm=116, ac=[[0, 3, 7], [5, 9, 0]]*2, raiz=[0, 5, 0, 5])}
BUCLE = 32
def glides(N, modo):   # port de MelodyGlidePlanner.Plan: 0,15 tiempos, media nota como mucho, rango de 2 semitonos
    G, fin = {}, -1
    for i in range(1, len(N)):
        a, b = N[i-1], N[i]; k = a[2]-b[2]
        if k == 0 or abs(k) > 12 or b[0]-(a[0]+a[1]) < -1e-6 or b[0] < fin-1e-6 or modo == 'no' or (modo == 'ligadas' and not b[4]): continue
        l = min(.15, b[1]*.5); G[i] = (max(-2, min(2, k)), l); fin = b[0]+l
    return G
def mezcla(buf, x, t, L):   # la cola que sobra vuelve al principio: el bucle no se corta
    i = (int(t*SR)+np.arange(len(x))) % L; np.add.at(buf, i, x)
def solo(bk, c, N, prog, modo, vib):
    q = 60/CAN[c]['bpm']; L = round(BUCLE*q*SR); buf = np.zeros(L); G = glides(N, modo)
    for i, (b, d, m, v, s) in enumerate(N):
        k, l = G.get(i, (0, 1)); ds = max(.06, d*q)
        def bend(t):
            y = k*np.maximum(0, 1-t/(l*q))
            return y+(.35*np.clip((t-.22)/.3, 0, 1)*np.sin(2*np.pi*5.5*t) if vib and ds > .5 else 0)
        mezcla(buf, nota(bk, prog, m, v, ds, bend), b*q, L)
    return buf
def sinte(c, N):   # voz propia: dos sierras algo desafinadas y una cuadrada grave, filtro resonante que se abre en cada ataque, vibrato
    q = 60/CAN[c]['bpm']; L = round(BUCLE*q*SR); T = L+SR; t = np.arange(T)/SR; p = np.full(T, float(N[0][2])); amp = np.zeros(T); fe = np.zeros(T); vb = np.zeros(T); on = 0
    for i, (b, d, m, v, s) in enumerate(N):
        a = int(b*q*SR); e = int((b+d)*q*SR); lig = s and i and abs(N[i-1][0]+N[i-1][1]-b) < 1e-3; u = (np.arange(a, T)-a)/SR
        p[a:] = m+((N[i-1][2]-m)*np.exp(-u/.022) if lig else 0)
        if not lig: on = v/127; fe[a:] = np.exp(-u/.28)*on
        amp[a:e] = on; vb[a:e] = np.clip((u[:e-a]-.22)/.3, 0, 1) if d*q > .5 else 0
    amp = lfilter([1-np.exp(-1/(.006*SR))], [1, -np.exp(-1/(.006*SR))], amp)
    p = p+.3*vb*np.sin(2*np.pi*5.3*t)
    def osc(m, cua=False):
        dt = 440*2**((m-69)/12)/SR; ph = np.cumsum(dt) % 1
        def bl(x): return np.where(x < dt, -(x/dt-1)**2, np.where(x > 1-dt, ((x-1)/dt+1)**2, 0))
        y = 2*ph-1-bl(ph); h = (ph+.5) % 1; return y-(2*h-1-bl(h)) if cua else y
    x = osc(p-.05)+osc(p+.05)+.5*osc(p-12, True); fc = np.minimum(9000, 440*2**((p-69)/12)*1.6+4200*fe+700*vb)
    x = paso_bajo(paso_bajo(x, fc, .8), fc, 2.2)*amp; buf = np.zeros(L); mezcla(buf, x, 0, L); return buf
def banda(bk, c):
    C = CAN[c]; q = 60/C['bpm']; L = round(BUCLE*q*SR); buf = np.zeros(L); P = lambda g, b, *a, **k: mezcla(buf, g*nota(bk, *a, **k), b*q, L)
    for b in range(0, BUCLE, 4):
        i = b//4 % 4; r = 36+C['raiz'][i]; r -= 12 if r > 43 else 0
        for m in C['ac'][i]: P(.5, b, 89, 60+m-(12 if m > 7 else 0), 84, 3.9*q)
        for x, d, m in ((0, 1.4, 0), (1.5, .5, 0), (2, 1, 7), (3, .5, 0), (3.5, .5, 12)): P(1, b+x, 33, r+m, 100, d*q*.92)
        for x in (0, 1.5, 2.5) if c == 'dorico' else (0, 2.5): P(.9, b+x, 0, 36, 110, .3, bank=128)
        for x in (1, 3): P(.8, b+x, 0, 38, 104, .3, bank=128)
        for x in range(8): P(.5, b+x/2, 0, 42, 84 if x % 2 else 100, .2, bank=128)
    return buf
def nivel(x):   # volumen medio con ponderación A, solo donde suena
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1/SR)+1e-9; A = 1.2589*12194**2*f**4/((f*f+20.6**2)*(f*f+12194**2)*np.sqrt((f*f+107.7**2)*(f*f+737.9**2)))
    y = np.fft.irfft(X*A, len(x)); e = (y[:len(y)//2205*2205].reshape(-1, 2205)**2).mean(1); return np.sqrt(e[e > e.max()*1e-3].mean())
FIG = lambda k: [[b, d, m+72, v, s] for b, d, m, v, s in k]
def pistas():
    n = json.load(open(D/'notas.json')); f = json.load(open(D/'figura.json')); E = FIG(n['eolico-base']); s = f['eolico-base'].index(n['eolico-base'])
    return {'eol-hoy': ('eolico', n['eolico-hoy'], 81, 'todas', 0), 'eol-fig': ('eolico', E, 81, 'ligadas', 0), 'dor-hoy': ('dorico', n['dorico-hoy'], 80, 'todas', 0), 'dor-fig': ('dorico', FIG(n['dorico-base']), 80, 'ligadas', 0),
        'eol-corre': ('eolico', FIG(f['eolico-mucho'][s]), 81, 'ligadas', 0), 'eol-resbala': ('eolico', E, 81, 'todas', 0), 'eol-vib': ('eolico', E, 81, 'ligadas', 1),
        **{'t'+str(p): ('eolico', E, p, 'ligadas', 0) for p in (79, 82, 84, 85)}, 'sinte': ('eolico', E, None, 'ligadas', 1)}
def hacer(k):
    bk = Banco(BANCO)
    if k.startswith('banda-'): c = k[6:]; x = banda(bk, c); x *= .055/nivel(x)
    else: c, N, prog, modo, vib = pistas()[k]; x = sinte(c, N) if prog is None else solo(bk, c, N, prog, modo, vib); x *= .1/nivel(x)
    p = int(PAD*SR); y = np.concatenate([x[-p:], x, x[:p]]); (D/'audio').mkdir(exist_ok=True)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-b:a', '96k', str(D/'audio'/(k+'.mp3'))], input=y.astype('f4').tobytes(), check=True)
    return k, float(abs(x).max()), len(x)/SR
if __name__ == '__main__':
    P = pistas()
    with ProcessPoolExecutor(6) as ex: R = list(ex.map(hacer, ['banda-eolico', 'banda-dorico', *P]))
    for r in R: print('%-13s pico %.2f  %.2f s' % r)
    json.dump({'pad': PAD, 'dur': {k: d for k, _, d in R}, 'notas': {k: v[1] for k, v in P.items()}, 'bpm': {c: v['bpm'] for c, v in CAN.items()}}, open(D/'casos.json', 'w'))
