# SOLO-1 · El solo de Sibi (página de oído)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/JzvncWRpzex9jWBhnYXcfa. **Contestada el 2026-12-28:** `resultados-2026-12-28.md`. Sale del diagnóstico `../2026-12-27-solo-sibi/README.md`.

**Carta:** Psychic Waves, de Sibi (Finisher). Es la única que cambia: el solo del loop final. Conito (Overload) y Ziggy (Gran Final) irían después, con sus propios ajustes.

| Caso | Decide | Qué falta |
| --- | --- | --- |
| A, B | Si el solo pasa a figura (eólico a 100 con Saw; dórico a 116 con Square) | Que el Finisher lleve una `MelodyCardConfigSO` (campo nuevo, ALWTTT) |
| C | Cuántas carreras (`runs` 0,5 frente a 1 con calor 2) | Solo valores |
| D | Resbalón en todas o solo en las ligadas (`GlideMode.Slurred`) | Solo valores |
| E | Vibrato en notas de medio segundo o más (±35 cents, 5,5 Hz) | Vibrato con `PitchBendWriter` (motor) |
| F | Timbre: Saw, Ocarina, Solo Vox, Charang, Synth Calliope | Solo el instrumento de la carta |
| G | Si merece la pena un sinte propio | Una voz de síntesis en C# (`../2026-11-09-sintetizadores-en-el-motor.md`, vía 2) |

**Cómo está hecho:** `cd notas && dotnet run -c Release` (el `MelodyFigurePlanner.cs` real, 40 semillas) → `python elegir.py` (la semilla más cercana a las medianas) → `python afinado.py` y `python render.py` → `python build.py` → `node smoke.js`. Pesa 4 MB: el sonido va dentro.

**Comprobado:** en los dos solos nuevos de A y B, 0 % fuera de la semicorchea y 31 % del tiempo fuera del acorde; los de hoy elegidos, 22–28 % y 54–57 %. Afinación de los ocho timbres a menos de 10 cents. En Chrome suenan las 17 versiones y la vuelta del bucle casa. Vista a 1000 y 500 px.

**Límites:**

- El solo de hoy es el port de `medir.py`, con otro azar, y repite la progresión dos veces.
- El sinte (`sf2.py`) lee el banco del juego, pero no es MPTK: sin reverb ni moduladores de velocidad.
- En el juego, un sinte que no una las notas ligadas las vuelve a atacar; aquí también, menos en G.
- La banda es inventada (Warm Pad, Fingered Bass y batería estándar), más baja que el solo.
- Los ajustes del solo nuevo los eligió el agente; `randomFigure` cambia el dibujo en cada canción.
