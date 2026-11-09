# Arranque: acentos y fills en la batería

Prompt de arranque para la próxima sesión de este tema (escrito el 2026-11-09, al cerrar el Taller de batería de ALWTTT). Planning, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_acentos_y_fills.md`. Objetivo: que la batería no se vuelva monótona y que el resto de la banda la escuche. Dos conceptos: **acentos** (saber cuáles son los acentos de una pista de ritmo y usarlos como guía para bajo, acordes y melodía) y **fills** (lista ponderada de fills conocidos, generación procedural por parámetros, o ambas). Empieza leyendo lo que ya existe y preséntame las decisiones en formato D antes de construir.

## La idea de Claudio (2026-11-09, sus palabras resumidas)

- Los ritmos se repiten y se vuelven monótonos rápido. Quiere variedad.
- **Acentos:** poder saber cuáles son los acentos de una pista de ritmo, para generar pistas de otros tipos (bajo, acordes, melodía) que los usen como guía.
- **Fills:** una lista ponderada de fills conocidos o generarlos proceduralmente según parámetros. Cree que hacen falta los dos.
- **La sensación buscada:** una jam, con cada músico improvisando y sumándose a lo que ya está.

## Lo que ya existe (comprobado el 2026-11-09 en el árbol; releer antes de afirmar)

- **Onsets publicados:** `MidiGenerator.RhythmOnset` (instrumento semántico, `beat` relativo a la Part, velocidad resuelta) y `ctx.GetRhythmOnsetsForPart`, de MGP-ALWTTT-BASS-POCKET-1. El bajo ya los usa («pocket»: kick → slap, snare → pop) en `BassTrackComposer`. Es la semilla natural de los acentos: hoy son golpes, no acentos.
- **Curvas de acento propias de otros composers:** `D-FEEL-ACCENT=A` (Bossa, el peso del surdo en el 2) y la curva de acento por posición (§8.3) en `CURRENT_STATE.md`. Ver si los acentos de la batería deben alimentar o sustituir esas curvas.
- **Campos de fill sin semántica:** `RhythmCardConfigSO.fillEveryNMeasures` y `lastMeasuresAsFill` (más `kickDensity`, `snareGhostNoteChance`, `hatSubdivisionBias`), hoy solo en el log de `RhythmTrackComposer`. Son la **Fase 9** de `Roadmap_Rhythm_Authoring_MVP.md` («phrasing / feel como capa de variación orgánica»).
- **Futuro anotado:** «fill tag system (R3, runtime/Composer)» en `CURRENT_STATE.md` y en el roadmap («Future work»).
- **Formato de los patrones:** la velocidad por paso ya distingue acento (120), normal y ghost (50) en el DSL. Un acento puede leerse de los datos sin cambiar el formato, o declararse aparte; es una decisión.

## Material de apoyo fuera del paquete

- **Taller de batería** (ALWTTT, `Docs/reference/taller-bateria/`; web `/privado/taller-bateria/`): oír los 36 patrones, crear otros y exportarlos al Import. **Validado por Claudio el 2026-11-09:** editó un patrón en la página y lo importó al juego. Sirve para escuchar fills y acentos antes de llevarlos al paquete.
- **Revisión de Music Lab** (`taller-bateria/revision-music-lab-2026-11-06.md`): patrones que no suenan a lo que dicen. Si se hace una biblioteca de fills, que no herede los mismos errores (causa probable: `genre_vocabulary.md` del skill `rhythm-pattern-generator`).
- **Dudas musicales** (qué es un fill idiomático por género, dónde caen los acentos, cómo responde un bajista): subagente que actúa como Music Lab.

## Decisiones que la sesión debe presentar (formato D)

1. **Qué es un acento:** derivado de la velocidad y el instrumento (kick/snare fuertes), declarado en el patrón, o calculado por posición métrica más golpes. Y qué se publica: lista de tiempos con peso, o una curva por paso.
2. **Quién consume los acentos y en qué orden:** bajo primero (ya escucha onsets), luego acordes (comping), luego melodía. Uno por batch.
3. **Fills: biblioteca, procedural o ambos:** forma de un fill (¿un `DrumPatternData` de 1 compás con etiqueta?, ¿una transformación del groove?), dónde se elige (cada N compases, fin de sección), y cómo se pesa.
4. **Variación del groove entre fills:** ¿entran ya `kickDensity`, `snareGhostNoteChance` y `hatSubdivisionBias`, o después?
5. **«Jam»:** ¿los demás músicos responden a un fill (dejan hueco, cierran juntos)? Probablemente un batch posterior; decidir el alcance.
6. **Determinismo:** misma semilla, mismos fills. Los tests de MIDI byte-idéntico existentes no deben cambiar cuando los fills estén apagados.

## Restricciones

- **Demo de ALWTTT el 11-dic:** lo que toca el paquete iba después de la demo (estado del 2026-11-02 en `proyectos.md`). Al empezar, confirmar con Claudio si esta sesión implementa ya o solo diseña.
- Reglas del paquete: `project_instructions.md` (D-format, SSoTs, sin escrituras silenciosas, determinismo). Claude Code no corre Unity: la suite EditMode la corre Claudio.
- Archivar este arranque en `planning/archive/` cuando se use.
