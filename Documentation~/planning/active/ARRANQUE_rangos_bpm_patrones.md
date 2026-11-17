# ARRANQUE — PATRON-BPM-1: cada patrón de batería con su rango de tempo

Modo: IMPLEMENTATION (MidiGenPlay, con consumidor en ALWTTT). Antes de la demo
(«Default Mode» es la carta inicial y se oye siempre). Decidido por Claudio el
2026-11-17 en BATERÍA-SOLO-1: **D-BPM-1 = A**.

## Por qué

El tempo de una parte se sortea antes que el patrón (`SongOrchestrator.RollTempoBpm`,
desde el `TempoRange` de la parte, que pone la carta con su efecto de tempo). La paleta
de ritmo (`RhythmCardConfigSO.PickPatternOverride`) sortea después sin saber el tempo.
Resultado: `FF_DiscoPulse` salió a 190 BPM y «se escucha muy mal»; a 100, «muy bien».

Cadena: carta → payload → bundle (`RhythmCardConfigSO`) → paleta
(`DrumPatternPalette-…`, lista ponderada) → patrón (`DrumPatternData`, p. ej.
`FF_DiscoPulse`, en `ALWTTT25/Assets/Resources/ScriptableObjects/Patterns/Drums/`).

## Qué se construye (D-BPM-1 = A)

1. `DrumPatternData` (o `PatternDataSO`) gana un rango cómodo opcional `bpmMin`/`bpmMax`
   (0 = sin rango). Append-only, sin rango = comportamiento de hoy.
2. `PickPatternOverride` recibe el BPM de la parte y sortea solo entre las entradas
   cuyo rango contiene ese BPM. Si ninguna encaja, sortea entre todas (y lo dice en el log).
   Byte-idéntico cuando ningún patrón de la paleta tiene rango.
3. El sorteo sigue usando el mismo RNG y el mismo orden de pesos (ctx.rng intacto
   cuando no hay filtro); decidir si el filtro consume igual (D a plantear).
4. El banco de cartas muestra el rango del patrón elegido en la línea «↳» y avisa si se
   salió del filtro.
5. Claudio pone los rangos de oído en el banco (campo BPM por columna).

## Después (no en esta sesión)

- **C, medio tiempo automático**: si el tempo pasa del rango, el patrón se toca al doble
  de lento. Más musical; cambia la longitud del patrón: oírlo antes.
- Lo mismo para paletas de bajo y acordes, si hace falta.

## Decisiones ya tomadas en BATERÍA-SOLO-1 (2026-11-17)

- D-BPM-2: «Default Mode» pasa de Fast a **Slow** (101–120) — hecho en ALWTTT.
- D-SOLO-BPM: el solo toca a media resolución sobre 150 BPM (perilla) — hecho.

## Ritual

`/buscar-referencias --all` (rangos de tempo por estilo; nota de Music Lab
`research/2026-11-13_rangos_de_tempo_music_lab.md`). Superficie D al empezar.

## DoD

Sin rangos = byte-idéntico (test). Con rango, la paleta respeta el tempo (test).
Claudio pone rangos a los patrones de la paleta Four on the Floor y los oye en el banco.
SSoT de ritmo al día. Fila de la cola marcada.
