# Arranque — V7x: el bajo responde en los turnos

Prompt de arranque de la fila **V7x** de `Sesiones_MidiGenPlay.md`. Escrito el 2026-12-01 al cerrar V7. Es planificación, no autoridad: manda el SSoT y el código.

## Estado (2026-12-01, sesión 1)

Hecho: **página de oído** (https://claude.ai/artifact/9rr5evRK8amWUoqn9t9p1w, 21 casos) y **código** con las recomendaciones (`research/2026-12-01-v7x-pruebas/decisiones.md`). Compila fuera de Unity (paquete, tests, ALWTTT); paridad JS = C# completa. **Sin verificar:** la suite de EditMode y cualquier render en Unity.

**Tanda 2 (misma sesión, 2026-12-01).** Claudio juzgó la página (17 ✓ · 3 ~ · 1 ✗; `resultados-2026-12-01.md`) y pidió meterlo todo antes del build del viernes 4. Hecho en código y en la página (misma URL, 7 casos nuevos, clave `V7X-PRUEBAS-2`): el eco (el bajo compone en la pasada 1d, tras la voz), la nota fija bajo el fill, la octava partida, más volumen y slap en la respuesta. Detalle en `decisiones.md`, «Tanda 2». Paridad 8.100/8.100, compila fuera de Unity; **suite sin correr**. La batería `juego.json` tiene ahora 27 pruebas (19–27 = tanda 2).

Para seguir, pegar:

> Lee `Documentation~/planning/active/ARRANQUE_bajo_responde.md` y `research/2026-12-01-v7x-pruebas/decisiones.md`. V7x, sesión 2: (1) pego los resultados de la tanda 2 de la página (`V7X-PRUEBAS-2`): guárdalos en `resultados-<fecha>.md` y ajusta los valores por defecto (`fills`, `octave`, `velocity`, qué cartas llevan eco); (2) corro la suite en Unity y te digo qué falla; (3) batería en el juego (`research/2026-12-01-v7x-pruebas/juego.json`, 27 pruebas); (4) SSoT (Bass, Melody §7.4, Orquestación §5.7), `CURRENT_STATE.md` y las cartas de Zig por MUSICA-1.

Lo que Claudio tiene que hacer antes:

1. Oír la página (con una voz de Zig en los casos L–O y en las cartas) y pulsar «Copiar resultados».
2. En Unity (ALWTTT): dejar que compile y correr la suite de EditMode (`BassAnswerTests`, `MelodyListenTests` y el resto).
3. Banco de cartas ▸ Test battery ▸ Load battery… → `juego.json` de la carpeta de V7x.

## Pegar en la sesión nueva (texto original, sesión 1)

> Lee y sigue `Documentation~/planning/active/ARRANQUE_bajo_responde.md`. Modo IMPLEMENTATION. V7 está cerrada (la melodía escucha a la banda; Melody SSoT §7.4). Esta sesión: el bajo toma los compases 3–4 cuando la voz calla (`turnsWithBass`), más tres cosas pequeñas de la batería de V7: ataque en los empujes, borrar `reinforce` y proponer qué cartas de Zig encienden la escucha. Antes de decidir, `research/2026-11-30-v7-pruebas/resultados-juego-2026-12-01.md`. Primero la página de oído (A/B por casos), luego el código.

## Cuándo (propuesta del 2026-12-01, la decide Claudio)

- **V7x: mié 2 o jue 3-dic**, como sesión extra junto a COMBOS-VER-1, para que la escucha y los turnos entren en el **build 0.11.2 del vie 4** y Matías los oiga. Congelación el mar 8 (S12): después, nada nuevo hasta la prueba del 11.
- **Entrar al juego:** en la misma sesión, el lado de ALWTTT (encender `listen` en las cartas de Zig que ganen y, si toca, la opción del bajo en las de Conito), con un smoke en el gig. Si no cabe antes del vie 4, V7x espera a después del 18-dic.
- **FIG-VAR y V7c:** después de la apertura suave del 18-dic.

## Qué es, en una frase

Cuando la voz calla en los compases 3–4 de cada frase, el bajo contesta con una frase propia: el *call and response* que Claudio pidió para la demo («esto TIENE que estar en el demo»; prueba 14 de la batería: «invita la respuesta»).

## Lo que hay

- **La voz ya calla:** `MelodyListenSettings.turnsWithBass` (Melody SSoT §7.4). Compone en PASS 1c, **después** del bajo (Orquestación §5.7).
- **La referencia del bajo:** `research/2026-11-30-v7-pruebas/cases.js`, `bassTurns`: compases 1–2 redonda en la fundamental; 3–4 corcheas fundamental, 3.ª, 5.ª, octava, 5.ª, 3.ª, fundamental, 5.ª abajo (velocidad 100/84). Caso X de la página de V7.
- **El plan compartido** ya viaja antes de PASS 0 (`GenContext.harmonicRhythmPlan`, prepass de WH-1d): el mismo patrón sirve para los turnos.

## Decisiones (proponer opciones con recomendación)

1. **Cómo se entera el bajo.** El bajo compone antes que la melodía. Opciones: (A, recomendada) un prepass publica en `GenContext` los compases de turno de la melodía que escucha (como `harmonicRhythmPlan`); (B) el bajo lee la carta de melodía del part; (C) los turnos los decide un dato compartido de la canción, que leen los dos.
2. **Qué carta lo activa.** Opción en la carta de bajo (`answerTurns`), la escucha de la melodía basta, o un combo en ALWTTT. Recomendar una.
3. **La frase del bajo.** La de la referencia, o reutilizar `Phrases` / el walking que ya existen (más variedad, mismo determinismo).
4. **Ataque en los empujes** (prueba 15: «no sé si podría aumentar el ataque»): velocidad extra en la nota que empuja (¿+12?), por defecto o como opción.
5. **Borrar `reinforce`** (✗ en la página, ~ con la voz): JS, C#, paridad, tests y la clave `lis.reinforce`. Salvo que Claudio lo quiera conservar.
6. **Cartas de Zig:** cuáles encienden la escucha y con qué valores. Entra al juego por MUSICA-1 de ALWTTT, carta a carta.

## Pruebas

- Apagado = byte-idéntico (sin turnos, el bajo no cambia).
- Página A–Z con el caso X y variantes; luego batería en el juego por script (`build_juego.py` como plantilla), cartas de Zig y ▶ with voice.

## Después

- **FIG-VAR:** más figuras para la melodía (una que baje, solo corcheas…), petición de la prueba 8.
- **V7c:** la voz responde al fill.
- En ALWTTT, media sesión de **perfiles de voz** (Grito: `Paleta_Grito`, `VoiceStylePaletteSO`).
