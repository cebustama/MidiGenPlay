# ARRANQUE · CONEXION-1, rebanada 4: lo que el motor aún no sabe hacer (HECHA el 2026-12-08)

Planificación, no autoridad. Escrito el 2026-12-03 al cerrar la rebanada 3. Sesión entre proyectos (MidiGenPlay + ALWTTT), con el peso en el paquete.

## El objetivo

Con la rebanada 3, el nivel de conexión ya mueve a toda la banda: voz, bajo, acordes y batería, y la escalera se oye (6 de 6 ✓ en el Banco, PASS en un gig). El peldaño 3 («como uno») ya suena a conversación. Quedan cosas que **el motor todavía no sabe hacer** y que harían que el 3 suene de verdad a una sola banda:

1. **Unísono exacto.** Que el segundo seguidor copie los golpes nuevos del primero en lugar de decidir por su cuenta. Hoy `avoidClaimedAccents = false` solo deja de evitar; no obliga a coincidir.
2. **El fill de la batería en el turno.** La batería compone primero (PASS 0) y no sabe cuándo contesta el bajo. Sabiéndolo, podría dejarle hueco o cerrar con él.
3. **El eco condicionado (D6).** Con una melodía plana el eco baja (CONEXION-ESCALERA 6 ✗). El nivel solo debería pedir eco cuando la melodía tiene variedad, o el protagonismo de la voz es alto.
4. **La respuesta en tempos lentos.** Callar en el fill deja demasiado silencio (escalera 9).

Como no existen en el motor, **antes de programar va una página de oído** (receta: `reference/receta-pruebas-de-oido.md`).

## Página de oído (hecha el 2026-12-07, oída el 2026-12-08)

Paso 1 hecho en la sesión MGP-TRIO-1, sin código del motor: **https://claude.ai/artifact/7n7aatYdieuGKRYoP3ev3R** (26 casos; fuente y detalle en `research/2026-12-07-conexion-r4-pruebas/README.md`).

| Decisión | Casos | Qué se compara |
| --- | --- | --- |
| R4-1 · quién manda en el unísono | A–G | Nivel 3 de hoy frente a: el bajo copia a los acordes, los acordes copian al bajo, el bajo suma, unísono solo en el compás 4 |
| R4-2 · la batería y el turno | H–M | Fill encima de la respuesta frente a: sin fill, batería adelgazada, fill con el ritmo del bajo, fill en el compás 2, fill de un tiempo |
| R4-3 · qué es «variedad» | N–T | Arco frente a eco sobre seis melodías, de la más plana a la más variada; y eco con contorno propio |
| R4-4 · tempo lento | U–Z | Callar en el fill frente a seguir, nota fija o callar medio fill, a 66, 84, 100 y 120 BPM |

- **Las decisiones R4-1 a R4-4 siguen abiertas:** se toman con los resultados de la página.
- Dato ya medido para R4-3: el Grito (el ✗ de la escalera 6) cambia de nota el 33 % de las veces; Balada, Blues y Showtime, entre el 88 % y el 100 %. Rango y número de alturas no los separan.
- **Resultados (2026-12-08):** `research/2026-12-07-conexion-r4-pruebas/resultados-2026-12-08.md`. 23 ✓ y 3 ~, ningún ✗. En corto:
  - R4-1: las dos direcciones gustan; el unísono tiene que sentirse intencionado, no permanente. Para disco, unísono solo en el último compás (dato de estilo por guardar).
  - R4-2: la batería tiene que saber del turno y decidir; lo que más gustó es el fill con el ritmo del bajo (J) o de la voz (M).
  - R4-3: el eco gustó en todas las melodías, también en el Grito. Antes de condicionarlo, entender por qué falló en el juego (escalera 6).
  - R4-4: todo ✓, sin preferencia: los casos no separan opciones.
  - Formato: 26 casos fueron demasiados; las próximas páginas, de unos 8.

## Estado al 2026-12-08 (sesión de motor)

- **Decididas R4-1 a R4-4** (Claudio): tabla en `research/2026-12-07-conexion-r4-pruebas/README.md`, «Segunda fase». El eco condicionado (D6) **se descarta**: el ✗ de la escalera 6 era el nivel pisando el estilo de la carta (slap), no el eco.
- **Motor escrito** (MGP-BAND-CONNECTION-4): `BandConnectionTable` (filas `unison`, `turnFill`, `answerPlaysFillBelowBpm`; `UnisonAt`, `TurnFillAt`, `AnswerAt`), `AccentFollowPlanner.CopyClaimsInUnisonBars` / `HeardInUnisonBars`, `BassAnswerSettings.echoStyle` y `BassAnswerPlanner.EchoContour`, `BassTrackComposer.SlapTheEcho`, `DrumTurnFill` y `SongOrchestrator.ApplyTurnFill`. Tests al final de `BandConnectionTableTests`.
- **ALWTTT:** claves `uni`, `unidir`, `turnfill`, `slow` en el Banco y `SliceFourSegment` en las claves de caché (`|tf:`, `|un:`, `|tp:`).
- **Oído (2026-12-08):** batería `CONEXION-R4` 5 ✓, 3 ~ (`research/2026-12-07-conexion-r4-pruebas/resultados-juego-2026-12-08.md`) y gig Piso 2 → 3 PASS con el mazo `cobertura-2b`. Los tres ~ son el unísono: **queda apagado en la tabla por defecto**, como dato de estilo. Docs aplicados con OK de Claudio.
- **Falta:** confirmar la suite en Unity. Después, la rebanada 5 (el juego).
- **Límites conocidos:** el unísono mandado por el bajo es una aproximación (los acordes golpean en el carril del bajo, no leen sus notas); acordes y voz oyeron el fill original, y el fill reescrito conserva los golpes que ya contestaron; ALWTTT aún no manda tabla por género (ESTILOS-Y-GUSTOS).

## Lo que ya está (rebanadas 1–3)

- **Paquete.** `PartConfig.Connection` con mandos 0–3 y pisos `AtLeast…`. `BandConnectionTable` (Orquestación §5.7) resuelve Accent Follow de acordes y bajo, el empuje del bajo y las marcas de la batería; `PartConfig.ConnectionTable` deja el hueco para que un estilo traiga su tabla. 17 tests en `BandConnectionTableTests`.
- **ALWTTT.** `SongConfigBuilder.ConnectionLevel()` es el único punto de decisión (hoy F5 `conexion.nivel`); `|cx:N` en voz, bajo, acordes y batería; el Banco con `conn=` mueve a toda la banda (`conn=cards` para montajes a mano).
- **De oído.** `research/2026-12-02-conexion-pruebas/resultados-2026-12-02.md` (al final, la rebanada 3).

## Decisiones ya tomadas (no reabrir)

- D3 piso, D7 el nivel gobierna a quien sigue, D8 cuatro peldaños (rebanadas 1–2).
- R1–R7 de la rebanada 3: la tabla es un dato; el piso sube campo a campo; nivel 1 = un golpe nuevo por compás (A); crash en cada cambio en conexión 3; `Phrases`, `Random` y `SlapPocket` son estilo; en el Banco `conn=` manda.

## Material para cruzar con el protagonismo (de oído, 2026-12-03)

- **Candidato B del nivel 1** (umbral 0.9, tope 2): «más simple, notas más planas, pero se nota que se escuchan; A el bajo se luce más. ¿Podría ser misma conexión, diferente protagonismo?». Candidato a «nivel 1 con protagonismo bajo del bajo».
- **Candidato C** (solo en los platos, tope 1): «A para un nivel superior a C». Un peldaño suave por debajo de A.
- Recetas en `research/2026-12-02-conexion-pruebas/build_r3.py` (pruebas 7 y 8).

## Decisiones abiertas (proponer con opciones y recomendación)

- **R4-1 · Quién manda en el unísono.** ¿Copian los acordes al bajo o el bajo a los acordes? ¿Lo decide el protagonismo?
- **R4-2 · Cómo se entera la batería del turno.** ¿Un pase previo del plan de turnos (la melodía decide sus turnos antes del PASS 0), o la batería compone después en ese caso?
- **R4-3 · Qué es «variedad» para el eco.** Una medida barata de la melodía (rango, número de alturas distintas, contorno), o el protagonismo de la voz cuando exista.
- **R4-4 · Tempo lento.** ¿Umbral de BPM o duración del hueco en segundos?

## Trabajo previsto

1. ~~Página de oído A–Z con los cuatro casos, sin código del motor.~~ Hecha el 2026-12-07 y oída el 2026-12-08 (arriba).
2. Con lo que guste: el motor (unísono, turno en la batería, eco condicionado), con tests de paridad como los de la rebanada 3 (`ByCards` byte-idéntico, un piso nunca baja la carta, determinismo).
3. Las filas nuevas en `BandConnectionTable` y su clave de caché en ALWTTT.
4. Batería corta (8 como máximo) y un gig con F5.
5. Documentación: Orquestación §5.7 y los SSoT tocados.

## Después (no entra aquí)

- **Rebanada 5 · el juego:** de la mano al nivel en `ConnectionLevel()` y el texto de la mano; tras ECON-3b, con Matías (D2).
- **El estilo como dato:** ALWTTT ESTILOS-Y-GUSTOS-1 (`ALWTTT25/Docs/planning/active/ARRANQUE_ESTILOS-Y-GUSTOS-1.md`) pone un género por carta de composición: es el sitio natural para llenar `PartConfig.ConnectionTable` por estilo.
- **El protagonismo en la música** (NIVELES-1 ya existe en el juego; aún no cambia la música). R4 de la rebanada 3: el crash en cada cambio es el primer candidato a moverse a ese eje.
- **La voz:** `ALWTTT25/Docs/planning/active/ARRANQUE_voz_acento_respiro.md`.

## Límites y avisos

- Solo 4/4; solo melodías por figura; los solos no escuchan (SOLO-1).
- **Comparabilidad:** COMPOSICION-1 de ALWTTT cambia el mazo inicial y liga el tempo a la carta de batería. Las pruebas con semilla fija y el mazo `conexion1-smoke` hay que fecharlas con los commits de ALWTTT y del paquete con los que se oyeron.
- ALWTTT suele tener cambios sin confirmar de otras sesiones: mirar `git status` y confirmar solo los trozos propios. «Use Fixed Deck» de `GigDevSettings` no se commitea.
- Dos cachés en ALWTTT (stems por clave y `CompositionSession._partCache`): un ajuste nuevo que cambie la música sin tocar el modelo tiene que invalidar la segunda.
- Dos fallos de oído del playtest que **no** son de esta línea: el solo de Sibi fuera de tempo (`TryInjectBonusSoloTrack`) y Gran Final que calla el bajo (canal equivocado en el render del solo).

## Para empezar, pegar

> Modo: IMPLEMENTACIÓN. Sesión CONEXION-1, rebanada 4 (MidiGenPlay + ALWTTT). Lee `MidiGenPlay/Documentation~/planning/active/ARRANQUE_conexion_rebanada4.md`, `research/2026-12-07-conexion-r4-pruebas/README.md` y `resultados-2026-12-08.md`, Orquestación §5.7, `reference/receta-pruebas-de-oido.md` y `ALWTTT25/Docs/reference/Herramientas_de_prueba.md`. Primero dime si la suite sigue en verde y qué hay sin commit en los dos repos. Antes de programar: (1) averigua por qué el eco con el Grito fue ✗ en el juego (escalera 6) si en la página fue ✓, y dime si el eco condicionado sigue haciendo falta; (2) proponme R4-1 a R4-4 con opciones y recomendación, a partir de mis resultados: unísono como gesto puntual y con dirección según estilo o protagonismo (en disco, solo el último compás), la batería sabe del turno y decide (fill con el ritmo del bajo o de la voz), tempo lento por la opción más barata. Con mi OK, el motor con tests de paridad (`ByCards` byte-idéntico, un piso nunca baja la carta, determinismo), las filas nuevas de `BandConnectionTable` y su clave de caché en ALWTTT. De oído: una batería corta en el Banco (8 pruebas como máximo, recetas A y B completas) y un gig con F5. Docs con mi OK. Commits por repo, sin push.
