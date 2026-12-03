# Idea · Niveles de coordinación entre pistas

Claudio, 2026-11-20, tras las pruebas en el juego de V4 (todas ✓; resultados en `research/v4-comping-pruebas/resultados-juego-2026-11-20.md`): «ME ENCANTA ESTA DIRECCIÓN». Igual que cada pista podría tener niveles de complejidad (ALWTTT `Docs/reference/ideas/2026-11-12_niveles_de_pista.md`), **las pistas que se escuchan tendrían niveles de coordinación**: qué tan conectados tocan. Subirían con jugadas sucesivas, con la química entre personajes o con combos.

Estado: idea, sin decidir. Antes de programar: segunda tanda de pruebas de oído con el mismo formato (página A–Z, luego el juego con recetas).

## Propuesta inicial de escalera (borrador del agente, por oír)

Cada nivel es una combinación de lo que ya existe en `AccentFollowSettings`, salvo el último.

| Nivel | Nombre tentativo | Qué hace | Prueba que lo mostró |
| --- | --- | --- | --- |
| 0 | Cada uno a lo suyo | Accent Follow Off | — |
| 1 | Se oyen | Reinforce: más fuerte donde cae un acento | caso A de la página |
| 2 | Se reparten | Attacks con carriles complementarios (bajo en el bombo, acordes en la caja) | 7 |
| 3 | Dialogan | Los dos escuchan todo y no se pisan (Avoid Claimed) | 7b («por aquí va la cosa») |
| 4 | Cierran juntos | + golpe de entrada y cierre del fill | 8 |
| 5 | Unísono total | Los dos tocan **exactamente** los mismos acentos, ni más ni menos | 7c, falta: hoy cada uno decide con su umbral y su tope |

## Lo que falta en el motor

- **Unísono exacto (nivel 5):** un modo en el que el segundo seguidor copia el plan del primero (sus golpes nuevos) en lugar de decidir por su cuenta. Hoy `avoidClaimedAccents = false` solo deja de evitar; no obliga a coincidir.
- **El nivel como dato:** un campo de nivel que resuelve las perillas (como Random resuelve desde la semilla), para no exponer trece ajustes en cada bundle (la preocupación de Claudio de la prueba 1).
- **Reglas de diseño y patrones algorítmicos:** escribir qué gusta y por qué, como reglas (Music Lab), y hacer que los niveles las sigan. Fuentes: los resultados de V4 (A–Z y juego) y las recetas que Claudio apunte con 📋.

## Primera rebanada hecha (2026-12-01)

V7x dejó un nivel como dato para **voz y bajo**: `PartConfig.Connection` (independientes, se escuchan, conversación con frases propias, eco). No toca Accent Follow ni el ritmo armónico: extender el mismo dato a batería, acordes y bajo es lo que queda de esta idea. Claudio añadió una segunda dimensión, el **protagonismo** (nivel de pista), que se cruza con la conexión. Ver `ARRANQUE_niveles_de_conexion.md`.

## Las tres dimensiones de la composición (Claudio, 2026-12-02)

«Es importante tener en mira el objetivo desde el comienzo del diseño.»

| Dimensión | De quién es | Qué mueve en la música | Estado |
| --- | --- | --- | --- |
| **Protagonismo** | De cada músico (nivel 1–3, ALWTTT NIVELES-1) | Cuánto destaca su parte: densidad, registro, volumen, fills, solos | Existe en el juego; aún no cambia la música |
| **Conexión** | Del combo activado (la mano: la combinación exacta de roles que suena) | Cuánto se escuchan: acentos, empujes, turnos, eco | Voz y bajo hechos; el resto, rebanada 3 (`ARRANQUE_conexion_rebanada3.md`) |
| **Estilo** | De la canción (jazz, funk, rock, bossa…) | El vocabulario: patrones, frases, swing, figuras | Implícito en cada carta; no es un dato (I1 de la cola) |

Consecuencias de diseño (lectura del agente, aceptada como dirección):

- **El protagonismo le da dirección a la conexión:** pregunta quien más protagonismo tiene. El eco pide las dos altas: con una melodía plana el eco baja (prueba 6 de `CONEXION-ESCALERA`, ✗).
- **El estilo pone el vocabulario y el nivel elige cuánto se usa.** Por eso el nivel resuelve una tabla que un estilo podrá sustituir, no valores fijos en el código; y por eso el juego manda pisos (la carta, que hoy lleva el estilo, nunca empeora).
- **Las pruebas no se multiplican:** cada eje toca ajustes distintos; se prueba cada uno por separado y unas pocas esquinas.
- Una sola cifra por loop basta para la conexión, porque la mano es exacta: cada músico presente la traduce a sus propios ajustes.

Resultados de oído de la escalera para toda la banda: `research/2026-12-02-conexion-pruebas/resultados-2026-12-02.md`.

Rebanada 3 (cerrada el 2026-12-03: suite en verde, `CONEXION-R3` 6 de 6 ✓, gig PASS): la tabla es un dato, `BandConnectionTable` (R1 = B), con un hueco en `PartConfig.ConnectionTable` para que un estilo traiga la suya. **Apuntes para los otros dos ejes:**

- **R4 · crash en cada cambio:** Claudio lo oye como protagonismo de la batería. Se queda en conexión 3 hasta que el protagonismo cambie la música; entonces es el primer candidato a moverse de eje.
- **R6 · `Phrases`, `Random` y `SlapPocket` son estilo:** el nivel no los toca. Cuando el estilo sea un dato, son lo primero que pasa a él.
- **Misma conexión, distinto protagonismo (Claudio, 2026-12-03, prueba 7 de `CONEXION-R3`):** el candidato B del nivel 1 (umbral 0.9, tope 2) «es más simple, notas más planas, pero se nota que se escuchan; en A el bajo se luce más». Primer ejemplo oído de cruzar los dos ejes: el mismo peldaño de conexión, con el protagonismo del bajo bajo (B) o alto (A). C (solo en los platos) queda por debajo de A.
- **El estilo trae su tabla:** ALWTTT ESTILOS-Y-GUSTOS-1 (`ALWTTT25/Docs/planning/active/ARRANQUE_ESTILOS-Y-GUSTOS-1.md`) pondrá un género por carta de composición. Es el sitio natural para llenar `PartConfig.ConnectionTable` por estilo (funk, rock…). Sin implementar.
- **Comparabilidad:** COMPOSICION-1 de ALWTTT cambiará el mazo inicial y ligará el tempo a la carta de batería. Las pruebas de oído con semilla fija y el mazo `conexion1-smoke` hay que fecharlas con el commit de ALWTTT y el del paquete con los que se oyeron (la rebanada 3 se oye sobre ALWTTT `d8559f2` y los cambios de la rebanada sin commitear).

## Conexiones

- ALWTTT: el combo **SECCIÓN RÍTMICA** (COMBOS-1) podría subir el nivel de coordinación del bajo y la batería; la química entre personajes, también.
- Niveles de pista (ALWTTT, 2026-11-12) y estilos (I1 de la cola): mismo patrón de «un dato que resuelve muchas perillas».

## Ronda 2 de pruebas (candidatos)

Los ya apuntados (J/L compases alternos, N último stab a contratiempo, U «ceder», Y ritmos no tradicionales), el golpe en silencio con figura Offbeat (prueba 3: tapa el contratiempo), y la escalera de arriba, nivel por nivel, en la página y en el juego.
- **Batería ↔ acordes (2026-11-26):** el plan de ritmo armónico compartido (D-WH-1 = A) es el nivel «cierran juntos» entre C2 y Sibi: los dos leen dónde cambia el acorde. Diseño y prioridades según quién suena en [`../../research/2026-11-26-wormhole-y-neorriemanniana.md`](../../research/2026-11-26-wormhole-y-neorriemanniana.md).
- **Protagonismo de la batería (WH-1d, 2026-11-30).** El crash en el empuje funciona como un nivel: sin crash = 1, cambios alternos = 2, cada cambio (y con fill) = 3, «mucho protagonismo» (pruebas 6 y 15 del juego). Claudio, prueba 16: «tendría sentido pasar de A a B de un loop a otro»: la preparación y el crash como variación entre repeticiones, para que la banda suba de nivel a lo largo de la canción. Candidato a la métrica de nivel de V8.
- **Disco + fill en el juego (tangente de WH-1d).** En la página gustó; comprobar con qué carta del juego suena así.
