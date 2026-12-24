# CONOCIDAS-1 · página de oído (2026-12-24)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/YaqLP8LEgMKRuHUyJcvtNv. **Sin oír todavía.** Idea de Claudio (24-dic): progresiones y melodías reconocibles que no sean plagio, para que el jugador piense «esta la conozco» y entonces llegue una sorpresa (variación, leitmotiv, cambio de modo o de escala).

Ocho casos. La primera mitad es igual en A y B; en la segunda, A sigue tal cual y B se desvía.

| Caso | Material | Sorpresa |
| --- | --- | --- |
| A | Canon de Pachelbel (melodía y rueda) | IV–iv–I |
| B | La Folía (3/4) | ♭VI–♭VII–I mayor |
| C | Rueda de quintas, «Passacaglia» de Haendel | De menor a mayor |
| D | Bajo de lamento | Acorde mayor sobre la misma caída |
| E | Himno de la alegría, Beethoven | La melodía pasa a menor |
| F | Himno de la alegría | Misma melodía, otros acordes |
| G | «En la gruta del rey de la montaña», Grieg | El bajo se queda la melodía dos compases |
| H | «Fray Santiago», tradicional | Solo queda el motivo, invertido y repetido más abajo |

- Melodías escritas **de memoria** por el agente: contrastar con una partitura antigua antes de llevarlas al juego.
- Derechos: composiciones antiguas; no se usa ninguna edición ni grabación. No es asesoría legal. Criterios en `ALWTTT25/Docs/reference/ideas/2026-11-16_melodias_antiguas.md`.
- Límite del motor: una melodía fija se toca literal, no lee los acordes. E a H piden trabajo de motor (LEITMOTIV-1); A a D se pueden escribir como progresiones.
- Usa `linea.js` de `2026-12-23-bajo-linea-pruebas`. Construir: `node check.js && python build.py && node smoke.js`.
