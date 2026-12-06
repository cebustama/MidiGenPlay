# MGP-MEL-OPEN-2 · ronda 3: las palancas ya en el MelodyFigurePlanner REAL (ronda3/notas3.json, sin post-proceso).
# Pedido de Claudio (ronda 2, E): cada prueba en DOS vueltas: la 1.ª no llega, la 2.ª resuelve (Home).
# Escribe ronda3.html. Uso: python build3.py
import json, os
AQUI = os.path.dirname(os.path.abspath(__file__))
notas = json.load(open(os.path.join(AQUI, 'ronda3', 'notas3.json'), encoding='utf-8'))
VARS = {'Door': 'En la puerta', 'NeverRests': 'Nunca descansa', 'NoHome': 'Sin casa', 'Question': 'Pregunta',
        'Cut': 'Se corta', 'Anticipate': 'Se adelanta', 'Everything': 'Todo a la vez'}
RECETA = {'Door': 'fig.ending=Door', 'NeverRests': 'fig.ending=Hanging fig.restless=1', 'NoHome': 'fig.ending=Hanging fig.avoidTonic=1',
          'Question': 'fig.ending=Open fig.questionRise=1', 'Cut': 'fig.cutEnd=1', 'Anticipate': 'fig.anticipate=1',
          'Everything': 'fig.ending=Hanging fig.restless=1 fig.questionRise=1 fig.anticipate=1'}
CASOS = [
    ('A', 'S1', 'Balada', 'Door', 'Una vuelta en la puerta (Re→Si) y otra que entra en Do.'),
    ('B', 'S1', 'Showtime', 'Door', 'Lo mismo con Showtime.'),
    ('C', 'S2', 'Balada', 'Question', 'La pregunta sube a Mi; la segunda vuelta la contesta en Do.'),
    ('D', 'S2', 'Showtime', 'Question', 'Pregunta y respuesta con Showtime.'),
    ('E', 'S2', 'RiseUp', 'Question', 'Pregunta y respuesta con Rise Up.'),
    ('F', 'S2', 'Balada', 'NeverRests', 'Una vuelta de suspensiones sin resolver; la segunda descansa.'),
    ('G', 'S2', 'RiseUp', 'NoHome', 'Una vuelta sin Do; la segunda por fin lo pisa.'),
    ('H', 'S3', 'Showtime', 'Cut', 'La voz calla a mitad del compás 8 y vuelve entera en la segunda vuelta.'),
    ('I', 'S3', 'Balada', 'Cut', 'Lo mismo con la Balada.'),
    ('J', 'S3', 'Balada', 'Anticipate', 'Canta Fa antes de tiempo y la segunda vuelta empieza sobre ese Fa.'),
    ('K', 'S3', 'Showtime', 'Anticipate', 'La anticipación con Showtime.'),
    ('L', 'S4', 'Balada', 'Everything', 'Todo a la vez en la 1.ª vuelta; la 2.ª llega a casa.'),
    ('M', 'S4', 'Showtime', 'Everything', 'Todo a la vez con Showtime.'),
    ('N', 'S4', 'RiseUp', 'Everything', 'Todo a la vez con Rise Up.'),
    ('O', 'S4', 'Blues', 'Everything', 'Todo a la vez con el Blues (ojo: el Blues ya choca con el Ōdō en Home).'),
]
GRUPOS = {'S1': 'S1 · En la puerta', 'S2': 'S2 · La frase entera', 'S3': 'S3 · La costura del bucle', 'S4': 'S4 · Todo a la vez'}
PROGS = {'RR': {'name': 'IV–V–iii–vi', 'chords': [[53, 57, 60], [55, 59, 62], [52, 55, 59], [57, 60, 64]], 'roots': [41, 43, 40, 45], 'labels': ['F', 'G', 'Em', 'Am']}}
def shift(ns, beats, bars):
    return [dict(n, s=n['s'] + beats, bar=n['bar'] + bars) for n in ns]
casos = []
for (l, g, c, v, q) in CASOS:
    home, lev = notas[f'{c}|RR|Home']['notes'], notas[f'{c}|RR|{v}']['notes']
    casos.append({'l': l, 'g': g, 'carta': c, 'prog': 'RR', 'var': v, 'bars': 16,
                  't': f'{c} · {VARS[v]}', 'q': q + f' Receta del Banco: «melody card=… {RECETA[v]}».', 'tag': 'motor', 'fig': notas[f'{c}|RR|Home']['figure'],
                  'A': home + shift(home, 32, 8), 'B': lev + shift(home, 32, 8)})
INTRO = ('<p>Ronda 3 de <b>MGP-MEL-OPEN-2</b>: las palancas que te gustaron ya están <b>en el MelodyFigurePlanner real</b>, sin post-proceso. '
         'Como pediste en la ronda 2, cada prueba dura <b>dos vueltas</b> del Ōdō <b>IV–V–iii–vi</b>: en <b>B</b>, la 1.ª no llega y la 2.ª resuelve. <b>A</b> son dos vueltas de Home.</p>'
         '<p class="muted">«Final» toca los compases 6–8 de la 1.ª vuelta y entra en la 2.ª. El dibujo muestra los compases 6–8 de la 1.ª. Fuera quedan el Grito (sin la voz de Ziggy no se puede juzgar: pruébalo en el Banco con la receta) '
         'y «Fuera» (descartada). En el motor, <code>endingChance</code> decide cuántas canciones no llegan; aquí se oye siempre la vuelta que no llega.</p>')
data = json.dumps({'casos': casos, 'grupos': GRUPOS, 'progs': PROGS, 'varNames': VARS, 'title': 'No llegar · ronda 3',
                   'intro': INTRO, 'key': 'mgp-no-llegar-r3-2026-12-06', 'prefix': 'NO-LLEGAR-R3'}, ensure_ascii=False)
tpl = open(os.path.join(AQUI, 'plantilla.html'), encoding='utf-8').read()
open(os.path.join(AQUI, 'ronda3.html'), 'w', encoding='utf-8').write(tpl.replace('/*DATA*/null', data))
print(len(casos), 'casos')
