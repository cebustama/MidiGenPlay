# NOTA para ALWTTT · glide de la melodía (MGP-MEL-GLIDE-1) · 2026-12-08

Planning, no autoridad. Nació de la captura de «Here Comes the Sun» (la línea de Moog con cinta), pedida por
Claudio desde Music Lab.

**Estado (cierre del 2026-12-08):**

- **Modo figura (MGP-MEL-GLIDE-1):** suite en verde y oído en el Banco de cartas (7 ✓, 1 ~, 1 ✗ de 9;
  `research/2026-12-08-glide-pruebas/`). Con commit.
- **Solo del Finisher (1b):** `TrackParameters.MelodyGlide` en el motor y, en ALWTTT,
  `CardDefinition.finisherSoloGlide` y `finisherSoloInstrumentOptions`. Encendido en Psychic Waves (Sibi):
  glide `All`, 0,15 beats, y tres sintes posibles (Saw Wave, Square Wave, Bass and Lead; uno por canción).
  Con commit, **sin compilar en Unity ni oír en un gig**.
- **Banco de cartas:** claves `glide=`, `gli.<campo>=` e `inst=` en la receta `melody`, y el reproductor del
  Banco con `MPTK_ApplyRealTimeModulator` encendido (antes descartaba todo el pitch bend).

## Qué hace

Una nota de la melodía empieza desafinada hacia la nota anterior y resbala hasta su altura (pitch bend en
rampa). Las notas no cambian: un sinte que ignore el pitch bend toca la melodía tal cual. Apagado (por
defecto), el archivo no se toca.

## Nombres exactos

| Qué | Nombre | Dónde |
| --- | --- | --- |
| Bloque de la carta | `MelodyCardConfigSO.glide` (`MelodyGlideSettings`) | `Runtime/CoreScripts/Composition/Data/MelodyCardConfigSO.cs` |
| Modo | `glide.mode`: `Off` 0 · `Slurred` 1 (solo notas ligadas) · `Connected` 2 (notas pegadas a la anterior) · `All` 3 | `Runtime/CoreScripts/Composition/MelodyGlide.cs` |
| Duración | `glide.timeBeats` (0,15) y `glide.maxNoteFraction` (0,5: nunca más de media nota) | ídem |
| Otros | `glide.connectGapBeats` (0,1) · `glide.maxIntervalSemitones` (12: saltos mayores no resbalan) | ídem |
| Planificador | `MelodyGlidePlanner.Plan(...)` | ídem |
| Rampa | `PitchBendWriter.RampGesture` y `PitchBendWriter.ApplyGestures(...)` | `Composition/Articulation/PitchBendWriter.cs` |
| Tests | `MelodyGlideTests` (10) | `Tests/Editor/MelodyGlideTests.cs` |

## Límites (a propósito)

- **Solo modo Figura** (`ComposeFigure`), como los ligados CC68. El camino procedural y el de patrón no cambian.
- **Rango ±2 semitonos**, sin RPN (ley D-BEND-RANGE=A). Un salto mayor empieza desde el borde del rango: es un
  «scoop» hacia la nota, no el salto entero. El glide completo de saltos grandes necesita el RPN de rango, que
  sigue sin comprobar en MPTK.
- No resbala si la nota anterior todavía suena (el pitch bend es del canal y la desafinaría) ni si es la misma altura.
- **La voz de Zig (V8):** no se comprobó si el cantante lee el pitch bend. Si lo ignora, no pasa nada; los
  ligados de la voz ya resbalan por CC68. El glide está pensado para melodías con soundfont (Saw Wave, Bass and Lead).

## Lo que falta en ALWTTT

1. Compilar y pasar la suite (dos tests nuevos: `FromFile_…` en `MelodyGlideTests`).
2. Oír el solo de Psychic Waves en un gig: log `[MUSICA-1] Solo de <sibi>: glide All, 0.15 beats` y
   `[MUSICA-1] Psychic Waves: instrumento del solo <sinte> (1 de 3, semilla N)`. Si no se oye el resbalón,
   comprobar que el reproductor del gig tiene `MPTK_ApplyRealTimeModulator` encendido (el prefab de MPTK lo trae).
3. El glide en la voz de Zig: apuntado en `ALWTTT25/Docs/planning/active/POST-DEMO_Plan_de_Sesiones.md`.
4. Otros sintes solistas de General MIDI sin asset de instrumento: Calliope (82), Chiff (83), Charang (84),
   Solo Vox (85). Se crean con el asistente de instrumentos. `5th Saw Wave` existe, pero suena en quintas paralelas.

## Docs gobernados

Aplicados el 2026-12-08 con el OK de Claudio: `CURRENT_STATE.md`, `changelog-ssot.md`, SSoT de melodía
(autoría, receta 5; runtime, §7b) y tres filas en `Sesiones_MidiGenPlay.md`.
