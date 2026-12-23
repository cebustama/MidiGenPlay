# SCAT-1 · página de oído (2026-12-23)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/5yFoNPJHyppZa6o4u63GNj. **Sin oír todavía.**

## Diagnóstico, medido

- **Notas:** 3,68 por compás (400 melodías del planificador real con los ajustes de `MelodyCardConfig_Swing`). En 120, ninguna carrera de 4 o más notas cortas; racha máxima, 3.
- **Sílabas:** los tres perfiles de `Paleta_Swing` ya usan `Silabas_Scat_frases`, así que llegan al gig. `AssignWeighted` las pone en fila (`i % lista`) sin mirar el ritmo: el 18 % de los finales de frase cae en un remate y el 54 % de las sílabas cerradas cae en notas de 1 tiempo o más.
- **Articulación:** el tracto sí cierra (13–15 de 17 oclusivas) y las vocales se separan, pero al soltar la consonante hay poco golpe (−11 a −12,5 dB frente a la vocal, por encima de 2 kHz) y las codas se pierden (`medir.js`, `medir-diccion.js`).
- **De paso:** con swing 1, el planificador solapa alguna nota (la corchea atrasada tras una nota de 1,5 tiempos). La página lo recorta; en el motor sigue sin arreglar.

## Prototipo

- `scat.js` · `carreras()`: por grados hasta el final de frase, en los 3 tiempos anteriores. Opciones: `cada` 2/4 compases, `rejilla` 8 / 3 / mix, `forma` alterna / sube / baja / arco, `cromatica`. Si la forma no cabe en el registro o salta más de una séptima, prueba otra. Destino: MidiGenPlay, pasada opt-in tras `ApplyForm`.
- `scat.js` · `silabasScat()`: sílaba según duración, posición y hueco. Destino: ALWTTT, modo nuevo de `SyllableBankSO`.
- `parche.py` · perilla `V.dic`: golpe al soltar (+8 a +13 dB con 0,6), coda que corta la nota y cierre más corto en notas rápidas. Con 0 es idéntico muestra a muestra. Destino: `VoiceRenderer` y `VoiceProfileSO` de ALWTTT.

## Decisiones que salen de las notas

SCAT-1 reparto de sílabas (A) · SCAT-2 dicción y para qué voces (B, C) · SCAT-3 rejilla y forma de las carreras (D–G) · SCAT-4 cada cuánto (H) · SCAT-5 nota de paso (I) · SCAT-6 si va solo en Scat Cat (J).

Construir: `node check.js && python build.py`. `build/` sale de `python parche.py`. Las melodías, de `volcado/` (`dotnet run -c Release`).

**Ojo con Garganta:** si Ziggy acaba cantando con ella en el gig, la perilla `V.dic` del cantante v8 sobra; el reparto de sílabas y las carreras sirven igual.
