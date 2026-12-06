# MGP-MEL-OPEN-1 · página de oído «No llegar». Lee volcado/notas.json (MelodyFigurePlanner REAL por dotnet)
# y escribe index.html con los casos. Uso: python build.py
import json, os
AQUI = os.path.dirname(os.path.abspath(__file__))
notas = json.load(open(os.path.join(AQUI, 'volcado', 'notas.json'), encoding='utf-8'))

# (letra, grupo, carta, progresión, variante, título, qué escuchar, etiqueta)
CASOS = [
    ('A', 'D1', 'Balada', 'RR', 'Open', 'Balada · Abierto', 'La última nota cae en Mi (la 3.ª de la tonalidad) en vez de Do. ¿Se queda flotando sobre el vi?', 'motor'),
    ('B', 'D1', 'Blues', 'RR', 'Open', 'Blues · Abierto', 'Lo mismo con swing y más silencio. ¿El final suena a pregunta?', 'motor'),
    ('C', 'D1', 'Showtime', 'RR', 'Open', 'Showtime · Abierto', 'Una figura más movida. ¿Pide volver a empezar?', 'motor'),
    ('D', 'D1', 'RiseUp', 'RR', 'Open', 'Rise Up · Abierto', 'Rise Up sube hasta la cumbre: aquí la cumbre deja de ser Do.', 'motor'),
    ('E', 'D1', 'Grito', 'RR', 'Open', 'Grito (riff) · Abierto', 'El riff grave: el golpe final en Mi en vez de Do.', 'motor'),
    ('F', 'D2', 'Balada', 'RR', 'ChordRoot', 'Balada · Raíz del acorde', 'Cae en La, la raíz del vi: «otra casa», la menor relativa. ¿Suena a cierre triste o a no llegar?', 'motor'),
    ('G', 'D2', 'Showtime', 'RR', 'ChordRoot', 'Showtime · Raíz del acorde', 'La en vez de Do, una tercera más abajo.', 'motor'),
    ('H', 'D2', 'Grito', 'RR', 'ChordRoot', 'Grito (riff) · Raíz del acorde', 'El riff acaba en su propio pedal (La).', 'motor'),
    ('I', 'D3', 'Balada', 'RR', 'Hanging', 'Balada · Colgada', 'Acaba en Re, que no es del acorde: la frase se queda en el aire. ¿Demasiado?', 'motor'),
    ('J', 'D3', 'Blues', 'RR', 'Hanging', 'Blues · Colgada', 'Re sobre La menor: una suspensión sin resolver.', 'motor'),
    ('K', 'D3', 'Showtime', 'RR', 'Hanging', 'Showtime · Colgada', 'Re en la cumbre: ¿tensión que invita al siguiente loop?', 'motor'),
    ('L', 'D4', 'Balada', 'RR7', 'Open', 'Balada · Abierto, con séptimas', 'IVmaj7–V7–iiim7–vim7, el color japonés: la misma melodía que el caso A; cambian los acordes. Mi sobre Am7.', 'motor'),
    ('M', 'D4', 'Blues', 'RR7', 'Open', 'Blues · Abierto, con séptimas', 'La misma melodía que el caso B, ahora con séptimas.', 'motor'),
    ('N', 'D4', 'Blues', 'RR7', 'Hanging', 'Blues · Colgada, con séptimas', 'Re sobre Am7 (la 11.ª): con séptimas, ¿la colgada suena más natural?', 'motor'),
    ('O', 'D5', 'Showtime', 'AXIS', 'Open', 'Referencia · Axis, Abierto', 'I–V–vi–IV acaba en IV. Home cae en Do sobre Fa; Abierto, en La. ¿Vale también fuera del Ōdō?', 'referencia'),
    ('P', 'D5', 'Grito', 'AXIS', 'ChordRoot', 'Referencia · Axis, Raíz', 'El riff acaba en Fa, la raíz del IV.', 'referencia'),
]
GRUPOS = {
    'D1': 'D1 · Abierto (Open): una nota del acorde que no es la tónica',
    'D2': 'D2 · Raíz del acorde (ChordRoot): la raíz del acorde que suena',
    'D3': 'D3 · Colgada (Hanging): la 2.ª de la escala, sobre cualquier acorde',
    'D4': 'D4 · Con séptimas: el Ōdō como suena en Japón',
    'D5': 'D5 · Referencia: otra progresión',
}
PROGS = {
    'RR': {'name': 'IV–V–iii–vi', 'chords': [[53, 57, 60], [55, 59, 62], [52, 55, 59], [57, 60, 64]], 'roots': [41, 43, 40, 45], 'labels': ['F', 'G', 'Em', 'Am']},
    'RR7': {'name': 'IVmaj7–V7–iiim7–vim7', 'chords': [[53, 57, 60, 64], [55, 59, 62, 65], [52, 55, 59, 62], [57, 60, 64, 67]], 'roots': [41, 43, 40, 45], 'labels': ['Fmaj7', 'G7', 'Em7', 'Am7']},
    'AXIS': {'name': 'I–V–vi–IV', 'chords': [[48, 52, 55], [55, 59, 62], [57, 60, 64], [53, 57, 60]], 'roots': [36, 43, 45, 41], 'labels': ['C', 'G', 'Am', 'F']},
}
casos = []
for (l, g, c, p, v, t, q, tag) in CASOS:
    a, b = notas[f'{c}|{p}|Home'], notas[f'{c}|{p}|{v}']
    casos.append({'l': l, 'g': g, 'carta': c, 'prog': p, 'var': v, 't': t, 'q': q, 'tag': tag, 'fig': a['figure'], 'A': a['notes'], 'B': b['notes']})
data = json.dumps({'casos': casos, 'grupos': GRUPOS, 'progs': PROGS}, ensure_ascii=False)
tpl = open(os.path.join(AQUI, 'plantilla.html'), encoding='utf-8').read()
open(os.path.join(AQUI, 'index.html'), 'w', encoding='utf-8').write(tpl.replace('/*DATA*/null', data))
print(len(casos), 'casos;', len(data) // 1024, 'KB de datos')
