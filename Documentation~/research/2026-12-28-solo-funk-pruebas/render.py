# SOLO-3b: el sonido sale del código del juego (ALWTTT25/Docs/planning/active/solo-sinte/paridad: `python paridad.py` escribe los .f32). Aquí solo se cierra el bucle.
import json, pathlib, subprocess, sys, numpy as np
D = pathlib.Path(__file__).parent; P = pathlib.Path('D:/Projects/ALWTTT25/Docs/planning/active/solo-sinte/paridad'); V = D.parent/'2026-12-28-solo-motor-pruebas'
sys.path.insert(0, str(D.parent/'2026-12-27-solo-sibi-pruebas')); from render import nivel
S = json.load(open(P/'solos.json')); C = json.load(open(V/'casos.json')); SR = 44100; PAD = .25; p = int(PAD*SR)
dur = {k: C['dur'][k] for k in ('banda-eolico', 'banda-dorico')}; dur['funk-antes'] = C['dur']['funk-1']; notas = {'funk-antes': C['notas']['funk-1']}
for k in ('funk-1', 'funk-2', 'figura-1', 'dos-1', 'cambio-1'):
    x = np.fromfile(P/(k+'.f32'), 'f4').astype(float); L = round(32*60/S[k]['bpm']*SR); x[:len(x)-L] += x[L:]; x = x[:L]; x *= .1/nivel(x)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-b:a', '80k', str(D/'audio'/(k+'.mp3'))], input=np.concatenate([x[-p:], x, x[:p]]).astype('f4').tobytes(), check=True)
    dur[k] = L/SR; notas[k] = sorted([round(n[0], 4), round(n[1], 4), *n[2:]] for v in S[k]['voices'] for n in v)
json.dump({'pad': PAD, 'dur': dur, 'notas': notas}, open(D/'casos.json', 'w'))
