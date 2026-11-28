# WH-1b · Pruebas en el juego: resultados (2026-11-28)

Las 19 pruebas de `juego.html` se hicieron en el Banco de cartas. El resultado: 13 ✓, 5 ~ y 1 ✗.

El paquete compila y el plan funciona en el juego. En el Editor.log aparece `WH-1b harmonic rhythm … pushed=7/8` (acordes) y `follows the harmonic rhythm: pushed=7/8` (bajo).

La prueba 6 se hizo después de ejecutar el script de WH-1b, que al principio no se había ejecutado y por eso faltaba `WH1b_01`.

```
WH1B-JUEGO
1 ~ Semitono — Me refería a con batería QUE COMPLEMENTE la entrada sincopada. Actualmente la batería en B sigue el ritmo normal. No suena mal, pero no es lo que me refería.
2 ~ Tercera menor — Lo mismo
3 ~ Pop — Mismo, suena muy bien B y se distingue de A, pero no es lo que me refería de la batería.
4 ✓ ii–V–I — muy bien.
5 ✓ Core Minor (progresión real) — Bien. Se me ocurre otra opción para destacar la síncopa: el bajo podría tocar una nota muerta el beat anterior a la entrada y luego la nota acompañando la entrada "temprana" del acorde, que sería lo mismo que se podría hacer con el kick de la batería por ejemplo.
6 ~ 1 + 3 — Si, sigue larguísimo, pero supongo que es porque es en bloque y el acorde apenas queda sonando al final. No me parece mal tampoco que se utilice algo así si se da espacio al resto ede los músicos. Por ejemplo, el acorde de piano podría durar lo 3 compases (o marcar el mismo 3 compases al beat 1) y el bajo podría hacer adornos. Es posible algo así con el motor y es expresable por las cartas?
7 ✓ Semitono — Las dos están muy bien! Ambas me gustan. Cómo describirías el restrike en palabras simples?
8 ✓ Pop — Las dos suenan muy bien. Se sientes como articulaciones diferentes.
9 ✓ Core Minor — No faltan, los cubre de forma mínima, pero suena muy bien e intencionado. Bien! A sigue sonando vacío.
10 ✓ Pop — Suena a respiración, pero es una diferencia sutil con A. Se podría exacerbar un poco con algún setting para comparar de nuevo?
11 ~ ii–V–I — Apenas se nota la diferencia, lo mismo que arriba.
12 ✓ Densidad 0,5 — si, me gusta mucho.
13 ✓ El bajo no sigue — Me encanta, la verdad. Suena muy interesante.
14 ✗ Semicorchea, ahora con batería — Sigue sin funcionar. La única opción es que la batería también lo marque.
15 ✓ Todo junto · 1 + 3 — Si, se llena bastante bien y suena interesante. Muy bien.
16 ✓ Offbeat — No es lo mismo que estilo Ska? Funciona bien.
17 ✓ Arpegio en corcheas — Me encanta. Buenísimo. Me encanta la síncopa jajajaja
18 ✓ Bass Upper Split + re-ataque — Suena raro, me gusta.
19 ✓ Bajo en Phrases — Esto es fantástico. Sobretodo A, pero ambas me encantan y deberían ser accesibles desde el juego lo antes posible. Lo único malo es que en B parece que deja de seguir al bombo, pero sigue sonando muy bien el bajo también creando melodías. A me gusta muchísimo!
```

## Lectura

- **WH-1b queda aprobada en el juego.** El empuje (pruebas 4, 5 y 15), el re-ataque (7–9), la densidad (12), el bajo que no sigue (13) y las figuras (16–19) suenan bien. Ningún resultado pide cambiar el código de WH-1b.
- **La batería tiene que marcar el empuje (pruebas 1–3 y 14 ✗).** La semicorchea solo funciona si la batería la marca. Lo mismo vale para el bajo en Phrases con plan (prueba 19 B): deja de coincidir con el bombo porque el bombo sigue en el tiempo. Todo esto es **WH-1d**: la batería lee el plan, con bombo o crash en `at`.
- **Idea de Claudio para WH-1d (prueba 5):** una nota muerta en el tiempo anterior al empuje, en el bajo y en el bombo. Propuesta: una opción del plan (`lead = Off|Ghost`) que pone una nota muerta en `at − 1`.
- **El silencio se nota poco (pruebas 10 y 11):** las pruebas usaban `breath=16`. Hay que repetirlas con `breath=8`, que ya existe. Si aun así queda corto, se puede añadir un silencio de negra (`breath=4`), que es un cambio pequeño.
- **Una progresión de 1 + 3 compases (prueba 6):**
  - Hoy ya se puede: acordes en `Block` (el acorde dura los 3 compases) y bajo en Phrases, que hace adornos.
  - Que el acorde suene apenas al final es la caída natural del sonido del piano.
  - Volver a tocar el mismo acorde en el 1 de cada compás no existe todavía. Sería una variante del re-ataque (`restrike=bar`), un cambio pequeño en el plan. Hay que decidirlo.
- **Que el bajo en Phrases llegue al juego cuanto antes (prueba 19):** es una tarea de ALWTTT (cartas de bajo con `Phrases`). Pasa a la cola.
- **El re-ataque en palabras simples (prueba 7):** cuando un acorde dura un compás o más, se vuelve a tocar en el «y» del 3, una corchea antes del tiempo 4. Así el compás no se queda vacío y el acorde se «refresca» antes del cambio.
- **Offbeat y ska (prueba 16):** la figura es la del ska y el reggae: el acorde en los contratiempos. Lo que hace sonar a ska es además el tempo rápido, el bajo y la batería en el tiempo y un sonido corto y seco (guitarra o órgano).
- **El Banco de cartas:** Claudio pidió la interfaz solo en inglés (ya lo había pedido antes) y las filas en categorías plegables. Hecho en ALWTTT `91e4af4`.
