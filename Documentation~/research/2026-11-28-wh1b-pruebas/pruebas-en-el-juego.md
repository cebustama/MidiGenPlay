# WH-1b · Pruebas en el juego (Banco de cartas)

Sirven para oír con los sonidos del juego, y esta vez con batería (`FF_Rock8c`), lo que se aprobó en la página de oído (https://claude.ai/artifact/3Y4m1ydcJByCs5XnS3toXN: 24 ✓, 1 ~, 1 ✗).

**La lista de comprobación es la página** https://claude.ai/artifact/9hRGbActWHm5tbBubDfG3X (fuente: `juego.html`, generada por `python build.py` desde `juego.head.part` y `juego.body.part`). Tiene 19 pruebas. Cada una trae la receta A y la B para copiar, qué escuchar y ✓ ~ ✗. «Copiar resultados» da el bloque `WH1B-JUEGO`.

## Material

- **Código (MidiGenPlay):**
  - `HarmonicRhythmPlanner`, portado de `hrplan.js`: los 26 casos dan los mismos golpes en C# que en JS, comprobado con `dotnet` y `node` el 2026-11-28.
  - El bloque `harmonicRhythm` de la carta de acordes y `followHarmonicRhythm` en la de bajo.
- **Script (ALWTTT):** `Assets/Scripts/Editor/WH1b_RitmoArmonicoTool.cs`, en el menú *ALWTTT ▸ Sesiones ▸ WH-1b ▸ Preparar pruebas de ritmo armónico*.
  - Crea `WH1b_01` («1 + 3»: `im11 – iiim11 (3) – im11 – iiim11 (3)`, Aeolian).
  - Marca Adopt Progression Tonality en TEST Chords.
  - Usa las progresiones de WH-1a.
- **Banco de cartas (ALWTTT):**
  - Categoría plegable «Harmonic Rhythm»: en los acordes, «Push», «Re-strike», «Breath» y «Push density»; en el bajo, «Follow». Interfaz solo en inglés (ALWTTT `91e4af4`).
  - Las claves de receta (D7): `chords … push=off|8|16 restrike=on|off breath=off|16|8 pushdens=0..1` y `bass … hrfollow=on|off`. `card` deja el valor de la carta.
  - La receta que exporta el Banco añade `push=…` solo cuando el bloque está encendido. Así las recetas antiguas no cambian.

## Pruebas

| Grupo | Pruebas | A | B |
| --- | --- | --- | --- |
| El empuje | 1–6 (`WH1a_01`, `_02`, `_06`, `_07`, Core Minor, `WH1b_01`) | sin plan | `push=8` |
| Re-ataque | 7–9 | `push=8` | `+ restrike=on` |
| Silencio | 10–11 | `push=8` | `+ breath=16` |
| Variantes | 12 densidad, 13 el bajo no sigue, 14 semicorchea con batería, 15 todo junto | | |
| Figuras | 16 Offbeat, 17 arpegio, 18 Bass Upper Split + re-ataque, 19 bajo en Phrases (nuevo) | sin plan | con plan |

**Sin comprobar** (Claude Code no ejecuta Unity):
- que compilen el paquete, el Banco y el script;
- que la suite pase;
- que las claves funcionen en el Banco.

Si B no cambia nada, revisa las notas del render en el Banco: deberían decir «harmonic rhythm push=8 …».
