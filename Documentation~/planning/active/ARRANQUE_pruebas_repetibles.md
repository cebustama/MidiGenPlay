# Arranque: pruebas repetibles

Prompt de arranque de la sesión 4 de `Sesiones_MidiGenPlay.md`. Lo escribí el 2026-11-13, al cerrar la 2a bis. Es planificación, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_pruebas_repetibles.md`. Objetivo: que una prueba con la semilla fijada en F12 suene siempre igual. El BPM y la elección de instrumentos y kit tienen que salir de la semilla de la canción, y hay que resolver los tres campos muertos de `RhythmCardConfigSO`. Preséntame las decisiones en formato D antes de construir.

## Antes de empezar

- **Regla de Claudio:** MidiGenPlay va cuando esa semana ya se cumplieron las sesiones de ALWTTT del plan DEMO-1211 (`ALWTTT25/Docs/planning/active/DEMO-1211_Plan_de_Sesiones.md`). Una vez cumplidas, no hay límite.
- **Commits** solo con pathspec. En ALWTTT puede haber otra sesión trabajando a la vez: mira `git status` antes de tocar un archivo.
- **Dudas musicales**, a Music Lab (subagente).

## Lo que hay (comprobado el 2026-11-13; releer antes de afirmar)

- **BPM.** Lo decide la parte. ALWTTT lo resuelve en `MidiMusicManager` (≈ líneas 894–922): si hay `ExplicitBpm` usa ese; si no, llama a `MusicTheory.GetBPMFromRange(range, MultiplesOfTen)` y después aplica `TempoScale`, con un suelo de 40.
  - `GetBPMFromRange` usa `new System.Random()` **sin semilla** (`Runtime/CoreScripts/MusicTheory/MusicTheory.cs:129`).
  - El paquete ya tiene un sorteo con semilla (`SongOrchestrator.ResolveTempoSeed` / `RollTempoBpm`, de BPM-DET-1), pero ALWTTT siempre le pasa el BPM resuelto, así que no se usa.
  - El BPM queda guardado durante la canción (`PartCache.resolvedBpm`) y se vuelve a sortear en cada canción nueva.
  - Los rangos dejan un hueco entre 121 y 130 (Slow es 101–120 y Moderate 131–170).
- **Instrumentos.** `SongConfigBuilder.FromUI` (ALWTTT) elige un instrumento melódico al azar de la lista del músico con el `_rng` de la sesión. Ese `_rng` no deriva de `_songSeed`; compruébalo en `CompositionSession` (≈ 473, 1776).
  - El kit de batería sale al azar de **todos** los kits, sin mirar al músico (hay un TODO en ≈ 211).
  - Los pins mantienen el instrumento durante toda la canción.
- **Semilla de la canción:** `_songSeed` viene del reloj o del pin de F12 (`DevPinnedSongSeed`, `CompositionSession` ≈ 499–502). Las semillas de pista (`StableHash(base|parte|rol|músico)`) ya son deterministas.
- **Campos muertos:** `kickDensity`, `snareGhostNoteChance` y `hatSubdivisionBias` de `RhythmCardConfigSO` solo aparecen en un log (`RhythmTrackComposer.cs:969`).
- **Herramientas de ALWTTT** que hacen falta para probarlo:
  - las cartas TEST (DEV-TEST-1);
  - el mazo fijo desde un JSON (DEV-HAND-1, `GigDevSettings`);
  - en F12: fijar la semilla, loop infinito y el catálogo.

## Decisiones que hay que presentar

1. **El BPM con semilla:**
   - **A:** ALWTTT deriva una semilla de tempo de `_songSeed` y la parte, y se la pasa al sorteo.
   - **B:** `GetBPMFromRange` pasa a aceptar un `System.Random` o una semilla. Es un cambio de API, aunque sería un parámetro opcional.
   - Ojo: cambia el BPM que sale en cada partida, pero no la distribución.
2. **Los instrumentos con semilla:** el `_rng` de `FromUI` se deriva de `_songSeed`, o bien cada elección usa su propio hash (músico y rol).
3. **El kit por músico:** ¿una lista blanca de kits por músico, como la de melódicos, o sigue al azar entre todos?
4. **Los tres campos muertos:** implementarlos (densidad del bombo, ghosts de caja, subdivisión del charles), retirarlos u ocultarlos. Si se implementan, es la «densidad, ghosts y charles» que quedó pendiente de la sesión 1 (D5 = B) y quizá merece su propia sesión.
5. **El hueco 121–130:** ampliar Slow o Moderate, o dejarlo así a propósito.

## Para probarlo

Fija la semilla en F12, carga un mazo fijo y juega la misma secuencia dos veces. El BPM (en el log del render), los instrumentos (en la pestaña Composition Debug) y las notas tienen que coincidir.

## Después

- Sesión 5: los niveles de pista.
- Sesión 6: los Estilos, paletas con identidad.
- Luego, la 2b: el comping.

El orden lo propuso el agente el 2026-11-13; Claudio puede cambiarlo.

## Al cerrar

- Archivar este arranque.
- Marcar la fila en `Sesiones_MidiGenPlay.md`.
- Poner al día el SSoT que toque (orquestación o ritmo), el changelog y `CURRENT_STATE.md`, con el OK de Claudio.
- Dejar listo el arranque siguiente.
