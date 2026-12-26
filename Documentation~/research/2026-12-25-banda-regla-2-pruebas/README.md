# BANDA-REGLA-1 · La banda matemática, segunda parte (página de oído)

Página: https://claude.ai/artifact/9w9Krw2Q1tPezD6jNWYTYt. La oyen Claudio y Gastón, cada uno con su nota. Contestada el 2026-12-26: `resultados-2026-12-26.md`.

| Caso | Decide |
| --- | --- |
| A | Si el suelo de Sibi arregla el canon de Conito (el «~» de BANDA-REGLA-0) |
| B | Cuándo contesta Conito: última pausa (conexión 2) o todas (conexión 3) |
| C | La segunda voz de Ziggy: a un compás o a medio |
| D | Sus sílabas: las mismas o propias |
| E, F | Sibi: suelo, espejo o las dos manos |
| G | Conito y la segunda voz entran juntos (se doblan) o a un compás de distancia (canon a tres) |

**En el motor:** A y B ya existen (CANON-1). C, D y el espejo, no. En G, B pide que `BassRulePlanner.CanonDelay` deje de ser fijo.

**Dato para C:** a medio compás, las dos voces forman segundas o novenas el 32 % del tiempo que suenan juntas; a un compás, el 7 % (`check.js`).

**Comprobado:** `check.js`, 7 casos y 0 avisos; `smoke.js`, los siete casos cantados y tocados con audio simulado; vista a 390 px. Nadie la ha oído.

`node check.js && python build.py`, y luego `for c in A B C D E F G; do node smoke.js $c & done; wait`. Reutiliza la página de `../2026-12-24-banda-regla-pruebas/`.
