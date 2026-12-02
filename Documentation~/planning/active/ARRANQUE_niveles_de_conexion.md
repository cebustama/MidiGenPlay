# ARRANQUE · CONEXION-1: los niveles de conexión llegan al juego

> **Hecho (2026-12-02).** D1–D5 decididas y las rebanadas 1 y 2 cerradas. Lo que sigue está en [`ARRANQUE_conexion_rebanada3.md`](ARRANQUE_conexion_rebanada3.md). Este archivo queda como registro de las decisiones de partida.

Planificación, no autoridad. Escrito el 2026-12-01 al cerrar V7x. Sesión entre proyectos: el paquete (MidiGenPlay) ya tiene el parámetro; falta oírlo y que ALWTTT lo fije.

## De dónde viene

Idea de Claudio (página de oído de V7x, caso S, y prueba 23 de la batería): asociar la interacción musical al **nivel de relación** del gameplay (los combos). «Al principio solo tocan cosas independientes. Después se empiezan a escuchar. Después pregunta y respuesta con frases independientes. Después, pregunta y respuesta real, tomando en cuenta lo que dijo el otro.» Y dos dimensiones: **protagonismo** (nivel de pista) y **conexión** entre los músicos; con las dos altas, eco y cosas mejores.

Dirección que marcó al cerrar V7x: «Todo lo que suena como que los músicos se están escuchando y conversando musicalmente, es lo que hay que enfocarse, potenciar y mostrar.»

## Lo que ya está hecho (2026-12-01, MGP-BAND-CONNECTION-1)

- **Paquete.** `SongConfig.PartConfig.Connection` (`BandConnection`): `ByCards` (por defecto, byte-idéntico), `Independent`, `Listening`, `Conversation`, `Echo`. Es un **mando**, no un techo: desde `Independent` manda sobre el modo, los turnos y el eco de las dos cartas; el resto de cada bloque sigue siendo de la carta. Autoridad: Orquestación §5.7, Melody §7.4, Bass §3.11.
- **Tests.** `BassAnswerTests`: `Connection_ResolvesTheBlocksOfBothCards` y `Connection_EachLevelSoundsLikeTheCardsThatSayTheSame`. **Sin correr en Unity.**
- **Banco.** Desplegable «Connection» por columna y receta `bench conn=cards|0|1|2|3`. **Sin probar en Unity.**
- **Batería corta.** `research/2026-12-01-v7x-pruebas/juego-conexion.json` (`V7X-CONEXION`, 4 pruebas, de `build_conexion.py`): 0→1 con Rise Up, 1→2 y 2→3 con Blues, 0→3 con Grito en funk.
- **Cartas de Zig** (ALWTTT, a mano en el YAML; sin abrir en Unity): Rise Up (respirar, aterrizar, anticipar el bombo), Showtime y Balada (respirar), Grito (respirar, imantar, hueco), Blues (respirar al 50 %, hueco y **turnos**). Empujar está apagado en las cinco.

## Paso 0 · Lo que hace Claudio antes (15 min)

1. Abrir Unity y dejar que importe. Correr la suite de EditMode: los dos tests `Connection_*` son nuevos.
2. Cargar `juego-conexion.json` en el Banco y juzgar las 4 pruebas con ▶ with voice.
3. Jugar un gig corto: las cinco cartas de Zig ahora escuchan. Si algo suena peor que antes, decir qué carta.

## Decisiones (proponer con opciones y recomendación antes de programar)

- **D1 · Qué combo manda.** Los combos son manos por roles (`ALWTTT25/Assets/Scripts/Data/Gig/ComboHands.cs`). Con bajo y melodía hay cuatro: «Línea directa» (bajo + melodía), «A pulso» (bajo + acordes + melodía), «Power trío» (batería + bajo + melodía) y la banda entera. Opciones: A) solo «Línea directa»; B) el nivel más alto de cualquier mano activa que contenga bajo y melodía. Recomendación inicial: B.
- **D2 · Qué nivel de combo da qué peldaño.** `ComboHands.Level(id)` empieza en 1. Propuesta por oír: sin mano activa = lo que digan las cartas; nivel 1 = `Listening`; nivel 2 = `Conversation`; nivel 3 o más = `Echo`. Es diseño de juego: va con Matías (ECON-3b).
- **D3 · Mando o piso.** Hoy el nivel manda también hacia abajo (`Independent` apaga una carta que escucha). En el juego, ¿una mano de nivel 1 debe quitarle los turnos a la carta de Blues? Opciones: A) mando puro; B) el combo solo sube: se toma el máximo entre lo que dice la carta y lo que da el combo. Recomendación inicial: B, para que una carta ganada nunca empeore. B pide un pequeño cambio en el paquete (resolver el «nivel de la carta» y tomar el máximo).
- **D4 · Cómo se le cuenta al jugador.** Texto del combo, un aviso al subir de peldaño, nada. Mínimo para la prueba cerrada: una línea en la descripción de la mano.
- **D5 · Antes o después de la prueba cerrada del 11-dic.** Depende de ECON-3b y de lo que salga del paso 0.

## Trabajo previsto

1. **Clave de caché (obligatorio en cuanto el juego fije un nivel).** `SongConfigBuilder`: el nivel entra en el hash de las pistas Melody y Bassline, y `ListenSegment` / `TurnsSegment` usan `ListenAt(level)` y `EchoesVoice(level)` en lugar de mirar la carta. Sin esto, un stem cacheado de otro nivel suena en su lugar.
2. **De dónde sale el nivel.** `SongConfigBuilder.FromModel` escribe `PartConfig.Connection` desde el estado del gig (D1, D2). Hasta que ECON-3b cierre, una clave de F5 (`DevTuning`) que lo fuerce a mano sirve para probar en un gig real.
3. **Paquete, solo si D3 = B.** `BandConnection` como piso: función que da el nivel propio de un par de cartas y `max` con el pedido. Con paridad de tests.
4. **Pruebas.** Batería corta (8 como máximo, pedido de Claudio del 2026-12-01) y un smoke en el gig: la misma canción con la mano en nivel 1, 2 y 3.
5. **Documentación.** Orquestación §5.7 («Host duty» pasa a estar cumplido), SSoT de ALWTTT que toque (preguntar antes), `Herramientas_de_prueba.md`.

## Límites conocidos que hereda

- Solo 4/4 y solo melodías por figura (los solos del Finisher no escuchan: SOLO-1 de la cola).
- El nivel no toca lo que bajo y acordes oyen de la batería (Accent Follow) ni el ritmo armónico. Extenderlo a toda la banda es V8 (`IDEA_niveles_de_coordinacion.md`).
- El ataque y el respiro de la voz no se oyen: sesión de voz, `ALWTTT25/Docs/planning/active/ARRANQUE_voz_acento_respiro.md`.
- ALWTTT tiene trabajo sin confirmar de otras sesiones (ECON-3, ETEREA-2): mirar `git status` antes de tocar `SongConfigBuilder`, `ComboHands` o `DevTuning`.

## Para empezar, pegar

> Sesión CONEXION-1 (MidiGenPlay + ALWTTT). Lee `MidiGenPlay/Documentation~/planning/active/ARRANQUE_niveles_de_conexion.md`, `Sesiones_MidiGenPlay.md` (fila CONEXION-1), Orquestación §5.7 («Connection level») y `ALWTTT25/Docs/reference/Herramientas_de_prueba.md`. Yo te paso: (1) el resultado de la suite, (2) los veredictos de `juego-conexion.json` (4 pruebas) y (3) cómo sonó un gig con las cartas de Zig escuchando. Con eso, proponme D1–D5 con opciones y recomendación, y después la clave de caché y la clave de F5 para forzar el nivel en un gig.
