# SOLO-2 · Los personajes del solo (página de oído)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/B1r4fqY72PEnto4Jvf5AZc. **Contestada el 2026-12-28:** `resultados-2026-12-28.md`. Sale de `../2026-12-28-solo-sibi-referencias.md` y sigue a SOLO-1 (`../2026-12-27-solo-sibi-pruebas/`).

| Caso | Decide | Qué falta para tenerlo en el juego |
| --- | --- | --- |
| A Flotante, C Funk, D Monstruo, E Gesto | Qué caracteres programar | Reglas de frase en el planificador y ajustes del sinte por carta (hoy `SoloSynthDsp` tiene un solo sonido) |
| B Eco | Si el eco se escribe en notas | Repetir a 0,75, 1,5 y 2,25 tiempos solo lo que cabe en el acorde, y que el sinte toque varias voces |
| F | Empujar las notas largas (un tono, 0,2 s) | Un ajuste en `SoloSynthDsp` |
| G | Segunda voz, una tercera de la escala por debajo, en la segunda mitad | Una segunda voz del sinte |

**Por qué las frases de A a E están escritas a mano:** probé el planificador real con ajustes para cada carácter y no llega. Con `Riff`, Funk y Monstruo salen iguales (una nota repetida, sin notas largas) y Flotante y Gesto no dejan silencios. Son originales, con los rasgos de las referencias y sin copiar melodías. El solo aprobado y los casos F y G usan las mismas notas de SOLO-1.

**Cómo está hecho:** `python render.py` (usa `render.py` y `sf2.py` de SOLO-1) → `python build.py` → `node smoke.js`.

**Comprobado:** ninguna nota fuera de la escala ni solapada; en Chrome suenan las 14 versiones y la vuelta del bucle casa.

**Límites:** se compara una frase escrita con una compuesta por el motor, así que A a E deciden una dirección, no si el motor lo hará igual de bien. En cada carácter cambian a la vez las notas y el sonido.
