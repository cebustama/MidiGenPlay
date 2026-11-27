# WH-1a · Pruebas en el juego (Banco de cartas)

Para oír con los sonidos del juego lo que se aprobó en la página de oído (https://claude.ai/artifact/YaksrkRrgwBF2WzLh4mBQn, 20/20 ✓).

**La lista de comprobación es la página** https://claude.ai/artifact/B8DEzuvcBX5EwRQjya73xA (fuente: `juego.html` en esta carpeta). Tiene 15 pruebas, cada una con la receta de la columna A y la de la B para copiar, qué escuchar, ✓ ~ ✗ y «Copiar resultados» (`WH1A-JUEGO`). Formato general en `reference/receta-pruebas-de-oido.md`, sección «Segunda fase».

## Material (ALWTTT)

- **Script** `Assets/Scripts/Editor/WH1a_LineasTool.cs`, menú *ALWTTT ▸ Sesiones ▸ WH-1a ▸ Preparar pruebas de líneas*. Se puede volver a ejecutar. Hace dos cosas:
  - marca **Adopt Progression Tonality** en `TEST_Chords_StyleBundle`;
  - crea `WH1a_01` … `WH1a_07` en `Assets/Dev/TestCards/WH1a/`.
- **Banco de cartas:** la fila **Line Planner** bajo Chord Expression, y la clave de receta `lines=off|on|top|double|seconds|root|low|card`. Desde el 2026-11-27, `on` va sin segundas y `noseconds` se lee como `on`. Activa el planificador para ese render, sobre una copia del preset de voicing de la carta.

| Progresión | Roman (modo) | Caso |
| --- | --- | --- |
| `WH1a_01` | `im11 – biim11 – im11 – biim11` (Aeolian) | F, semitono |
| `WH1a_02` | `im11 – iiim11 – im11 – iiim11` (Aeolian) | B, tercera menor |
| `WH1a_03` | `im11 – vim11 – im11 – vim11` (Aeolian) | D, tercera mayor |
| `WH1a_04` | `im9 – biim9 – im9 – biim9` (Aeolian) | E, semitono con novenas |
| `WH1a_05` | `I – #IV – I – #IV` (Ionian) | Q, tritono |
| `WH1a_06` | `I – V – vi – IV` (Ionian) | L, pop |
| `WH1a_07` | `iim7 – V7 – Imaj7 (2)` (Ionian) | M, ii–V–I |
| `Prog_Min_ivV_T2_8c` | carta Core Minor | O |

## Pruebas

| Grupo | Pruebas | A | B |
| --- | --- | --- | --- |
| El modo, apagado contra encendido | 1–8: una por progresión | `lines=off` | `lines=on` |
| Variantes | 9, ancla arriba (`WH1a_02`) | `lines=on` | `lines=top` |
| | 10, ancla doblada (`WH1a_02`) | `lines=on` | `lines=double` |
| | 11, sin segundas (`WH1a_01`) | `lines=on` | `lines=noseconds` |
| | 12, 12b, 12c: con fundamental (`WH1a_01`) en Block, Bass Upper Split y Bossa | `lines=on` | `lines=root` |
| Opcional | 13, arpegio (`WH1a_06`, Arpeggio Up) | `lines=off` | `lines=on` |

Qué escuchar en cada una: en la página.

## Corrección (2026-11-27)

La primera versión de este checklist tenía `bIIIm11` y `bVIm11`. El ♭ se aplica sobre la escala del modo, así que en Aeolian esos acordes salían a re y a sol, no a mi♭ y la♭. Las progresiones del script ya están corregidas.

**Sin comprobar** (porque Claude Code no ejecuta Unity): que el Banco compile con la fila nueva y que `lines=` funcione. Si en B no cambia nada, mira las notas del render en el Banco: deberían decir «Sibi: «TEST Chords» con figura Block y líneas on (solo este render)».
