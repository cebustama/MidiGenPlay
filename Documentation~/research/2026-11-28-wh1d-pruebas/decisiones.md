# WH-1d · Decisiones: la batería lee el plan (2026-11-28)

Estado: **aprobadas por Claudio el 2026-11-28**, con estas respuestas:

- D1 = A′, D4 = B, D6 = ahora, D8 y D9 como abajo («lo que más facilite probar eficientemente»).
- D2 = A + C, **de oído**, con una consulta a Music Lab antes sobre cómo la percusión remarca las síncopas (rock y jazz sobre todo): `musiclab-sincopa-bateria.md`.
- D3 = de oído.
- D5 = de oído, con **las tres opciones** (A, B y C) en la página.
- D7 = aparte, con una consulta exploratoria a Music Lab: `musiclab-house.md`.

La tabla de abajo es la propuesta original. Planificación, no autoridad: al implementarse mandan los SSoT (ritmo, backing §8.9, bajo §3.10).

## Hallazgos del código (comprobados el 2026-11-28)

- El plan necesita dos cosas: las **opciones** (carta de acordes + `ResolveSchedule`, semilla = `trackSeed` de la pista de acordes) y los **eventos** de la progresión.
- La progresión la resuelve hoy el compositor de acordes (`ChordTrackComposer.ComposeCore`, pasos 0–2c): override del render → paleta de la carta (`PickProgressionOverride`, **primer uso del `ctx.rng` de la pista de acordes**) → caché compartida / progresión por defecto del anfitrión → `TrackParameters.Pattern` → normalización de compás (pura).
- Si no hay progresión, el camino **procedural** la construye con el rng dentro de `ComposeProcedural`, mezclada con la emisión.
- La batería compone en la PASADA 0 (V4), antes que los acordes (0b) y el bajo (1b).
- La batería ya tiene una **superficie de golpes** (`DrumFillPlanner.Hit`, con `stepsPerBeat` por golpe) que alimenta a la vez el MIDI (`ComposeFromSurface`) y lo publicado (`ExtractOnsetsFromSurface` → acentos). El empuje se aplica ahí y los onsets y acentos lo incluyen solos.
- ALWTTT `SongConfigBuilder.ListenSegment`: solo el bajo que lee reclamos mete el hash del Backing (`|bx:`).

## D1–D9

| D | Qué | Propuesta |
| --- | --- | --- |
| D1 | Dónde se calcula el plan | **A′.** Pasada previa en `SongOrchestrator`, antes de la PASADA 0: resuelve la progresión del primer Backing igual que su compositor, **sin efectos** (rng propio `new Random(trackSeed)`, sin publicar, sin tocar la tonalidad), y deja el plan entero en `ctx.harmonicRhythmPlan`. Acordes y bajo leen de ahí. Procedural: sin plan previo; los acordes lo calculan como hoy y la batería no marca (aviso). Test: bytes de WH-1b iguales. |
| D2 | Qué hace la batería en el empuje | A mover el bombo a `at` (por defecto) · B añadir bombo en `at` y conservar el del tiempo · C = A + crash. Si no hay bombo en el tiempo nominal, se añade uno en `at`. Se decide de oído. |
| D3 | Instrumentos | Bombo, crash opcional; hi-hat y caja siguen su patrón. Variante de página: el charles del tiempo nominal se calla. |
| D4 | Fills | B: el fill se corta en `at` y el empuje (bombo/crash) cae en `at`; el crash de después del fill también se mueve a `at`. |
| D5 | Nota muerta antes | Opción del plan `lead = Off|Ghost`. Dónde: A el tiempo anterior a `at` (con empuje de corchea en el & del 4, es el 4 = `at − 0,5`; lo que dijo Claudio) · B `at − 1` · C una semicorchea antes. Bajo (nota muerta) y bombo fantasma juntos. |
| D6 | Clave de caché en ALWTTT | Batería que marca y bajo que sigue: segmento `|hr:` con el hash del primer Backing. |
| D7 | House | Aparte (WH-1d2). |
| D8 | Superficie en la carta de ritmo | `harmonicRhythmMark = Off|Kick|KickCrash`, por defecto Kick (solo actúa si hay plan; ninguna carta del juego lo enciende → byte-idéntico). |
| D9 | Receta | `drums card= who= hrmark=off|kick|crash`; `chords … lead=off|ghost`. |

## Página de oído

https://claude.ai/artifact/2ushnKPz27Sd1oHubi9M4z (fuente: `index.html`, construida por `build.py` con `head.part`, `body.part`, `drumplan.js` y los patrones reales de `ALWTTT25/Docs/reference/taller-bateria/patrones.json`). 30 casos (A–AD). Incluye las variantes de Music Lab (`musiclab-sincopa-bateria.md`). Resultados, cuando lleguen, en `resultados-2026-11-28.md`.
