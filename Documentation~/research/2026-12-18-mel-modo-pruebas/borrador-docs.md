# Borrador · documentación de MGP-MEL-MODO-1 (SIN APLICAR; espera el OK de Claudio)

**`runtime/SSoT_Composer_Melody_Track.md`** §7.3, en «Passes», después de `blueNotes`; y en el orden de `Plan`: … → signature → **mode** → blues → chord fit → resolve ends:

  - `modeColor` (off = byte-identical) — MGP-MEL-MODO-1: the line shows the INTERVAL that tells the
    mode from its neighbour scale: dorian 6–5, phrygian ♭2–1, lydian ♯4–5, mixolydian ♭7–1. The
    mode's note takes a strong beat and its neighbour sounds right before or after it
    (`modePair` Either / Resolve / Approach), one pair every `modeEvery` bars (default 2; 0 = only
    phrase ends), where the line already passes within reach. `modeHold` sustains the mode's note;
    `modeClose` sends the phrase ends through the pair. With a form, the motif repeats with its
    pair; the question and the answer keep their end note, and the climax, `rise` and any open
    ending keep theirs. Never over a chromatic chord, nor over a non-tonic chord it clashes with by
    a semitone. If the progression already holds the mode's note, the rule applies with
    `modeChance` (0.5, salt "mode"); phrygian always. A I7 mixolydian tonic counts as holding it.
    No effect on other scales or on Riff. `Note.mode` marks the note. Tests: `MelodyModeColorTests`.

**`changelog-ssot.md`** y **`CURRENT_STATE.md`**: entrada del 2026-12-18 con lo mismo en breve, las pruebas de oído (20 ✓, 2 ~), la paridad (6.000 casos apagado = anterior; 5.600 = `modo.js`) y el resultado de la suite y de la batería MEL-MODO-1.

**Importador del Taller** (`MelodyWorkshopImport`): no conoce estos campos; no hace falta.
