# Receta de blues (jazz)

Aprobada por Claudio el 2026-12-20 (JAZZ-ESTILOS-1, baterías 1 y 2 del Banco). Punto de partida para todo blues nuevo. Autoridad de los ajustes: SSoT de Backing §7.6b y §8.10, SSoT de Melody.

| Pieza | Qué | Dónde está |
|---|---|---|
| Forma | 12 compases enteros, nunca recortados a 8 | `adoptProgressionLength` en la carta de acordes |
| Progresión | Base: tres acordes. Más jazz: bebop. Menor: final clásico o el de Footprints | `Prog_Blues_*` |
| Modo | Mixolidio; dórico en menor | el de la progresión (`adoptProgressionTonality`) |
| Acordes | Cuartas de 4 notas; un golpe por tiempo o Charleston | `quartal`, `3: X-- ..x -.. ... \| ..x -.. X-- ...` |
| Empuje | Con Charleston se adelanta solo el piano; bajo y bombo, en el tiempo | automático (`CompsInTriplets`) |
| Voz | Tres líneas de 4 compases (dos iguales y una respuesta); cada una canta 2 compases y medio y deja hueco | `fitLength` |
| Cierre | La tónica en el compás 11, sobre el último I; la vuelta es de la banda | `landHome` (lo pone `fitLength`) |
| Tempo | 132 | receta del Banco |

**Lo que no funcionó:** comprimirlo en 8 compases; una voz que sube hasta el final (Rise Up, o el clímax de la carta de blues); `VoiceProfile_Swing_rasposa`.

**Subir de nivel:** tres acordes → bebop, y un golpe por tiempo → Charleston (Claudio). Va con MUSICA-2.

**Voz:** `Blues_A` (limpia, se rompe al apretar) y `Blues_C` (apretada y brillante), de `ALWTTT25/Docs/planning/active/modos-relativos/voces-blues.txt`. Las dos, aprobadas como opciones el 2026-12-20.
