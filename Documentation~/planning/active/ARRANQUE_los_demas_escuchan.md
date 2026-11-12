# Arranque: los demás escuchan los acentos

Prompt de arranque de la sesión 2 de la cola `Sesiones_MidiGenPlay.md` (escrito el 2026-11-12, al cerrar la sesión 1, «acentos y fills»). Planning, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_los_demas_escuchan.md`. Objetivo: que el bajo (y después el comping de acordes y la melodía) sigan los acentos que la batería ya publica. Uno por batch: este es el del bajo. Empieza leyendo lo que existe y preséntame las decisiones en formato D antes de construir.

## Antes de empezar: ¿toca esta semana?

Regla de Claudio (2026-11-09): **las sesiones de MidiGenPlay se hacen solo si esa semana ya se cumplieron las sesiones de ALWTTT del plan DEMO-1211** (hoy, 3 por semana). Si no, se vuelve a ALWTTT. Preguntarlo al abrir.

## Lo que dejó la sesión 1 (comprobado el 2026-11-12; releer antes de afirmar)

- **Canal de acentos:** `ctx.GetAccentsForPart(part, TrackRole.Rhythm)` devuelve `List<MidiGenerator.AccentPoint { beat, weight }>`: todos los instantes que suenan en la parte (fills incluidos, después del contraste), con peso 0..1 = el mayor de `InstrumentWeight × (vel/127)²`. Sin término métrico. Umbral sugerido `AccentDeriver.StrongThreshold = 0.6`. Solo lo publica la ruta de rejilla; procedural y legacy no publican (consumidor: degradar). Primer publicador por rol gana. SSoT: `runtime/SSoT_Composer_Rhythm_Track.md` §3ter.
- **El orden importa ya:** el canal solo tiene datos si la batería se compuso antes que quien lo lee. Hoy el orden es por pasadas de rol (MGP-ALWTTT-BASS-ORDER-1: Backing primero) y la lista de pistas. Comprobar en `SongOrchestrator` en qué pasada cae Rhythm respecto a Bassline antes de diseñar; si el bajo puede componerse antes que la batería, el canal llega vacío.
- **El bajo ya escucha golpes:** `BassTrackComposer` con `pocketMode = SlapPocket` lee `ctx.GetRhythmOnsetsForPart` (bombo → slap, caja → pop) y degrada con aviso si no hay fuente. `SelfPocket` no lee nada de otras pistas a propósito (comentario: «cannot wake the ALWTTT boundary §8.4 consumer-side hash duty»): **entender esa obligación del lado de ALWTTT antes de que el bajo lea los acentos**, porque una lectura cruzada nueva puede tenerla.
- **Fills:** los acentos de un fill son fuertes y densos (crescendo hasta 115, crash en el 1). Decidir si el bajo los sigue, los respeta dejando hueco o los ignora (la sesión 3 trata «qué hacen los demás en un fill»).
- **Taller de batería** (ALWTTT): ya muestra la fila de acentos y el contraste. Sirve para elegir grooves de prueba con acentos claros.
- **Wrapped de la sesión 1:** https://claude.ai/artifact/5MyAUEhmSM5TuQCr2NXNcT (demo con la misma lógica del motor).

## Decisiones que la sesión debe presentar (formato D)

1. **Qué hace el bajo con un acento:** colocar una nota (ataque) en cada acento fuerte; reforzar la velocidad de las notas que ya caen ahí; o elegir la figura rítmica (de una lista) que más acentos cubre. Que sirva a la vez para tónica larga, walking y slap.
2. **Dónde vive:** un modo nuevo de `PocketCouplingMode` (p. ej. `AccentFollow`), un campo aparte que se combina con los modos existentes, o una capa posterior al plan del bajo.
3. **Umbral y densidad:** 0,6 fijo o en la carta; tope de notas por compás para que el bajo no se vuelva tan denso como el charles (los pesos bajos del charles ya ayudan).
4. **Fills:** seguir, dejar hueco o ignorar (o dejarlo apagado hasta la sesión 3).
5. **Degradación:** sin acentos publicados (batería procedural, o compuesta después), el bajo hace lo de hoy, byte-idéntico.
6. **Determinismo:** sin sorteos nuevos en `ctx.rng`; si hace falta azar, hash como `DrumFillPlanner.Unit` (FNV + `Fmix32`).

## Para después (no esta sesión)

- Comping de acordes siguiendo acentos, y luego melodía (sesiones 2b y 2c, un batch cada una).
- El bajo publicando sus propios acentos (sesión 3, el orden de entrada manda).
- Las dudas de oído de la sesión 1 (`research/2026-11-12_biblioteca_fills_music_lab.md` §4) y la escucha de los fills en el juego.

## Restricciones

- Reglas del paquete: `project_instructions.md` (D-format, SSoTs, sin escrituras silenciosas, determinismo). Claude Code no corre Unity: la suite EditMode la corre Claudio. Se puede compilar fuera de Unity copiando los csproj de ALWTTT al scratchpad (ver la sesión 1).
- Las dudas musicales van a Music Lab (subagente).
- Al cerrar: archivar este arranque, marcar la sesión en `Sesiones_MidiGenPlay.md` y dejar listo el arranque de la siguiente.
