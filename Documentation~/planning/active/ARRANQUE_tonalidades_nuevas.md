# Arranque: tonalidades nuevas (escalas que faltan en el juego)

Nace de D-MELFIG-4 = B (2026-11-14). Planificación, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_tonalidades_nuevas.md`. Objetivo: diseñar cómo entran en MidiGenPlay y en ALWTTT las escalas del Taller de melodías que no existen en el juego, sin romper las palabras clave del gameplay. Empieza leyendo lo que existe, pregunta a Music Lab y preséntame las decisiones en formato D antes de construir nada.

## Lo que hay

- `MusicTheory.Tonality` tiene 7 modos (Ionian … Locrian). Faltan, según el taller (`ALWTTT25/Docs/reference/taller-melodia/motor-canto.js`, `ESCALAS`): menor armónica, menor melódica, frigio dominante, húngara menor, pentatónica mayor y menor, blues, hirajoshi y tonos enteros.
- En ALWTTT los modos se usan en gameplay: palabras clave (HAPPY, SAD, FUNKY…), `TonalityEffect` con `RandomMajorish` (Ionian/Lydian/Mixolydian) y `RandomMinorish` (Dorian/Phrygian/Aeolian), y `LoopFeedbackContext` lee la tonalidad de la parte. Releer antes de afirmar.
- Las escalas de 5 o 6 notas rompen supuestos de 7 grados: `GetNoteFromScale`, los grados de las progresiones (`ScaleDegree`), el bajo y los acordes por terceras.
- `MelodyFigurePlanner` (MGP-MEL-FIGURE-1) ya acepta escalas de cualquier largo.

## Preguntas de Claudio (2026-11-14)

- ¿Las nuevas son una subsección de otras (p. ej., la pentatónica menor dentro de Aeolian)?
- ¿Se encapsulan (una tonalidad «madre» con variantes)?
- ¿Se elige la palabra clave directamente en la carta?

## Decisiones probables

1. Modelo: tonalidad nueva en el enum, variante de una existente o «escala de color» que solo usa la melodía.
2. Palabra clave de cada una.
3. Qué hacen el Backing y el bajo con una escala de 5 notas.
4. Orden: primero las de 7 notas (armónica, melódica, frigio dominante, húngara), que no rompen grados.
