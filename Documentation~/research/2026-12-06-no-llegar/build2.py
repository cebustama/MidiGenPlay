# MGP-MEL-OPEN-1 · ronda 2 de la página de oído («las composiciones más raras y sorprendentes»).
# Lee ronda2/notas2.json (planificador REAL + prototipos de palancas) y escribe ronda2.html. Uso: python build2.py
import json, os
AQUI = os.path.dirname(os.path.abspath(__file__))
notas = json.load(open(os.path.join(AQUI, 'ronda2', 'notas2.json'), encoding='utf-8'))
VARS = {'NeverRests': 'Nunca descansa', 'NoHome': 'Sin casa', 'Question': 'Pregunta', 'Cut': 'Se corta', 'Door': 'En la puerta',
        'Anticipate': 'Se adelanta', 'Outside': 'Fuera', 'Everything': 'Todo a la vez', 'Home': 'Home + bajo que empuja'}
# (letra, grupo, carta, palanca, bajo que empuja, título, qué escuchar)
CASOS = [
    ('A', 'R1', 'Balada', 'Outside', False, 'Balada · Fuera', 'Acaba en Fa♯, la 4.ª aumentada: una nota que no es de la escala. ¿Sorpresa buena o error?'),
    ('B', 'R1', 'Showtime', 'Outside', False, 'Showtime · Fuera', 'El mismo Fa♯ en una figura más movida.'),
    ('C', 'R1', 'Balada', 'Door', False, 'Balada · En la puerta', 'Baja de Re a Si, la sensible que empuja a Do, y se queda ahí.'),
    ('D', 'R1', 'Blues', 'Door', False, 'Blues · En la puerta', 'Si sobre La menor, con swing: ¿suena a puerta entreabierta?'),
    ('E', 'R2', 'Balada', 'NeverRests', False, 'Balada · Nunca descansa', 'Cada final de frase cae en una nota que no es de su acorde: ocho compases de suspensiones sin resolver.'),
    ('F', 'R2', 'Showtime', 'NeverRests', False, 'Showtime · Nunca descansa', 'Lo mismo con Showtime: ¿inquietante o desafinado?'),
    ('G', 'R2', 'Balada', 'NoHome', False, 'Balada · Sin casa', 'El Do no suena en todo el bucle: cada Do pasa a Si o Re. La melodía rodea la casa sin pisarla.'),
    ('H', 'R2', 'RiseUp', 'NoHome', False, 'Rise Up · Sin casa', 'Rise Up sin Do: la cumbre también es otra.'),
    ('I', 'R2', 'Balada', 'Question', False, 'Balada · Pregunta', 'Las tres últimas notas suben Do–Re–Mi: el final pregunta en vez de afirmar.'),
    ('J', 'R2', 'Showtime', 'Question', False, 'Showtime · Pregunta', 'La misma subida en Showtime.'),
    ('K', 'R2', 'Grito', 'Question', False, 'Grito (riff) · Pregunta', 'El riff grave remata subiendo Do–Re–Mi.'),
    ('L', 'R3', 'Balada', 'Cut', False, 'Balada · Se corta', 'La voz calla en mitad del último compás: el bucle vuelve sobre un hueco.'),
    ('M', 'R3', 'Showtime', 'Cut', False, 'Showtime · Se corta', 'Lo mismo con Showtime.'),
    ('N', 'R3', 'Balada', 'Anticipate', False, 'Balada · Se adelanta', 'En el «y» del 4 la voz ya canta Fa, el acorde con que vuelve el bucle: nunca llega porque ya se fue.'),
    ('O', 'R3', 'Blues', 'Anticipate', False, 'Blues · Se adelanta', 'La anticipación con swing.'),
    ('P', 'R3', 'Balada', 'Home', True, 'Balada · Solo el bajo empuja', 'La melodía de hoy, pero el bajo baja La–Sol–Mi y cae en Fa: ¿basta con el bajo?'),
    ('Q', 'R4', 'Balada', 'Everything', True, 'Balada · Todo a la vez', 'Suspensiones en cada frase, subida final a Re, anticipa Fa y el bajo empuja. Lo más raro.'),
    ('R', 'R4', 'Blues', 'Everything', True, 'Blues · Todo a la vez', 'Todo junto con el Blues.'),
    ('S', 'R4', 'Showtime', 'Everything', True, 'Showtime · Todo a la vez', 'Todo junto con Showtime.'),
    ('T', 'R4', 'RiseUp', 'Everything', True, 'Rise Up · Todo a la vez', 'Todo junto con Rise Up.'),
    ('U', 'R4', 'Grito', 'Everything', True, 'Grito (riff) · Todo a la vez', 'Todo junto con el riff.'),
]
GRUPOS = {
    'R1': 'R1 · Una sola nota, pero rara',
    'R2': 'R2 · La frase entera no llega',
    'R3': 'R3 · Romper la costura del bucle',
    'R4': 'R4 · Todo a la vez (lo más raro)',
}
PROGS = {'RR': {'name': 'IV–V–iii–vi', 'chords': [[53, 57, 60], [55, 59, 62], [52, 55, 59], [57, 60, 64]], 'roots': [41, 43, 40, 45], 'labels': ['F', 'G', 'Em', 'Am']}}
casos = []
for (l, g, c, v, push, t, q) in CASOS:
    a, b = notas[f'{c}|RR|Home'], notas[f'{c}|RR|{v}']
    casos.append({'l': l, 'g': g, 'carta': c, 'prog': 'RR', 'var': v, 't': t, 'q': q, 'tag': 'prototipo', 'fig': a['figure'],
                  'A': a['notes'], 'B': b['notes'], 'bassB': 'push' if push else ''})
INTRO = ('<p>Ronda 2 de <b>MGP-MEL-OPEN-1</b>. En la ronda 1 la diferencia era demasiado pequeña (solo cambiaba la última nota), '
         'y pediste «las composiciones más raras y sorprendentes». Aquí van palancas más grandes, sobre el mismo Ōdō shinkō <b>IV–V–iii–vi</b> en Do.</p>'
         '<p class="muted"><b>A</b> es la melodía de hoy (Home), sacada del <b>MelodyFigurePlanner real</b>. <b>B</b> es un <b>prototipo</b> que se aplica después, '
         'fuera del paquete: si algo gusta, se porta al planificador. «Final» toca los compases 6–8 y entra en el 1, para oír la costura del bucle. '
         'El sintetizador es simple: juzga las notas, no el timbre.</p>')
data = json.dumps({'casos': casos, 'grupos': GRUPOS, 'progs': PROGS, 'varNames': VARS, 'title': 'No llegar · ronda 2',
                   'intro': INTRO, 'key': 'mgp-no-llegar-r2-2026-12-06', 'prefix': 'NO-LLEGAR-R2'}, ensure_ascii=False)
tpl = open(os.path.join(AQUI, 'plantilla.html'), encoding='utf-8').read()
open(os.path.join(AQUI, 'ronda2.html'), 'w', encoding='utf-8').write(tpl.replace('/*DATA*/null', data))
print(len(casos), 'casos')
