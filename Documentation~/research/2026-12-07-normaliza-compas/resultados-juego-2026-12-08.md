# NORMALIZA-COMPAS-1 · resultados en el juego (2026-12-08)

Material de apoyo, no es autoridad. Oído por Claudio en el Card Bench (Test battery) con el código de `KeepBeats` sin commit todavía. Suite EditMode en verde el mismo día.

```
NORMALIZA-COMPAS-1
1 ✓ Rock 4/4 on 5/4 — Mucho mejor ahora B
2 ✓ Rock 4/4 on 5/4 · drums alone — Me cuesta contarlos. Cómo está difivido? Es como un 3 + 2? Solo me funciona si cuento hasta 5, lo que está bien jaja
3 ✓ Funk 4/4 on 5/4 · drums alone
4 ✓ Swing 4/4 on 5/4 · drums alone — B se entiende mejor
5 ✓ Rock 4/4 on 3/4 · drums alone
6 ~ Rock 4/4 on 6/8 · drums alone — Creo que choca un poco con el 6/8, suena más 3/4, PERO de todos modos funciona
7 ✗ Rock 6/8 on 4/4 · drums alone — No se entiende B, parece que el bombo agrega beats extras, por qué?
```

## Lectura (de Claude)

- **1–5 ✓:** el arreglo que pedía el bloque (4/4 sobre 5/4 y 3/4 sin estirar) está aprobado de oído.
- **Prueba 2, cómo se divide:** es 4 + 1, no 3 + 2. `FF_Rock8c` tiene bombo en los tiempos 1 y 3; el tiempo 5 es otra vez el 1 del patrón, así que hay bombo en el 5 y enseguida en el 1 del compás siguiente.
- **Pruebas 6 (~) y 7 (✗), la misma causa:** entre un compás simple y uno compuesto, `KeepBeats` conserva el tiempo real (N3), no el pulso.
  - 6: tres negras de rock en un 6/8 suenan a 3/4, porque el 6/8 se siente en dos pulsos de tres corcheas.
  - 7: `CS_RockBallad68` dura 6 corcheas y el 4/4 dura 8. La caja cae en la corchea 4 (el «y» del 2) y el patrón vuelve a empezar en la corchea 7 (el tiempo 4), con otro bombo; en el segundo compás hay bombos en las corcheas 6 y 7 y otro en el 1 siguiente. Esos son los «beats extras».
- **Límite conocido, no arreglado aquí:** simple ↔ compuesto pide otra regla (conservar el pulso: negra con puntillo ↔ negra). Queda como NORMALIZA-COMPAS-2 en `Sesiones_MidiGenPlay.md`. En el juego solo ocurre si una carta sin paleta de ese compás cae en una parte de la otra familia.
