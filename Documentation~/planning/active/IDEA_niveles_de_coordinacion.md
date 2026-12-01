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

## Conexiones

- ALWTTT: el combo **SECCIÓN RÍTMICA** (COMBOS-1) podría subir el nivel de coordinación del bajo y la batería; la química entre personajes, también.
- Niveles de pista (ALWTTT, 2026-11-12) y estilos (I1 de la cola): mismo patrón de «un dato que resuelve muchas perillas».

## Ronda 2 de pruebas (candidatos)

Los ya apuntados (J/L compases alternos, N último stab a contratiempo, U «ceder», Y ritmos no tradicionales), el golpe en silencio con figura Offbeat (prueba 3: tapa el contratiempo), y la escalera de arriba, nivel por nivel, en la página y en el juego.
- **Batería ↔ acordes (2026-11-26):** el plan de ritmo armónico compartido (D-WH-1 = A) es el nivel «cierran juntos» entre C2 y Sibi: los dos leen dónde cambia el acorde. Diseño y prioridades según quién suena en [`../../research/2026-11-26-wormhole-y-neorriemanniana.md`](../../research/2026-11-26-wormhole-y-neorriemanniana.md).
- **Protagonismo de la batería (WH-1d, 2026-11-30).** El crash en el empuje funciona como un nivel: sin crash = 1, cambios alternos = 2, cada cambio (y con fill) = 3, «mucho protagonismo» (pruebas 6 y 15 del juego). Claudio, prueba 16: «tendría sentido pasar de A a B de un loop a otro»: la preparación y el crash como variación entre repeticiones, para que la banda suba de nivel a lo largo de la canción. Candidato a la métrica de nivel de V8.
- **Disco + fill en el juego (tangente de WH-1d).** En la página gustó; comprobar con qué carta del juego suena así.
