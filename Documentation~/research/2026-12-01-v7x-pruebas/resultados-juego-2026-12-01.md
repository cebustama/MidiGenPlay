# V7x · Resultados de la batería en el juego (2026-12-01)

Batería `juego.json` (`V7X-JUEGO`, 27 pruebas) en el Banco de cartas, con las cartas reales y la voz de Zig: **20 ✓ · 2 ~ · 5 ✗**. Suite de EditMode en verde (Claudio, misma noche). Copia cruda de los veredictos en `juego.results.json`.

## Lo que dijo Claudio (literal)

| N | | Prueba | Comentario |
| --- | --- | --- | --- |
| 1 | ✓ | Blues · the arch | Maravilloso |
| 2 | ✓ | Blues · arch vs walking | Ambas funcionan, aunque es verdad que la A suena más a jazz que a blues |
| 3 | ✓ | Blues · arch vs Music Lab phrases | Maravilloso |
| 4 | ✓ | Grito · funk · arch vs funk phrases | B está increíble, de mis favoritos |
| 5 | ✓ | RiseUp · an octave up | Ambas funcionan. B me suene a Serú Girán y bajo fretless, estilo Pastorius. Ambas geniales y ambas posibles. |
| 6 | ✓ | Balada · only bar 3 | Ambas funcionan muy bien. Ambas posibles. |
| 7 | ✓ | Blues · leave the fill to the drums | B suena intencional y eso me gusta mucho. La variedad le da sabor a la cosa. |
| 8 | ✓ | Blues · with the push | B es increíble. Tiene que estar. |
| 9 | ✓ | Showtime · a bass card that already moves | Claro que hay suficiente, suena genial B. |
| 10 | ✗ | RiseUp · +12 on the pushed note | No se nota. Tal vez estamos cambiando un parámetro incorrecto en Pink Trombone? Podrías investigar? |
| 11 | ✗ | RiseUp · +12 vs +24 | |
| 12 | ✗ | RiseUp · +12 and a breath before | |
| 13 | ✗ | Balada · +12 and a breath, slow | |
| 14 | ✗ | Balada · breathe and push with attack | La verdad, no se nota ni el respiro ni el empuje |
| 15 | ✓ | Blues · turns with the bass, breathe 50 %, leave holes | Fantástico. Más de esto. |
| 16 | ✓ | Grito · breathe, magnet and holes | Ambas funcionan. Es verdad que B es más interesante, me gusta. |
| 17 | ~ | RiseUp · the one that listens the most | Se nota una diferencia, pero no mucho. Creo que en Midi y en el sintetizador de voz hay que pensar en diferentes parámetros y técnicas para los respiros. Además, habría que aprovechar más las posibilidades de Pink Trombone, que son muchas. |
| 18 | ✓ | Showtime · the defaults | B se siente más orgánico, más unido y más interesante! A ya suena un poco repetido, siempre el mismo patrón |
| 19 | ~ | Blues · rest or a fixed note under the fill | |
| 20 | ✓ | RiseUp · bar 3 low, bar 4 an octave up | Variedad = Sabor |
| 21 | ✓ | Grito · funk phrases, fingered vs slap | Absolutamente increíble. Más de esto, mucho más! De verdad, apúntalo, esto quiero |
| 22 | ✓ | Grito · funk phrases, louder | Mejor B. Incluso le subiría más. |
| 23 | ✓ | Blues · arch vs echo | Más de esto, mucho más. Es por aquí la cosa. Tomar en cuenta las dimensiones de (1) protagonismo (nivel de pista) y (2) conexión entre los músicos. Cuando ambos son altas, deben tocar cosas como esta y mejores aún. |
| 24 | ✓ | Grito · funk · arch vs echo of a busy voice | Me encanta mucho. Más de esto. |
| 25 | ✓ | Blues · echo with the push | Viva el eco, es maravilloso. |
| 26 | ✓ | Blues card · walking vs echo | En este caso particular me gustó más A, pero el primer compás de respuesta de B está genial |
| 27 | ✓ | Blues · everything together | |

**Resumen de Claudio:** «Está genial. Me encanta el eco, me encanta pregunta y respuesta. Todo lo que suena como que los músicos se están escuchando y conversando musicalmente, es lo que hay que enfocarse, potenciar y mostrar.» Pide baterías con menos ejemplos («se hace muy pesado con tantos»). Sobre la voz: averiguar cómo ajustar los parámetros de Pink Trombone para los respiros y otros efectos como el volumen, y catalogar lo que Pink Trombone permite, qué se cubre ya y qué no, con la idea de cubrirlo todo.

## Lectura (de Claude, no autoridad)

- **El bajo que responde: aprobado entero** (1–9, 15–16, 18, 20–27). Arco, walking, frases, octava, solo el compás 3, fill y empuje quedan como opciones de carta.
- **Dirección:** lo que suena a músicos que se escuchan y conversan (eco, pregunta y respuesta) es lo que hay que potenciar y mostrar. Slap en la respuesta (21): pedido expreso de más.
- **Blues (26):** la carta se queda con walking; el eco, como variante.
- **Fill (19):** sin decisión; `fills` sigue en `Rest`.
- **Volumen de la respuesta (22):** pide aún más que 120. El tope MIDI es 127; subir más pide otra palanca (ganancia de pista o más notas a tiempo).
- **Dos dimensiones (23):** protagonismo (nivel de pista) y conexión entre músicos; con las dos altas, eco y cosas mejores. Se suma a la idea de los cuatro peldaños de la tanda 2.
- **Ataque y respiro de la voz (10–14, 17): no se oyen. Causa encontrada, abajo.**

## Por qué no se oyen el ataque ni el respiro en la voz (investigado en el código, sin medir audio)

El parámetro es el correcto (la velocidad MIDI llega a la voz), pero la voz casi no responde a él. Código: `ALWTTT25/Assets/Scripts/Music/Voice/V8/VoiceRenderer.cs` y `Assets/PinkTrombonePOC/PinkTromboneSrc/Glottis.cs`; perfil `VoiceProfile_Zig_V8.asset`.

1. **Volumen.** `loud = minLoudness + (1 − minLoudness) · vel/127`, lineal, con `minLoudness` 0,15. De velocidad 90 a 102 (+12) la amplitud sube un 11 %, unos **0,9 dB**; con +24, unos 1,7 dB. Bajo la banda no se percibe. Un sintetizador MIDI corriente da más del doble por el mismo salto.
2. **Timbre.** La tensión va de 0,40 a 0,60 en todo el rango de velocidad: +12 la mueve 0,02.
3. **Respiro.** Al soltar una nota, la intensidad de la glotis baja 0,05 por bloque de 512 muestras: tarda unos **210 ms** en callar. El respiro es de una semicorchea: 127 ms a 118 BPM, 179 ms a 84. La voz no llega a callar; solo baja un poco y vuelve a subir (el ataque tarda unos 80 ms). Además, si el hueco fuera menor que `30 ms + 150 ms · legato` (75 ms en Zig), la voz liga las notas y el hueco desaparece.
4. **La marca de acento no viaja.** `MelodyListenPlanner` marca la nota empujada (`atk`), pero al MIDI solo llega la velocidad. El motor V8 ya tiene un «ataque apretado» (+tensión en los primeros 80 ms), pero es una palanca del estilo entero (`attackPress`, 0 en Zig), no de una nota.

**Qué haría falta** (lado ALWTTT, sesión de voz; nada construido):

- Acento por nota: que la nota acentuada reciba el ataque apretado y un salto de volumen propio, por encima de la curva de velocidad.
- Curva de velocidad con más rango (o `minLoudness` más bajo en los perfiles).
- Respiro real: cortar la voz más rápido antes de la nota (una caída propia para el respiro) y, opcional, ruido de aire al inspirar.
- Camino para el acento: un umbral de velocidad o metadatos por nota (el borde D4, `IPerformanceMetadataSink`).

## Catálogo de Pink Trombone: punto de partida

Ya hay dos inventarios parciales en ALWTTT: `Docs/reference/PinkTrombone_Voice_Levers.md` (julio, motor V7, seis palancas) y `Docs/reference/ideas/2026-11-16_catalogo_modos_de_voz.md`. Ninguno cubre el motor V8 (consonantes, growl, aspereza, aire, saturación, caída, scoop, legato, tracto) ni lista lo que el modelo permite y no se usa. Falta el catálogo completo: cada posibilidad del modelo, si se usa, desde dónde se controla (perfil, nota, en vivo) y qué falta.
