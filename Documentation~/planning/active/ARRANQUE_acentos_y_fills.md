# Arranque: acentos y fills en la batería

Prompt de arranque de la sesión 1 de la cola `Sesiones_MidiGenPlay.md` (escrito el 2026-11-09, al cerrar el Taller de batería de ALWTTT). Planning, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_acentos_y_fills.md`. Objetivo: baterías mejores y más variadas, con dos conceptos: **acentos** (saber cuáles son los acentos de una pista de ritmo y publicarlos para que otras pistas los usen) y **fills** (lista ponderada de fills conocidos, generación procedural por parámetros, o ambas). Es el paso 1 de una línea más larga: que el orden en que entran las pistas decida quién sigue a quién. Empieza leyendo lo que ya existe y preséntame las decisiones en formato D antes de construir.

## Antes de empezar: ¿toca esta semana?

Regla de Claudio (2026-11-09): **las sesiones de MidiGenPlay se hacen solo si esa semana ya se cumplieron las sesiones de ALWTTT del plan DEMO-1211** (hoy, 3 por semana). Si no se cumplieron, no se empieza: se vuelve a ALWTTT. Preguntarlo al abrir.

## La idea de Claudio (notas del fin de semana y mensaje del 2026-11-09)

- **Monotonía:** los ritmos se repiten y se vuelven monótonos rápido. Quiere variedad.
- **Paso 1:** mejores baterías, más variadas, con fills y acentos.
- **Acentos:** saber cuáles son los acentos de una pista de ritmo, para generar pistas de otros tipos (bajo, acordes, melodía) que los usen como guía.
- **Fills:** lista ponderada de fills conocidos o generación procedural por parámetros. Cree que hacen falta los dos.
- **Hacia dónde va (no es esta sesión):** «que siempre el orden de las pistas afecte el método de composición». Si empieza el bajo y la segunda es la batería, se coordinan solas; si entra la batería con un ritmo con acentos, la melodía o el ritmo de los acordes se ajustan a ella, «y así». La sensación buscada es una jam: cada músico improvisa y se suma a lo que ya está.

Por eso los acentos de esta sesión se diseñan como **una pista que publica algo que otras escuchan**, no como algo exclusivo de la batería: en la línea larga, el bajo también publicará sus acentos y la batería podrá seguirlos.

## Lo que ya existe (comprobado el 2026-11-09 en el árbol; releer antes de afirmar)

- **Onsets publicados:** `MidiGenerator.RhythmOnset` (instrumento semántico, `beat` relativo a la Part, velocidad resuelta) y `ctx.GetRhythmOnsetsForPart`, de MGP-ALWTTT-BASS-POCKET-1. El bajo ya los usa («pocket»: kick → slap, snare → pop) en `BassTrackComposer`. Es la semilla natural de los acentos: hoy son golpes, no acentos.
- **El orden hoy es fijo por rol, no por entrada:** MGP-ALWTTT-BASS-ORDER-1 (`SongOrchestrator`, `RunPass`) compone por pasadas de rol (Backing primero) y fusiona en el orden de la lista; las semillas van por (rol, músico), nunca por orden de composición. La idea de Claudio de que mande el orden de entrada va contra ese diseño a propósito: cambiarlo es una decisión de contrato para una sesión posterior (ver la cola), no algo que esta sesión toque.
- **Curvas de acento propias de otros composers:** `D-FEEL-ACCENT=A` (Bossa, el peso del surdo en el 2) y la curva de acento por posición (§8.3) en `CURRENT_STATE.md`. Ver si los acentos de la batería deben alimentar o sustituir esas curvas.
- **Campos de fill sin semántica:** `RhythmCardConfigSO.fillEveryNMeasures` y `lastMeasuresAsFill` (más `kickDensity`, `snareGhostNoteChance`, `hatSubdivisionBias`), hoy solo en el log de `RhythmTrackComposer`. Son la **Fase 9** de `Roadmap_Rhythm_Authoring_MVP.md` («phrasing / feel como capa de variación orgánica»).
- **Futuro anotado:** «fill tag system (R3, runtime/Composer)» en `CURRENT_STATE.md` y en el roadmap («Future work»).
- **Formato de los patrones:** la velocidad por paso ya distingue acento (120), normal y ghost (50) en el DSL. Un acento puede leerse de los datos sin cambiar el formato, o declararse aparte; es una decisión.

## Material de apoyo fuera del paquete

- **Taller de batería** (ALWTTT, `Docs/reference/taller-bateria/`; web `/privado/taller-bateria/`): oír los 36 patrones, crear otros y exportarlos al Import. **Validado por Claudio el 2026-11-09:** editó un patrón en la página y lo importó al juego. Sirve para escuchar fills y acentos antes de llevarlos al paquete.
- **Revisión de Music Lab** (`taller-bateria/revision-music-lab-2026-11-06.md`): patrones que no suenan a lo que dicen. Si se hace una biblioteca de fills, que no herede los mismos errores (causa probable: `genre_vocabulary.md` del skill `rhythm-pattern-generator`).
- **Dudas musicales** (qué es un fill idiomático por género, dónde caen los acentos, cómo responde un bajista): subagente que actúa como Music Lab.

## Decisiones que la sesión debe presentar (formato D)

1. **Qué es un acento:** derivado de la velocidad y el instrumento (kick/snare fuertes), declarado en el patrón, o calculado por posición métrica más golpes. Y qué se publica: lista de tiempos con peso, o una curva por paso. Que la forma sirva también cuando el que publica sea el bajo.
2. **Quién consume los acentos primero:** el bajo (ya escucha onsets), luego acordes (comping), luego melodía. Uno por batch.
3. **Fills: biblioteca, procedural o ambos:** forma de un fill (¿un `DrumPatternData` de 1 compás con etiqueta?, ¿una transformación del groove?), dónde se elige (cada N compases, fin de sección) y cómo se pesa.
4. **Variación del groove entre fills:** ¿entran ya `kickDensity`, `snareGhostNoteChance` y `hatSubdivisionBias`, o después?
5. **Alcance de esta sesión:** probablemente acentos publicados + fills, sin tocar el orden de composición. Los demás músicos respondiendo a un fill (dejar hueco, cerrar juntos) va con la sesión del orden de entrada.
6. **Determinismo:** misma semilla, mismos fills. Los tests de MIDI byte-idéntico existentes no deben cambiar cuando los fills estén apagados.

## Restricciones

- Reglas del paquete: `project_instructions.md` (D-format, SSoTs, sin escrituras silenciosas, determinismo). Claude Code no corre Unity: la suite EditMode la corre Claudio.
- Al cerrar: archivar este arranque en `planning/archive/`, marcar la sesión en `Sesiones_MidiGenPlay.md` y dejar listo el arranque de la siguiente de la cola.
