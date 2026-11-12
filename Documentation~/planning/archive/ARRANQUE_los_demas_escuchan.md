# Arranque: los demás escuchan los acentos

Prompt de arranque de la sesión 2 de la cola `Sesiones_MidiGenPlay.md` (escrito el 2026-11-12, al cerrar la sesión 1, «acentos y fills»). Planning, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_los_demas_escuchan.md`. Objetivo: que el bajo siga los acentos que la batería ya publica, en el motor y en un **Taller de bajo** web nuevo donde se oigan juntos batería y bajo. Uno por batch: este es el del bajo (después, comping y melodía). Empieza leyendo lo que existe y preséntame las decisiones en formato D antes de construir.

## Antes de empezar: ¿toca esta semana?

Regla de Claudio (2026-11-09, precisada el 2026-11-12): **las sesiones de MidiGenPlay se hacen cuando esa semana ya se cumplieron las sesiones de ALWTTT del plan DEMO-1211**; una vez cumplidas, **sin límite el resto de la semana**. La semana del 9 al 13 de noviembre ya está cumplida (S4, S4b, S5, S6, S7 y más): esta sesión no necesita preguntarlo.

## Lo que dejó la sesión 1 (comprobado el 2026-11-12; releer antes de afirmar)

- **Canal de acentos:** `ctx.GetAccentsForPart(part, TrackRole.Rhythm)` devuelve `List<MidiGenerator.AccentPoint { beat, weight }>`: todos los instantes que suenan en la parte (fills incluidos, después del contraste), con peso 0..1 = el mayor de `InstrumentWeight × (vel/127)²`. Sin término métrico. Umbral sugerido `AccentDeriver.StrongThreshold = 0.6`. Solo lo publica la ruta de rejilla; procedural y legacy no publican (consumidor: degradar). Primer publicador por rol gana. SSoT: `runtime/SSoT_Composer_Rhythm_Track.md` §3ter.
- **El orden importa ya:** el canal solo tiene datos si la batería se compuso antes que quien lo lee. Hoy el orden es por pasadas de rol (MGP-ALWTTT-BASS-ORDER-1: Backing primero) y la lista de pistas. Comprobar en `SongOrchestrator` en qué pasada cae Rhythm respecto a Bassline antes de diseñar; si el bajo puede componerse antes que la batería, el canal llega vacío.
- **El bajo ya escucha golpes:** `BassTrackComposer` con `pocketMode = SlapPocket` lee `ctx.GetRhythmOnsetsForPart` (bombo → slap, caja → pop) y degrada con aviso si no hay fuente. `SelfPocket` no lee nada de otras pistas a propósito (comentario: «cannot wake the ALWTTT boundary §8.4 consumer-side hash duty»): **entender esa obligación del lado de ALWTTT antes de que el bajo lea los acentos**, porque una lectura cruzada nueva puede tenerla.
- **Fills:** los acentos de un fill son fuertes y densos (crescendo hasta 115, crash en el 1). Decidir si el bajo los sigue, los respeta dejando hueco o los ignora (la sesión 3 trata «qué hacen los demás en un fill»).
- **Taller de batería** (ALWTTT): ya muestra la fila de acentos y el contraste. Sirve para elegir grooves de prueba con acentos claros.
- **Wrapped de la sesión 1:** https://claude.ai/artifact/5MyAUEhmSM5TuQCr2NXNcT (demo con la misma lógica del motor).

## Taller de bajo (pedido de Claudio, 2026-11-12)

Que el bajo tenga su propio taller web, como el de batería, para **oír la batería y el bajo juntos** y probar el seguimiento de acentos sin abrir Unity. El README del Taller de batería ya lo anunciaba: «primera de la serie por tipo de pista: después, bajo y melodía».

- **Dónde:** `ALWTTT25/Docs/reference/taller-bajo/` (misma estructura: `template.html` + `build.py` → `index.html`; artefacto privado y copia en `/privado/taller-bajo/` de la web con `build.py --web`, enlazada desde `/privado/`). Se puede editar ALWTTT para esto (permiso de Claudio del 2026-11-12).
- **Base que ya existe:** el kit sintetizado y el transporte del Taller de batería (`taller-bateria/template.html`), y el motor de fills y acentos ya portado y comprobado contra C# (objeto `FX`; también en `research/acentos-fills-wrapped/template.html`). La batería del taller de bajo es la «Parte con fills» de la v2.
- **Lo nuevo:** una voz de bajo sintetizada (o un parche sencillo), una progresión de acordes por parte (de una carta de Backing real o del taller armónico) y el **espejo en JS del bajo** que toque esta sesión: como mínimo el modo nuevo que sigue acentos y el modo de hoy para comparar (A/B con un clic).
- **Paridad:** como con la batería, una prueba que compare el JS con el C# (semilla, notas, tiempos) para el modo nuevo; si el modo de hoy es caro de portar entero, portar solo lo necesario y decirlo.
- **Vista:** batería y bajo en la misma rejilla de compases, con la fila de acentos de la batería y las notas del bajo marcando cuáles caen en un acento.
- **Orden sugerido:** decidir el modo (D1–D6), construirlo en C# con tests, portarlo al taller, comprobar paridad, publicar.

## Decisiones que la sesión debe presentar (formato D)

1. **Qué hace el bajo con un acento:** colocar una nota (ataque) en cada acento fuerte; reforzar la velocidad de las notas que ya caen ahí; o elegir la figura rítmica (de una lista) que más acentos cubre. Que sirva a la vez para tónica larga, walking y slap.
2. **Dónde vive:** un modo nuevo de `PocketCouplingMode` (p. ej. `AccentFollow`), un campo aparte que se combina con los modos existentes, o una capa posterior al plan del bajo.
3. **Umbral y densidad:** 0,6 fijo o en la carta; tope de notas por compás para que el bajo no se vuelva tan denso como el charles (los pesos bajos del charles ya ayudan).
4. **Fills:** seguir, dejar hueco o ignorar (o dejarlo apagado hasta la sesión 3).
5. **Degradación:** sin acentos publicados (batería procedural, o compuesta después), el bajo hace lo de hoy, byte-idéntico.
6. **Determinismo:** sin sorteos nuevos en `ctx.rng`; si hace falta azar, hash como `DrumFillPlanner.Unit` (FNV + `Fmix32`).
7. **Taller de bajo:** qué voz (síntesis propia o parche), de dónde salen los acordes (carta real exportada por `build.py` o taller armónico) y cuánto del bajo actual se porta para el A/B.

## Para después (no esta sesión)

- Comping de acordes siguiendo acentos, y luego melodía (sesiones 2b y 2c, un batch cada una).
- El bajo publicando sus propios acentos (sesión 3, el orden de entrada manda).
- Las dudas de oído de la sesión 1 (`research/2026-11-12_biblioteca_fills_music_lab.md` §4) y la escucha de los fills en el juego.

## Restricciones

- Reglas del paquete: `project_instructions.md` (D-format, SSoTs, sin escrituras silenciosas, determinismo). Claude Code no corre Unity: la suite EditMode la corre Claudio. Se puede compilar fuera de Unity copiando los csproj de ALWTTT al scratchpad (ver la sesión 1).
- Las dudas musicales van a Music Lab (subagente).
- Al cerrar: archivar este arranque, marcar la sesión en `Sesiones_MidiGenPlay.md` y dejar listo el arranque de la siguiente.

## Resultado (2026-11-12): 2a, el bajo, hecho (MGP-BASS-ACCENT-1)

Decisiones de Claudio sobre el wrapped de decisiones (https://claude.ai/artifact/NVrjhMPC6iuqjQGfyzNK9v):

- **D0 = A.** La batería se compone en su propia pasada (1a) antes que el resto. Matiz de Claudio: **el objetivo final es que todo funcione en cualquier orden**. Por ejemplo, que empiece solo el bajo y la batería entre en el loop siguiente. Y si en el mismo loop se juegan dos cartas nuevas, una de ritmo y otra de bajo, se prioriza el ritmo internamente para que funcionen los acentos (sesión 3).
- **D1 = A + B.** Refuerzo y ataques. Claudio: «hay que hacer que sea muy evidente».
- **D2 = B:** un campo `accentFollow` aparte en la carta.
- **D3 = A:** umbral 0,6 y tope de 4 en la carta.
- **D4 = B.** Hueco por defecto, con la opción `Follow` para probar A.
- **D5 = A:** sin acentos, byte-idéntico.
- **D6 = A:** sin azar.
- **D7:** las cuatro opciones.
- **D8 = B**, con permiso para editar ALWTTT.

Music Lab (subagente): +16 en las notas acentuadas y −8 en las demás (unos 5 dB de contraste), reataque en legato con el 90 % de duración, «hueco» razonable en los fills, tope de 4 en 4/4. Sin fuentes abiertas: es práctica común inferida.

Hecho: `BassAccentFollow` (puro), los campos de la carta, `AccentPoint.isFill` + `AccentDeriver.MarkFills`, `BassTrackComposer.ExpandForAccents`, la pasada 1a de Rhythm en las dos rutas del orquestador, `BassAccentFollowTests` (14) y el test de pocket invertido, el hash de escucha en ALWTTT (`SongConfigBuilder.ListenSegment`) y el Taller de bajo con paridad (608 casos, todo igual). Compilado fuera de Unity (Runtime, Tests.Editor y Assembly-CSharp de ALWTTT). **Suite sin ejecutar.**
