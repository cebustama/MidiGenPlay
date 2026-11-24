# El solo de guitarra en 15 guitarristas: qué sirve para generar melodías (2026-11-24)

- **Tipo y origen:** video, Paul Davids, «The EVOLUTION of the Electric Guitar Solo (in 15 Players)», 27:54, https://www.youtube.com/watch?v=ZBQr7STNnCE (publicado hacia octubre de 2026). Transcripción leída entera. Es divulgación y, a la vez, anuncio de su curso *Solo School*.
- **Lo que dijo Claudio:** «Asegúrate de agregarlo en MidiGenPlay para mejorar la generación de melodías de guitarra (o no)».
- **Estado:** semilla. Después de la demo; no cambia el foco.
- **Los huecos fuera de la anglosfera y lo comprobado del video:** `Music Lab/Repertorio/2026-11-24-rama-guitarra-electrica.md`.

## Veredicto: sí, pero acotado

El video **no da reglas**: describe estilos con adjetivos («feel», «vocal», «less is more»). Lo útil para el motor son **cuatro ideas**, que se pueden traducir a parámetros. Las reglas finas (qué notas, qué ritmos) tienen que venir de transcripciones y de Music Lab, no de este video.

Ojo: hoy el solista de ALWTTT es Sibi, un *leading* con Saw Wave (ECON-2, MUSICA-1), y Zig canta. Nada de esto es exclusivo de la guitarra: vale para cualquier solista melódico.

### 1. Bends y vibrato en las notas largas (lo más barato y lo que más suena a guitarra)

B.B. King (10:28–11:31): una nota sostenida con vibrato mueve más que muchas notas. Gilmour (18:47): bends «llenos de vida» en el clímax.

- **Hay base en el motor:** `PitchBendWriter` ya escribe bends para el bajo (legato, `BassTrackComposer_LegatoBendTests`). Reusarlo en la melodía: vibrato en notas ≥ negra, bend de subida (½ o 1 tono) hacia la nota del acorde y *release* al bajar.
- **Riesgo:** depende del *pitch bend range* del instrumento en el `.sf2` y de que el bend no ensucie las otras voces del canal. Probar primero con un parche de guitarra saturada (y ver `2026-11-09-sintetizadores-en-el-motor.md`).

### 2. Una forma de arco para el solo (Gilmour, Page)

Davids resume a Gilmour casi como receta (19:09–19:23): empezar grave y contenido, repetir, pregunta y respuesta, acumular tensión, subir por el mástil, bends en lo alto. Y Page (17:25–17:55): el solo deja de ser un número fijo de compases y se convierte en el clímax construido de la canción.

- **Encaje:** `MelodyFigurePlanner` tiene `Form { Free, QuestionAnswer, AAB }`. Una forma **Arc** (o «Build») añadiría a lo largo del solo: registro que sube por tramos, densidad creciente, motivo repetido y variado, y la nota más alta y larga al final.
- **Dónde se oiría:** el loop final del Finisher (el solo de Sibi) y la sección SOLO del narrador musical (`ALWTTT25/Docs/reference/ideas/2026-11-12_narrador_musical.md`).

### 3. Caracteres de solista, como los del solo de batería

BATERÍA-SOLO-1 usa cinco caracteres sacados de referencias reales (Bonham, Moon, Buddy Rich, Gabriel Parra, industrial). El mismo molde para el solo melódico, cada carácter como preset de parámetros (densidad, registro, intervalos, repetición, articulación):

| Carácter | Rasgo que se puede generar | Minuto |
| --- | --- | --- |
| B.B. King | pocas notas, silencios largos, vibrato; la «caja B.B.» (pentatónica mayor con notas de la menor) | 10:28–11:41 |
| Gilmour | arco de tensión, bends, frases cortas con pregunta y respuesta | 18:12–19:45 |
| Chuck Berry | dobles cuerdas (dos notas a la vez), frases que se repiten | 9:18–10:05 |
| Django | arpegios rápidos y cromatismo de aproximación (*enclosure*: rodear la nota objetivo) | 3:09–3:40 |
| Slash | ganchos cantables: motivo corto que vuelve | 23:14–23:36 |
| Fuera del video: Jonah Sithole (chimurenga) | ostinato cíclico que imita la mbira, voces entrelazadas | ver la nota de Music Lab |
| Fuera del video: Enrique Delgado (chicha) | melodía pentatónica de huayno sobre ritmo de cumbia | ver la nota de Music Lab |
| Fuera del video: Docteur Nico (rumba congoleña) | arpegios en bucle, guitarra solista aguda y dulce | ver la nota de Music Lab |

Los tres últimos amplían la paleta fuera del canon de EE. UU. y Reino Unido; necesitan escucha y transcripción antes de ser reglas.

### 4. Escalas de solista

La caja B.B. (mayor y menor a la vez) se suma a la idea de la escala «hipnótica» de Sibi (override de escala por pista, `planning/active/Sesiones_MidiGenPlay.md`, con «Tonalidades nuevas»).

## Lo que no sirve (el «o no»)

- **Tapping, *pinch harmonics*, *dive bombs* (Van Halen), el tono (Clapton, SRV):** son timbre e interpretación, no notas. MIDI con soundfont no los da; como mucho, un dive bomb es un bend largo hacia abajo.
- **El canon como verdad:** el video tiene errores de fechas y una anécdota sin fuente (Segovia y Django); detalle en la nota de Music Lab.

## Orden recomendado (después de la demo)

1. Bends y vibrato en la melodía con `PitchBendWriter` (corto; se oye enseguida).
2. Forma Arc dentro de la paleta de melodía con niveles (ya a la cola, prioridad tras la demo).
3. Caracteres de solista con Music Lab: transcribir 2–3 frases tipo por carácter, como se hizo con las frases del bajo (`2026-11-12_bajo_frases_music_lab.md`).
