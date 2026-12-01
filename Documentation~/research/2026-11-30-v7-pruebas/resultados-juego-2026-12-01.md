# V7 · Resultados de la batería en el juego (2026-12-01)

Batería `juego.json` (15 pruebas, cartas de Zig, ▶ with voice). Respuestas en `juego.results.json`.
Total: **10 ✓ · 5 ~ · 0 ✗**.

| # | Prueba | Veredicto | Nota de Claudio |
| --- | --- | --- | --- |
| 1 | Balada · respirar en cada fill | ~ | Es sutil la diferencia en este caso. |
| 2 | Blues · respirar al 50 % | ✓ | Sí, me gusta. |
| 3 | Grito · imantar (b) | ✓ | Más orgánica. Grito suena gracioso: media sesión revisando los perfiles de voz. |
| 4 | Balada · nota larga en el crash (c) | ~ | No noto la diferencia. |
| 5 | RiseUp · anticipar el bombo, la mitad (f) | ✓ | Me gusta más B. |
| 6 | Showtime · esquivar la caja (f′) | ~ | No noté la diferencia. |
| 7 | Balada · reforzar (a), con la voz | ~ | No lo noto. |
| 8 | RiseUp · aterrizar tras el fill (e) | ✓ | Me gusta. Bonus: las melodías de Zig varían pero los patrones se repiten; más figuras (una que baje, lo opuesto de Rise Up; otra solo de corcheas…). |
| 9 | Balada · nivel 1: empujar | ✓ | PASS. |
| 10 | Grito · nivel 1 frente a nivel 2 | ✓ | Con el efecto Grito se distingue menos. ¿Se puede configurar Grito sin que deje de sonar parecido? |
| 11 | Grito · dejar hueco | ✓ | Genial. Aquí se notan mucho. |
| 12 | Grito · unísono corto | ✓ | Cool. |
| 13 | Blues · unísono solo en el compás de giro | ~ | No noté mucho la diferencia, pero suenan bien. |
| 14 | Blues · la voz canta 1–2 y calla 3–4 | ✓ | Me gusta mucho que deje tanto espacio. Invita a la respuesta. |
| 15 | RiseUp · respirar + empujar + hueco | ✓ | Se nota un poco menos con la voz de Zig. ¿Aumentar el ataque en los empujes? |

## Qué se decide

- **Los valores por defecto se quedan** (respirar, empujar nivel 1, hueco): 2, 9, 11 y 15 ✓.
- **Reforzar (a): candidato a borrarse.** ✗ en la página y ~ con la voz. Se borra en V7x (JS, C#, paridad y `lis.reinforce`), salvo que Claudio diga lo contrario.
- **Nota larga en el crash (c) y esquivar la caja (f′)** gustaron en la página y con la voz no se oyen: se quedan como opciones apagadas.
- **Unísono solo en el giro** (13 ~): se queda como opción.
- **Los turnos (14 ✓)** confirman V7x: el bajo responde en el hueco.

## Ideas nuevas (a la cola)

- **Ataque en los empujes** (15): subir la velocidad de la nota empujada (y quizá acortar su ataque) para que el empuje se oiga con la voz. Pequeño: entra en V7x.
- **Más figuras para variar** (8): una que baje (Rise Up al revés), una solo de corcheas, etc. Sesión propia en MidiGenPlay (`MelodyFigurePlanner` + `motor-canto.js` + paridad).
- **Afinar los perfiles de voz** (3, 10): Grito es una paleta de ALWTTT (`Paleta_Grito`, `VoiceStylePaletteSO`, creada en `DemoZiggy1c.cs`). Media sesión en ALWTTT.

## Sobre el botón «Prepare WH-1a test progressions»

Venía del `setup` de la batería: corría el menú de WH-1a, que recrea WH1a_01…07 (la 06, I–V–vi–IV, es la que usan casi todas las pruebas) y marca *Adopt Progression Tonality* en `TEST_Chords_StyleBundle`. WH1a_06 ya está en git (ALWTTT `7e907dc`), así que sobraba. Quitado de `build_juego.py` y `juego.json`.
