# ARRANQUE · CONEXION-1, rebanada 3: el nivel mueve a toda la banda

**Hecha el 2026-12-03** (suite en verde, gig PASS); sigue `ARRANQUE_conexion_rebanada4.md`. Planificación, no autoridad. Escrito el 2026-12-02 al cerrar las rebanadas 1 y 2. Sesión entre proyectos (MidiGenPlay + ALWTTT), con el peso en el paquete.

## El objetivo

Claudio, 2026-12-02: «La idea es que todos se escuchen y conversen entre todos.» Hoy `PartConfig.Connection` solo gobierna a la voz y al bajo que le contesta. En esta rebanada **el mismo dato resuelve también los ajustes de escucha del bajo, los acordes y la batería**, para que las diez manos de ALWTTT suenen distinto al subir de nivel.

Marco de diseño (las tres dimensiones, `IDEA_niveles_de_coordinacion.md`): **protagonismo** (de cada músico), **conexión** (del combo activado) y **estilo** (de la canción). Esta rebanada es solo conexión, pero deja el hueco para las otras dos.

## Lo que ya está (rebanadas 1 y 2, 2026-12-02)

- **Paquete.** Pisos `AtLeastListening / AtLeastConversation / AtLeastEcho` (solo suman a la carta); mandos 0–3 sin cambios; el eco que pide el nivel es entero. Autoridad: Orquestación §5.7.
- **ALWTTT.** `SongConfigBuilder.ConnectionLevel()` es el único punto de decisión (hoy F5 ▸ Música ▸ «Conexión de la banda», `conexion.nivel`); las claves de caché de voz y bajo llevan `|cx:N`; `CompositionSession` recompone el loop si el nivel cambió.
- **De oído.** `research/2026-12-02-conexion-pruebas/resultados-2026-12-02.md`. La tabla de abajo sale de ahí.

## Decisiones ya tomadas (no reabrir)

- **D3 piso:** en el juego, el nivel solo suma a lo que la carta ya hace. Los mandos existen para el Banco y los tests.
- **D7:** el nivel gobierna a **quien sigue**, no el estilo de la carta. Que los acordes empujen una corchea es estilo; que el bajo y la batería lo sigan es conexión.
- **D8:** cuatro peldaños (0–3), los mismos nombres para toda la banda.
- Una sola cifra por loop: la mano es la combinación exacta de roles, así que cada músico presente traduce el nivel a sus propios ajustes.

## La tabla a resolver

Punto de partida: `research/2026-12-02-conexion-pruebas/build_banda.py` (diccionarios `CHORDS`, `BASS`, `DRUMS`), con dos correcciones de oído.

| Nivel | Acordes (Accent Follow) | Bajo (Accent Follow + plan) | Batería (marcas del plan) |
| --- | --- | --- | --- |
| **0 · independientes** | Off | Off; no sigue el empuje | No marca |
| **1 · se escuchan** | **Golpes nuevos, pocos** (por oír: `AttacksAndGaps`, tope 1 por compás) | **Golpes nuevos, pocos**; sigue el empuje | Bombo añadido en el empuje |
| **2 · conversan** | `AttacksAndGaps`, carril de la caja, sin pisarse | `Attacks`, carril del bombo, sin pisarse; sigue el empuje | + crash en cambios alternos y preparación |
| **3 · como uno** | + platos, entrada y cierre del fill, acorde entero | + toms, entrada y cierre del fill | + crash en cada cambio, caja de preparación, hi-hat abierto |

Correcciones respecto a la batería de oído:

- **Nivel 1:** «reforzar» (`Reinforce`) no se oía (✗). Debe traer golpes nuevos. El valor exacto (tope por compás, umbral) se decide con una prueba corta.
- **Nivel 3 de acentos:** no avanzaba lo bastante (~). Se deja como está y se completa en la rebanada 4 (unísono exacto, fill de batería en el turno).
- **El empuje** (bombo → crash alterno → crash en cada cambio): aprobado entero, no tocar.

## Decisiones abiertas (proponer con opciones y recomendación antes de programar)

- **R1 · Dónde vive la tabla.** A) constantes en el código; B) un dato (clase serializable con valores por defecto) que un estilo pueda sustituir después. Recomendación inicial: B, por la dimensión de estilo.
- **R2 · Piso campo a campo.** Con voz y bajo el piso era fácil (encendido o no). Aquí hay modos, carriles, topes y casillas: definir qué significa «solo sumar» para cada campo (p. ej. modo = el más alto de carta y nivel; carriles = unión; `avoid` = o lógico). Recomendación inicial: una función `Max` por campo, con test de «un piso nunca baja la carta».
- **R3 · El nivel 1 exacto.** Dos o tres candidatos para oír (tope 1 por compás; solo en el tiempo 1; umbral alto).
- **R4 · Crash en cada cambio.** ¿Se queda en conexión 3 o pasa a protagonismo de la batería? Claudio lo oye como protagonismo. Recomendación inicial: dejarlo en conexión 3 hasta que el protagonismo cambie la música, y apuntarlo.
- **R5 · Cuándo escucha la batería.** La batería compone primero (PASS 0) y hoy solo lee el plan de ritmo armónico. No cambia en esta rebanada; el fill en el turno del bajo es de la 4.

## Trabajo previsto

1. **Paquete: el resolvedor.** Una función por bloque que, dado el nivel, devuelve el bloque que rige, como ya hacen `MelodyCardConfigSO.ListenAt` y `BassAnswerSettings.At`:
   - `AccentFollowSettings` del bajo y de los acordes;
   - `followHarmonicRhythm` del bajo;
   - `HarmonicRhythmMarkSettings` de la batería.
   Mando y piso. Nunca se escribe el asset. `ByCards` = byte-idéntico.
2. **Paquete: dónde se lee.** `BassTrackComposer`, `ChordTrackComposer` (o como se llame el de Backing), el composer de ritmo y los prepasses del orquestador que hoy miran la carta (`ListensToDrums`, reclamos de acentos, plan de ritmo armónico). Buscar cada lectura directa de la carta y pasarla por el resolvedor.
3. **Tests.** Paridad como en `BassAnswerTests`: cada nivel suena como las cartas que dicen lo mismo; `ByCards` byte-idéntico; un piso nunca baja la carta; determinismo.
4. **ALWTTT: claves de caché.** `SongConfigBuilder.ConnectionSegment` hoy solo marca Melody y Bassline: pasa a todas las pistas que el nivel toca. `ListenSegment` y `HarmonicRhythmSegment` deben mirar el bloque resuelto al nivel, no el de la carta (igual que se hizo en `TurnsSegment`).
5. **Banco.** `bench conn=` pasa a mover a toda la banda. Comprobar que una receta con `mode=`, `lanes=`… sigue mandando sobre el nivel cuando se escribe (o decidir el orden y documentarlo).
6. **Pruebas de oído.** Batería corta (8 como máximo): la escalera entera con `conn=` solo, sin ajustes a mano, comparada con `CONEXION-BANDA`. Y un gig con F5, mazo `conexion1-smoke`.
7. **Documentación.** Orquestación §5.7, SSoT de bajo, de acordes y de batería, `CURRENT_STATE.md`, `Herramientas_de_prueba.md`.

## Después (no entra aquí)

- **Rebanada 4 · lo nuevo:** unísono exacto, fill de batería en el turno del bajo, eco condicionado a que la melodía tenga variedad (D6), respuesta sin silencios en tempos lentos. Con página de oído antes: no existe en el motor.
- **Rebanada 5 · el juego:** de la mano al nivel en `ConnectionLevel()` y el texto de la mano. Tras ECON-3b, con Matías (D2).
- **Protagonismo en la música** y **estilo como dato** (I1 de la cola).
- **La voz:** `ALWTTT25/Docs/planning/active/ARRANQUE_voz_acento_respiro.md`.

## Límites y avisos

- Solo 4/4; solo melodías por figura; los solos no escuchan (SOLO-1).
- Lead y Harmony quedan fuera: no tienen mano.
- ALWTTT suele tener cambios sin confirmar de otras sesiones: mirar `git status` antes de tocar `SongConfigBuilder`, `CompositionSession` o `DevTuning`, y confirmar solo los trozos propios.
- Hay dos cachés en ALWTTT: la de stems (`MidiMusicManager`, por clave) y la de la parte (`CompositionSession._partCache`, que repite el loop si nadie jugó carta). Un ajuste nuevo que cambie la música sin tocar el modelo tiene que invalidar la segunda (así se hizo con el nivel).
- El filtro de logs oculta `[Session]` y la categoría de música: para comprobar la semilla, mirar la cabecera de `DevTelemetry/composicion_*.log`.

## Para empezar, pegar

> Sesión CONEXION-1, rebanada 3 (MidiGenPlay + ALWTTT). Lee `MidiGenPlay/Documentation~/planning/active/ARRANQUE_conexion_rebanada3.md`, Orquestación §5.7, `research/2026-12-02-conexion-pruebas/resultados-2026-12-02.md` y `build_banda.py`, y `ALWTTT25/Docs/reference/Herramientas_de_prueba.md`. Primero dime si la suite sigue en verde tras el cierre del 2-dic. Después proponme R1–R5 con opciones y recomendación, y con mi OK programa el resolvedor del nivel para bajo, acordes y batería, con sus tests de paridad, las claves de caché y una batería corta de oído.
