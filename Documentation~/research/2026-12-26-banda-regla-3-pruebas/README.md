# BANDA-REGLA-2 · La banda matemática, todo junto (página de oído)

Página: https://claude.ai/artifact/GH9yN45uQJ5hxmCdtg3nGm. Contestada el 2026-12-26: `resultados-2026-12-26.md`. Sale de `../2026-12-25-banda-regla-2-pruebas/resultados-2026-12-26.md` y de `../2026-12-26-respuestas-suspiro-y-cinco-de-doce.md`.

| Caso | Decide |
| --- | --- |
| A | Conito en canon: abajo o una octava más arriba |
| B | Conito en canon: literal o corrigiendo las notas que chocan |
| C | Las tres entradas con suelo: sin o con el espejo de Sibi |
| D | El espejo: desde el principio o en la segunda mitad |
| E | Las entradas: cada compás o cada medio |
| F | Una melodía nueva de Ziggy: siete notas o bati mayor (`Do Mi Fa Sol Si`) |
| G | El canto matemático en bati: igual en cada compás o girando |

**Medido** (Conito a segunda o séptima de la fundamental de Sibi): 28 % del tiempo abajo y también una octava arriba, donde solo se separan; 0 % corrigiendo. En C, D y E, Conito va una octava arriba, sin corregir.

**En el motor:** `BassRulePlanner.Canon` ya tiene `octaveUp`, pero no corrige notas (B). Cinco notas con cinco golpes hacen que la regla se repita idéntica en cada compás: ESCALAS-1 tendrá que decidir si gira (G).

**La melodía de F** la inventa `improvisa()` con semilla: ritmos de una tabla, nota del acorde en los tiempos fuertes y pasos entre medias. La 2300 es la mejor puntuada de 3.000 (`semilla.js`). No es la figura de Ziggy del motor.

**Comprobado:** `check.js`, 7 casos y 0 avisos; `smoke.js`, los siete cantados y tocados con audio simulado; vista a 390 px. Nadie la ha oído.

`node check.js && python build.py`, y luego `for c in A B C D E F G; do node smoke.js $c & done; wait`.
