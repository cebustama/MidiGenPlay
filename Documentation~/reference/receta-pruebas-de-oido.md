# Receta: pruebas de oído por casos (MidiGenPlay + ALWTTT)

Material de apoyo, no es autoridad. Nació en V4 (comping que escucha los acentos, 2026-11-20). Claudio la pidió como formato fijo para validar muchos casos musicales de una vez, antes de programar. Ejemplo completo: `Documentation~/research/v4-comping-pruebas/` (página https://claude.ai/artifact/Uw3R7cfAzvkYQyWLxzFTxv; resultados en `resultados-2026-11-20.md`).

Tiene dos fases: **la página de oído** (abajo), antes de programar, y **las pruebas en el juego con recetas** (última sección), con el código ya hecho.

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
3. **Barra fija** con ■ Parar, un selector de **BPM** y el contador «N de M con nota». Parar corta el sonido al instante: todo pasa por un bus de ganancia por reproducción que se apaga en unos milisegundos (Claudio, 2026-11-26). Cambiar el BPM con algo sonando lo reinicia al tempo nuevo.
4. **«Copiar resultados»**, que da un bloque de texto para pegar en el chat:
   `V4-PRUEBAS` y debajo una línea por caso: `<letra> <✓/~/✗> <título> — <nota>`.
   Las notas se guardan en `localStorage` (una clave por página) para no perderlas al recargar.

5. **Si el caso es una melodía o una progresión, su camino a las cartas** (Claudio, 2026-12-24): cuáles, de quién y en qué orden. Va en la página o en el documento de diseño que la acompaña.
6. **Si el caso es una sorpresa,** pasarla por la lista de `../research/2026-12-24-temas-y-giros.md`, punto 4.

## Cómo construirla

- **Porta el planificador real a JS dentro de la página**, con las mismas constantes que el C# (márgenes, topes, umbrales). Las variantes se añaden como opciones del planificador, no como casos dibujados a mano: así lo que gusta ya está medio diseñado.
- **Patrones y figuras exactos del motor** (las mismas posiciones, duraciones y curvas de velocidad), copiados del código y no de memoria.
- **Varía los acordes entre casos** cuando lo que se prueba es un intervalo: transporta (Cm↔D♭m, Em↔Fm, A♭m↔Am…) para que no suenen siempre los mismos (Claudio, 2026-11-26).
- **Sintetizador simple con Web Audio** (kit de batería, teclado, bajo). Juzga el ritmo y la dinámica, no el timbre: dilo en la página.
- **Antes de publicar, vuelca el plan de cada caso con node** (extraer el `<script>`, simular el DOM con un `Proxy`, llamar a la función que calcula el plan). Comprueba que cada caso hace lo que su texto dice, que dos casos no suenan igual sin querer y que ningún umbral deja un caso mudo (en V4: la bossa no llegaba a 0,6 y se le puso 0,35, dicho en el texto).
- **Pruebas de finales y de bucle en dos vueltas** (Claudio, 2026-12-06, ronda 2 de «No llegar»: «el loop por sí solo no me convence, porque no resuelve nunca»). Cuando lo que se prueba es cómo termina o cómo cierra el bucle, B dura dos vueltas: la 1.ª con la variante y la 2.ª con el comportamiento de siempre (A). A son dos vueltas de A. «Final» toca el final de la 1.ª vuelta y entra en la 2.ª. Ejemplo: `research/2026-12-06-no-llegar/build3.py` (campo `bars: 16` de la plantilla).
- **Las cartas que dependen de la voz real** (el Grito de Ziggy) no se juzgan con el sintetizador de la página: van directas al Banco de cartas (2026-12-06).
- Mismo estilo visual que el wrapped de la sesión; artefacto privado; fuente en `Documentation~/research/<sesion>-pruebas/` (o en `ALWTTT25/Docs/reference/` si la prueba es del juego).

## Después

- Guarda el bloque pegado, tal cual, en `resultados-<fecha>.md` junto a la página, con una lectura breve: qué entra al motor, qué ideas nuevas salen y qué no tuvo efecto.
- Si Claudio pregunta si dos casos son iguales, compruébalo con el volcado antes de contestar.
- Las ideas nuevas que salgan de las notas van a una ronda 2 con la misma página, no directo al código.

## Segunda fase: pruebas en el juego con recetas (Banco de cartas)

Cuando el código ya está y la suite pasa, lo aprobado se oye con los sonidos del juego en el **Banco de cartas de ALWTTT** (*ALWTTT ▸ Card Bench*; interfaz solo en inglés). Formato fijado en WH-1a (Claudio, 2026-11-27), a partir del de V4. Ejemplo completo: `Documentation~/research/2026-11-26-wh1a-pruebas/juego.html` (https://claude.ai/artifact/B8DEzuvcBX5EwRQjya73xA).

**El material lo crea un script, nunca el inspector a mano.** Va en `ALWTTT25/Assets/Scripts/Editor/<Sesión>_<Tema>Tool.cs`, bajo el menú *ALWTTT ▸ Sesiones ▸ <sesión> ▸ …*. Es reejecutable: crea o sobrescribe las progresiones y patrones de prueba en `Assets/Dev/TestCards/<sesión>/`, con el mismo importador que el editor. Solo toca las cartas TEST en lo imprescindible, y la página dice cómo deshacerlo con `git checkout`.

**La página de pruebas en el juego** (una por sesión, privada; fuente `juego.html` junto a la de oído):

- **Una ficha por prueba**, con:
  - número;
  - la letra del caso de la página de oído, o NUEVO;
  - la progresión y el modo;
  - **dos recetas, la de la columna A y la de la B**, cada una con su botón «Copiar». En cada receta se resalta lo único que cambia entre A y B.
- **Qué escuchar**: una o dos frases concretas sobre lo que debería oírse en B frente a A, con lo esencial en negrita. Se escriben como pregunta cuando la prueba sirve para decidir algo, por ejemplo: «¿así quieres que suene el nivel 2?».
- **Grupos por tipo de prueba:**
  - el modo apagado contra encendido;
  - las variantes, donde A lleva el modo encendido y B la variante, para comparar solo la variante;
  - las opcionales.
- **✓ ~ ✗, nota y barra fija**: el progreso y «Copiar resultados», que da `<SESIÓN>-JUEGO` con una línea por prueba.
- **Antes de empezar** y **Al terminar**: casillas para marcar, entre ellas el script de preparación, «B uses A's seed» y cómo deshacer.

**Las recetas** las lee «📥 Paste recipe» del Banco (`CardBenchWindow.PasteRecipe`). Son líneas en cualquier orden, y `#` empieza un comentario:

```
clear                                              # vacía la columna (cartas, formación, BPM)
bench seed=7 bpm=90 progression=WH1a_01            # también pattern=<DrumPatternData>
chords expr=Block lines=on                         # añade TEST_Chords a Sibi si falta
bass expr=Block tone=RepeatedNote mode=Off         # añade TEST_Bass a Conito si falta
```

- **`chords`** acepta `card=` y `who=`, además de:
  - `expr`, `rate`, `sched`, `phrase`, `every` y `inst`;
  - el bloque de escucha: `mode`, `thr`, `max`, `stab`, `lanes`, `boost`, `cut`, `fill`, `entry`, `close`, `fullChord`, `fullBoost` y `avoid`;
  - **`lines=off|on|top|double|seconds|root|low|card`**, el planificador de líneas de WH-1a. `noseconds` se lee como `on`.
  - **`push=off|8|16|swing restrike=on|off breath=off|16|8 pushdens=0..1`**, el ritmo armónico de WH-1b (`swing` es de WH-1d).
  - **`lead=off|a|b|c leadevery=1|2`**, la preparación de WH-1d (a = en el tiempo, b = un tiempo antes, c = una semicorchea antes; `leadevery=2`, cambios alternos).
- **`bass`** acepta lo mismo que `chords` salvo `rate`, `lines` y las de ritmo armónico, y añade `tone`, `pstyle`, `ptech`, `psnare`, `pdead`, `pseed`, `variant` y `hrfollow=on|off`.
- **Lista completa y al día de claves y herramientas:** `D:\Projects\ALWTTT25\Docs\reference\Herramientas_de_prueba.md`.
- **`drums card=… who=… pattern=…`** (WH-1d) añade la batería (TEST_Rhythm en Robot C2 por defecto; `_` = espacio en `who`) y cómo marca el empuje: `kick=off|move|add crash=off|all|alt|phrase hat=keep|mute snare=on|off openhat=on|off setup=on|off leadin=on|off fills=N`. En una prueba B, escribe todas las claves, para que no se cuelen los valores de la carta.
- **`melody card=… who=…`** añade una carta de melodía.

Todo es solo para ese render: las cartas no se tocan. Con las dos columnas pegadas, «Render both» y «⇄ Toggle A/B».

- **Empieza cada receta con `clear`** y monta la columna entera, para que la prueba no dependa de lo que quedó de la anterior.
- **Bajo neutro** para que alguien toque la fundamental sin distraer: `bass expr=Block tone=RepeatedNote mode=Off`. Sin batería, salvo que la prueba sea de ritmo.
- **Antes de proponer una receta, comprueba en `PasteRecipe` que cada clave existe.** Si falta un ajuste que hace falta comparar, añádelo al Banco como fila por carta y como clave de receta: el ajuste en un clon del bundle (`ApplyBundleOverrides`) y la salida en `Recipe()`. Es más fiable que pedir que se cambie el inspector entre los dos renders.
- **Ojo con los grados Roman:** el ♭ y el ♯ se aplican sobre la escala del modo de la progresión. En Aeolian, `iii` ya es mi♭ y `♭iii` sería re. Con **Adopt Progression Tonality** en la carta, el modo de la progresión manda sobre el del gig.
- **Resultados:** el bloque pegado va a `resultados-juego-<fecha>.md` junto a la página.
