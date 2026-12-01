# V7x · Decisiones: el bajo responde en los turnos (2026-12-01)

Estado: **propuestas con recomendación, aplicadas en el código a la espera del oído de Claudio.** D1, D2 y D5 siguen la recomendación del arranque (`planning/active/ARRANQUE_bajo_responde.md`); D3, D4 y D6 se deciden en la página de oído y solo cambian valores por defecto. Planificación, no autoridad: al cerrarse mandan los SSoT (Bass, Melody §7.4, Orquestación §5.7).

Antes de decidir se leyó `../2026-11-30-v7-pruebas/resultados-juego-2026-12-01.md` (10 ✓ · 5 ~ · 0 ✗).

## D1 · Cómo se entera el bajo: **A, un prepass**

El bajo compone en la pasada 1b y la melodía que escucha, en la 1c. `SongOrchestrator.MelodyTurnsOf(part)` lee las cartas (sin componer nada) y deja en `GenContext.melodyTurns` los turnos de la primera melodía de figura que escucha y tiene `turnsWithBass`. Mismo patrón que `harmonicRhythmPlan`. Hoy la ventana es fija: compases 3–4 de cada frase de 4, solo 4/4.

- B (el bajo lee la carta de melodía) acopla dos composers. C (un dato de la canción) pide una superficie nueva en ALWTTT. Descartadas.

## D2 · Qué lo activa: **la melodía enciende, el bajo puede negarse**

Bloque nuevo `BassAnswerSettings` en la carta de bajo (`answer`), **On por defecto**. Basta encender `turnsWithBass` en una carta de Zig para que conteste quien esté tocando el bajo, sin tocar las cartas de Conito. La carta de bajo elige la frase o lo apaga.

- Sin una melodía con turnos, el bajo es byte-idéntico diga lo que diga el bloque (tests). Hoy ninguna carta del juego tiene la escucha encendida (comprobado en los assets), así que no se mueve ningún byte del juego.
- Un combo en ALWTTT queda para después: sería otra forma de encender `turnsWithBass`.

## D3 · La frase del bajo: **se decide de oído** (casos A–K)

`BassAnswerPlanner` (puro, port de `answer.js`): post-proceso sobre las notas que el bajo ya compuso. En la ventana quita lo de la carta (corta lo que la cruza) y pone la respuesta.

| Opción | Qué es | Caso |
| --- | --- | --- |
| `Arch` (por defecto provisional) | La referencia X de V7: corcheas fundamental, 3.ª, 5.ª, octava y vuelta | A, E |
| `Walk` | Negras: fundamental, 3.ª, 5.ª y nota de paso a medio tono de la fundamental siguiente | B |
| `Phrases` | El modo Phrases que ya existe (`BassPhrasePlanner`, las 12 frases de Music Lab), solo dentro de la ventana, con el estilo de la carta | C, D |
| eco (variante, solo página) | El ritmo que la voz cantó en los compases 1–2, con notas del acorde. Pide planear la melodía antes que el bajo | F |

Ajustes: `octaveUp` (G), `length = FirstBar` (H), `yieldToFills` (I), y con plan de ritmo armónico la respuesta empuja con la banda (K, siempre). Variante solo de página: simplificar el bajo mientras la voz canta (J).

## D4 · Ataque en los empujes: **`pushAttack` (+12 por defecto) y `pushBreath` (apagado)** (casos L–O)

En `MelodyListenSettings`: `pushAttack` suma velocidad solo a la nota empujada (en la voz de Zig, más volumen y tensión); `pushBreath` corta la nota anterior una semicorchea antes. El oído decide el número y si el respiro entra por defecto.

## D5 · `reinforce`: **borrado**

Fuera de `listen.js` (la copia de esta carpeta es la referencia nueva), de `MelodyListenPlanner`, de `MelodyListenSettings`, de la paridad y de la batería. La clave `lis.reinforce` del Banco deja de existir sola (las claves `lis.` se resuelven por reflexión): una receta vieja que la lleve da «⚠ not understood» y sigue.

## D6 · Cartas de Zig: **propuesta** (casos Ba–Sh; entra por MUSICA-1 de ALWTTT)

| Carta | Encender | De dónde sale |
| --- | --- | --- |
| Balada | respirar, empujar (+12) | 9 ✓ (1 y 4 ~: no molestan) |
| Blues | respirar al 50 %, empujar, hueco, **turnos** (el bajo contesta y deja el fill) | 2 ✓, 14 ✓ |
| Grito | respirar, imantar, hueco | 3 ✓, 11 ✓ (12 ✓ unísono corto queda como alternativa al hueco) |
| RiseUp | respirar, aterrizar, anticipar el bombo (mitad), empujar (+12), hueco | 5 ✓, 8 ✓, 15 ✓ |
| Showtime | los valores por defecto: respirar, empujar, hueco | 6 ~ (esquivar la caja no se oye) |

Ojo: empujar y el hueco solo hacen algo si la carta de acordes de Sibi tiene ritmo armónico o Accent Follow encendidos; hoy ninguna carta del juego los tiene, así que en el juego se oirá sobre todo respirar, imantar, anticipar y los turnos.

## En código (2026-12-01)

- **`BassAnswerPlanner`** (`Runtime/CoreScripts/Composition/`): paridad **3.780 de 3.780** con `answer.js` y `MelodyListenPlanner` **1.122 de 1.122** con el `listen.js` nuevo (`node parity.js`; `cd paridad && dotnet run -c Release`).
- **`BassAnswerSettings`** en `BasslineCardConfigSO.answer`; `GenContext.melodyTurns`; `SongOrchestrator.MelodyTurnsOf` en los dos caminos, junto al prepass de WH-1d.
- **`BassTrackComposer`**: la respuesta entra tras construir el MIDI de la carta (cirugía sobre sus notas); raíz en la octava que sorteó cada acorde, techo y suelo del instrumento respetados; ningún sorteo nuevo.
- **Tests** `BassAnswerTests` (12): planificador, prepass, sin turnos = byte-idéntico, turnos con el bloque apagado = byte-idéntico, respuesta en 3–4 con 1–2 intactos, determinismo, ataque.
- **ALWTTT:** receta `bass ans.<campo>=<valor>` en el Banco, clave de stems `|mt:1|mtr:` para un bajo que contesta, batería `juego.json` (18 pruebas, de `build_juego.py`).
- **Compilado fuera de Unity** con los csproj de ALWTTT (paquete, tests, juego y editor: 0 errores). **La suite de EditMode no se ha corrido**: falta Unity.

## Tanda 2 (2026-12-01, tras los resultados de la página)

Resultados de la primera tanda en `resultados-2026-12-01.md` (17 ✓ · 3 ~ · 1 ✗). Claudio eligió meterlo todo antes del build del viernes 4. En código, a la espera de su oído en la página nueva (7 casos, clave `V7X-PRUEBAS-2`):

- **Eco (`Phrase.Echo`), pedido expreso.** El bajo contesta con el ritmo que la voz cantó en los compases 1–2, con notas del acorde (escalera 5.ª abajo, fundamental, 3.ª, 5.ª, octava, 3.ª arriba; sube o baja un peldaño con la voz; cierra en la fundamental). Oye la voz **tal como suena** (tras la escucha). Para eso la voz publica lo que cantó (`GenContext.melodyCall`) y un bajo con eco compone en una **pasada nueva, la 1d**, después de la melodía (`SongOrchestrator.ComposesInPass1d`). Coste: la melodía de la 1c no oye los golpes (claims) de ese bajo. Sin llamada, el eco cae al arco. Con paleta, basta que una variante tenga eco para que el bajo pase a la 1d.
- **Fill (`fills`): `Rest` por defecto** (era `yieldToFills`, apagado), `Pedal` = una nota fija, la fundamental, bajo el fill (idea del caso I), `Play` = sigue tocando.
- **Octava (`octave`): `Same`, `Up`, `SecondBarUp`** = el compás 3 abajo y el 4 arriba (idea del caso G). Era `octaveUp`.
- **Volumen: `velocity` 110 por defecto** (era 100). En `Phrases` y en el eco, lo que pasa de 100 se suma a cada nota (antes no les afectaba; nota del caso D).
- **Slap:** si la carta de bajo tiene `phraseTechnique = Slap`, la respuesta en `Phrases` también lo lleva (`RealizeSlapPhrase`). Solo se prueba en el juego.
- **Descartado:** simplificar el bajo bajo la voz (caso J).
- **Sin cambios:** `pushAttack` +12, `pushBreath` apagado (a 118 BPM una semicorchea son 127 ms y no se oye; a 84 BPM, 179 ms).
- **Cartas de Zig (D6): aprobadas.** Blues con walking o con eco, según el caso U.

Paridad nueva: **8.100 de 8.100** (bajo) y 1.446 de 1.446 (escucha). Tests: `BassAnswerTests` pasa a 14. Compilado fuera de Unity (0 errores). **La suite sigue sin correr.**

## Página de oído

https://claude.ai/artifact/9rr5evRK8amWUoqn9t9p1w (desde la tanda 2 muestra sus 7 casos; los 21 de la primera siguen en `cases.js` para el volcado y la paridad). Fuente `index.html`, de `build.py` (`body.part`, `answer.js`, `listen.js`, `cases.js`, el motor de frases del Taller de bajo y los patrones y cartas de la página de V7). `node dump.js [caso]` vuelca cada caso; `node smoke.js` arranca la página con un DOM falso. Resultados, cuando lleguen, en `resultados-<fecha>.md`.
