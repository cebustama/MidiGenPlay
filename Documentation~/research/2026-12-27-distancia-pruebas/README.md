# DISTANCIA-0 · ¿Cuánto se puede cambiar antes de que sea otra? (página de oído)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/VjZSngGw93q7bJwcfeweQt. **Sin oír todavía** (2026-12-27). Sale del punto 5 de `../2026-12-24-temas-y-giros.md`. Decide el tope de giros por vuelta y dónde pueden caer.

A es la original dos veces. B repite la primera mitad y cambia la segunda. ✓ = sigue siendo ella, ~ = a medias, ✗ = ya es otra.

| Caso | Qué cambia en B | Cartas y orden | Qué falta en el motor |
| --- | --- | --- | --- |
| A, B, C | Canon, dos acordes: al principio (1, 2), en medio (4, 5) o al final (7, 8) | Una carta de acordes de Sibi; entra solo en la segunda vuelta | GIROS-1 |
| D, E | Canon, cuatro acordes (3 a 6) y seis (2 a 7) | Igual | GIROS-1 |
| F | Los acordes de E, con la melodía intacta | Tema de Ziggy; después, Rearmonizar de Sibi | TEMA-1 |
| G | Himno: mismo ritmo, otras notas | Tema de Ziggy, la segunda vez | Desarrollar (FIG-VAR) |
| H | Himno: mismas notas, otro ritmo | Igual | Desarrollar (FIG-VAR) |

**Límites:**

- Los sustitutos son suaves: todos de la tonalidad y con la nota que canta la melodía en ese sitio. Con acordes de fuera, el tope podría ser menor.
- El sustituto del 2 (V → ii) comparte una nota con el original; los demás, dos. A puede sonar algo más lejos por eso y no solo por el sitio.
- La original suena justo antes, como en el juego. No mide si se reconocería B sin haberla oído.
- G y H cambian una sola cosa cada uno, pero la melodía de G la escribió el agente: otra podría dar otro resultado.
- Melodías escritas de memoria: contrastar antes de llevarlas al juego.

Usa `linea.js` de `2026-12-23-bajo-linea-pruebas` y `head.part` de `2026-11-28-wh1d-pruebas`. Construir: `node check.js && python build.py && node smoke.js`. Comprobado: 8 casos, 0 avisos, los ocho tocados con audio simulado; vista a 1000 y 390 px.
