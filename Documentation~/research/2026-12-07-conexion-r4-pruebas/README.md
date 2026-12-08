# CONEXION-1 · rebanada 4 · página de oído (2026-12-07)

Material de apoyo, no es autoridad. Paso 1 de `planning/active/ARRANQUE_conexion_rebanada4.md`: una página A–Z, **sin código del motor**, para que Claudio decida de oído R4-1 a R4-4. Hecha en la sesión MGP-TRIO-1 (bloque B).

**Página:** https://claude.ai/artifact/7n7aatYdieuGKRYoP3ev3R (privada). 26 casos en cuatro grupos; el bloque de resultados empieza por `CONEXION-R4-PRUEBAS`.

| Grupo | Decisión | Casos | A | B |
| --- | --- | --- | --- | --- |
| Unísono | R4-1 · quién copia a quién | A–G | Nivel 3 de hoy (acordes con la caja, bajo con el bombo) | El bajo copia a los acordes (A, D) · los acordes copian al bajo (B, E) · el bajo suma (C) · unísono solo en el compás 4 (F) · G es la referencia 2 → 3 |
| El fill en el turno | R4-2 · cómo se entera la batería | H–M | Fill en la 2.ª mitad del compás 4, encima de la respuesta | Sin fill (H) · adelgaza (I) · el fill toca el ritmo del bajo (J, M con eco) · el fill pasa al compás 2 (K) · fill de un tiempo y el bajo calla ahí (L) |
| Eco condicionado | R4-3 · qué es «variedad» | N–T | Arco | Eco, sobre seis melodías de la más plana a la más variada · T: eco de hoy frente a eco con contorno propio |
| Tempo lento | R4-4 · BPM o segundos | U–Z | El bajo calla en el fill | Sigue (U, X, Y, Z a 66, 84, 100 y 120 BPM) · nota fija (V) · calla solo el último tiempo (W) |

## Qué es del motor y qué es prototipo

- **Del motor, portado:** la elección de golpes nuevos de `AccentFollowPlanner.PlanEvent` para notas tenidas (`accentFollow` en `r4.js`: umbral 0,6, carriles, fill = hueco, golpes reclamados, margen de 0,25, orden por peso, tope por compás, stab, +16 y −8 con suelo 50, entrada y cierre del fill); los niveles 2 y 3 de `BandConnectionTable.DefaultSteps()`; `BassAnswerPlanner` y la escucha de la voz (los `answer.js` y `listen.js` de V7x); los patrones de batería reales y las cartas de Zig compuestas por el C# (`2026-11-30-v7-pruebas/`).
- **Prototipo de esta página (no existe en el motor):** el unísono (`uni`), los fills que saben del turno (`thin`, `close`, `bar2`, `short`), el eco con contorno propio (`echoArch`) y callar solo el final del fill (`restFrom`).
- **Aproximaciones:** los acordes son bloques de un compás (figura Block); el cierre del fill se toma como el último golpe dentro de la ventana; los patrones no llevan toms, así que el carril Kick | Toms del bajo queda en bombo.

## Dato para R4-3

Medido sobre los compases que canta la voz (1–2 y 5–6):

| Melodía | Notas | Alturas | Rango (semitonos) | Cambia de nota |
| --- | --- | --- | --- | --- |
| Grito (la del ✗ de la escalera 6) | 28 | 4 | 8 | 33 % |
| Balada | 18 | 5 | 8 | 88 % |
| Blues (la del ✓ de la escalera 3) | 13 | 10 | 13 | 92 % |
| Showtime | 22 | 11 | 21 | 100 % |

El Grito y la Balada tienen casi el mismo rango y número de alturas: lo que los separa es **cada cuántas notas cambia la altura**. Candidata a medida barata, por confirmar de oído (casos N–S).

## Archivos

| Archivo | Qué es |
| --- | --- |
| `r4.js` | Casos, prototipos y `compute` (sin DOM). |
| `helpers.js` | Copia literal de los ayudantes de `2026-12-01-v7x-pruebas/cases.js` (batería, acentos, melodía, bajo de la carta). |
| `build.py` | `python build.py` escribe `index.html`: head de WH-1d + cuerpo de V7x adaptado con sustituciones comprobadas + los planificadores. |
| `check.js` | `node check.js [caso]`: vuelca A frente a B y comprueba lo que cada texto promete (unísono exacto, fill que sigue al bajo, silencios, pistas mudas, duplicados). 26 de 26. U, X, Y y Z comparten notas a propósito: solo cambia el tempo. |
| `smoke.js` | `node smoke.js`: el script de la página corre entero con un DOM simulado (26 casos pintados). |
| `index.html` | La página publicada. |

**Sin comprobar:** el sonido en el navegador (Web Audio y la voz de Zig en el Web Worker) no se puede probar fuera de él; el código de audio es el de la página de V7x, sin cambios.

**Siguiente.** El oído de Claudio: pegar el bloque en `resultados-AAAA-MM-DD.md` con una lectura breve. Después, proponer R4-1 a R4-4 con lo oído y programar el motor en otra sesión.

## Segunda fase: en el juego (2026-12-08)

Con el motor hecho (MGP-BAND-CONNECTION-4). Decisiones tomadas por Claudio el 2026-12-08, a partir de `resultados-2026-12-08.md`:

| Decisión | Qué quedó |
| --- | --- |
| R4-1 · unísono | Un gesto puntual: en el **último compás de cada frase** el bajo golpea exactamente donde golpean los acordes. De quién son los golpes es un dato de la fila (`Chords`, `Bass`, `Both`). **Tras la batería del Banco (1–4 en ~) queda apagado en la tabla por defecto**, como dato de estilo. Datos de estilo oídos: disco = solo el último compás (F); funk = manda el bajo (B); rock = mandan los acordes (D). |
| R4-2 · la batería y el turno | Pase posterior: compuesto el bajo, el fill que cae dentro de la respuesta se reescribe con el ritmo de la respuesta (J; con eco es el ritmo de la voz, M). Solo en el nivel 3. |
| R4-3 · el eco | **No se condiciona.** El ✗ de la escalera 6 no medía el eco contra el arco sino contra frases de funk en slap a 127: el nivel 3 le quitaba al bajo el estilo de su carta. Ahora el eco del nivel conserva el estilo: slap si la carta lo lleva, y el arco sobre el ritmo de la voz cuando la voz cambia de nota menos del 50 % de las veces (T). |
| R4-4 · tempo lento | Umbral de BPM en la fila: por debajo de 90, la respuesta que enciende el nivel 2 no calla en el fill. En el nivel 3 ya sonaba entera desde el 2-dic. |

**Batería del Banco:** `juego-r4.json` (8 pruebas, de `build_juego.py`; id `CONEXION-R4`). Sin script de preparación: usa cartas y patrones que ya existen. Claves nuevas de `bench`: `uni`, `unidir`, `turnfill`, `slow` (`ALWTTT25/Docs/reference/Herramientas_de_prueba.md`).

**Sin comprobar al escribir esto:** la suite en Unity y el oído. Fuera de Unity compilan el paquete, sus tests y ALWTTT, y pasan los 14 tests puros de `BandConnectionTableTests` (los de orquestador necesitan Unity).
