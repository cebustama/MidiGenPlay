# Arranque · El canto matemático en el motor (CANTO-1 y lo que sigue)

Planning, no autoridad. Se abre con «continuemos».

## Dónde estamos (2026-12-24)

**CANTO-1, la voz sola, está programada** y apagada de fábrica (`Figure.Rule`; Melody SSoT §7.3). Falta que Claudio la oiga en Unity: ficha «El canto matemático: suite, seis casos y un gig» en «Pendientes por probar».

- Batería: `ALWTTT25/Docs/planning/active/canto/canto-1.json`. Gig: `canto-gig.prueba.json`, en la misma carpeta.
- Carta en borrador `zig_canto_matematico`, creada por el menú *ALWTTT ▸ Sesiones ▸ CANTO-1 ▸ 1*, fuera de los catálogos. El menú 2 la aprueba.
- ✦ IA, por confirmar con Claudio: el nombre «Canto matemático», el género Rock, la ilustración (la de «Get Up») y que la carta traiga ya las ráfagas ×2 y ×3.

**Al abrir:** leer la respuesta de la ficha. Si está bien, registrar el PASS en el changelog, commitear los assets que creó Unity y seguir por CUENTA-1. Si está mal, arreglar primero.

## La pregunta del loop, contestada leyendo el código

**¿Puede la regla seguir donde iba al pasar de un loop al siguiente?** Hoy no: con las mismas cartas, ALWTTT repite el loop ya compuesto. Se puede hacer por el camino que ya usan los adornos de los acordes (`HarmonicLevelSettings.lapOffset`): `CompositionSession` conoce el número de loop y si es el último (`_loopsRemainingForPart <= 1`) antes de componer. Harían falta tres cosas: un campo en `PartConfig`, que entre en la clave de la caché de la parte (como `harmonicKey`) y que entre en la clave de la pista de melodía (`SongConfigBuilder`).

**ENCUENTRO-1 no lo necesita** (✦ IA): sus cuentas se colocan hacia atrás desde el último compás, así que caben dentro del último loop. Le basta con saber que es el último. Ojo: si la canción se alarga, ese loop deja de serlo.

## Orden propuesto (✦ IA)

1. **CUENTA-1:** C2 copia la cuenta con el bombo (`MelodyFigurePlanner.RuleCount`) y contesta en la pausa (1,5 tiempos al final de cada frase).
2. **CANON-1:** la segunda voz con momento y sílabas propios; el bajo en canon, con Sibi tocando el suelo; Sibi en espejo.
3. **ENCUENTRO-1:** la meta, y el cierre del Finisher.

La carta de velocidad (cada vez que se juega sube un escalón) necesita que ALWTTT cuente las veces; en el motor es `ruleBurst` 0, 2, 3, 4.

Las reglas exactas que oyó Claudio están en los `cases.js` y `resultados-2026-12-24.md` de `research/2026-12-24-*regla*-pruebas` y `-espejo-pruebas`. En la cola, aparte: GIROS-1, TEMA-1, ESPEJO-1 («Wormhole»), DISTANCIA-0 y CAPAS-MATE-1.
