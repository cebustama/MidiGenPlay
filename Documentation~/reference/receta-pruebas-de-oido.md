# Receta: pruebas de oído por casos (MidiGenPlay + ALWTTT)

Material de apoyo, no es autoridad. Nació en V4 (comping que escucha los acentos, 2026-11-20). Claudio la pidió como formato fijo para validar muchos casos musicales de una vez, antes de programar. Ejemplo completo: `Documentation~/research/v4-comping-pruebas/` (página https://claude.ai/artifact/Uw3R7cfAzvkYQyWLxzFTxv; resultados en `resultados-2026-11-20.md`).

Es distinta de la **hoja de oído a ciegas** de ALWTTT, que sirve para elegir entre A y B sin saber cuál es cuál (`ALWTTT25/Docs/reference/taller-armonia/prueba-oido-p1p5/`). Aquí cada caso se oye sabiendo qué es, apagado frente a encendido, y la pregunta es «¿esto suena bien y vale la pena?».

## Cuándo usarla

- Después de las decisiones en formato D y antes de escribir código, cuando una decisión deja abiertas variantes que solo se juzgan de oído.
- Cuando Claudio dice «quiero probar» o pide una lista de casos.
- También para comprobar ideas nuevas tras un batch (ronda 2), con el motor ya hecho como base.

## Qué lleva la página

1. **Casos con letra (A, B, C…), agrupados por decisión** (p. ej. «D2 · qué figuras se parten»). Unos 20–30 casos por página; si hay más, dos rondas.
2. **Cada caso tiene:**
   - título corto y una línea que dice qué cambia y qué escuchar;
   - etiqueta **motor** (lo que el motor hará tal cual), **variante** (no existe todavía; candidata a opción de carta) o **referencia** (base para comparar);
   - dibujo de dos compases: batería, acentos, y cada pista con lo apagado como fantasma punteado y lo encendido relleno; ▲ en los ataques nuevos;
   - **▶ Apagado** y **▶ Encendido**, que suenan en bucle con el mismo sintetizador;
   - **✓ ~ ✗** y un campo de nota.
3. **Barra fija** con ■ Parar y el contador «N de M con nota».
4. **«Copiar resultados»**, que da un bloque de texto para pegar en el chat:
   `V4-PRUEBAS` y debajo una línea por caso: `<letra> <✓/~/✗> <título> — <nota>`.
   Las notas se guardan en `localStorage` (una clave por página) para no perderlas al recargar.

## Cómo construirla

- **Porta el planificador real a JS dentro de la página**, con las mismas constantes que el C# (márgenes, topes, umbrales). Las variantes se añaden como opciones del planificador, no como casos dibujados a mano: así lo que gusta ya está medio diseñado.
- **Patrones y figuras exactos del motor** (las mismas posiciones, duraciones y curvas de velocidad), copiados del código y no de memoria.
- **Sintetizador simple con Web Audio** (kit de batería, teclado, bajo). Juzga el ritmo y la dinámica, no el timbre: dilo en la página.
- **Antes de publicar, vuelca el plan de cada caso con node** (extraer el `<script>`, simular el DOM con un `Proxy`, llamar a la función que calcula el plan). Comprueba que cada caso hace lo que su texto dice, que dos casos no suenan igual sin querer y que ningún umbral deja un caso mudo (en V4: la bossa no llegaba a 0,6 y se le puso 0,35, dicho en el texto).
- Mismo estilo visual que el wrapped de la sesión; artefacto privado; fuente en `Documentation~/research/<sesion>-pruebas/` (o en `ALWTTT25/Docs/reference/` si la prueba es del juego).

## Después

- Guarda el bloque pegado, tal cual, en `resultados-<fecha>.md` junto a la página, con una lectura breve: qué entra al motor, qué ideas nuevas salen y qué no tuvo efecto.
- Si Claudio pregunta si dos casos son iguales, compruébalo con el volcado antes de contestar.
- Las ideas nuevas que salgan de las notas van a una ronda 2 con la misma página, no directo al código.
