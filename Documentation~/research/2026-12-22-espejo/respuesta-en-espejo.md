# La respuesta en espejo (para FIG-VAR)

Research, no autoridad. Diseño del agente, aceptado por Claudio el 2026-12-22. Sin programar. Origen: [captura del 2026-12-22](../2026-12-capturas.md).

## Qué cambia

Hoy, con `Form.QuestionAnswer`, `ApplyForm` (`MelodyFigurePlanner.cs`) copia el motivo de la pregunta en la respuesta, ajusta los tiempos fuertes al acorde y reescribe el final. Con el ajuste nuevo, la copia sale **boca abajo**.

- `Settings.answerShape { Repeat = 0, Invert = 1 }`, añadido al final. `Repeat` es lo de hoy.
- Solo en los bloques de respuesta de `QuestionAnswer`. `Free` y `AAB` no cambian.
- Por grados de la escala, no por semitonos: `grado → 2 × eje − grado`, con el eje en la primera nota del motivo.
- Orden: copiar → **invertir** → ajustar los tiempos fuertes al acorde → cadencia (dos notas; tres con `climax`).
- Sin sorteos nuevos: con el ajuste apagado, la salida es idéntica.
- La página `motor-canto.js` cambia a la vez, con paridad.

## Cinco pruebas

1. Apagado: salida idéntica a la de hoy.
2. Encendido: mismo ritmo que la pregunta.
3. Con `chordOnStrong = false`: intervalos opuestos a los de la pregunta, salvo en la cadencia.
4. Misma semilla, mismo resultado.
5. La respuesta sigue cerrando en la tónica.

## A/B de oído, antes del código

ZigZag, Sequence y Leaps, con y sin `climax`. A = repetida, B = invertida.

**Riesgos:** un motivo de cuatro notas o menos apenas lo muestra, porque la cadencia reescribe casi todo; y si la pregunta sube, la respuesta baja de registro (mirar `ChooseFigureRootOctave`).

## Entre instrumentos (pedido de Claudio)

«Suena más interesante, me gusta. Sobretodo, me gustaría conversando entre instrumentos (ej Ziggy la primera, Conito la segunda en bajo)».

`BassAnswerPlanner` ya contesta en el bajo con el ritmo de la voz (`Phrase.Echo`), y sigue su dirección, un peldaño de acorde por nota (`EchoContour.Voice`). Propuesta: un contorno más, `Invert`, al final del enum, que cambie el signo de cada peldaño. Es más pequeño que `answerShape` y comparte página de oído: A = eco de hoy, B = eco invertido. Prueba propia: mismo ritmo que el eco, y cierre en la fundamental.
