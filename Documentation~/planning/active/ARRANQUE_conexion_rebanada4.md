# ARRANQUE · CONEXION-1, rebanada 4: lo que el motor aún no sabe hacer

Planificación, no autoridad. Escrito el 2026-12-03 al cerrar la rebanada 3. Sesión entre proyectos (MidiGenPlay + ALWTTT), con el peso en el paquete.

## El objetivo

Con la rebanada 3, el nivel de conexión ya mueve a toda la banda: voz, bajo, acordes y batería, y la escalera se oye (6 de 6 ✓ en el Banco, PASS en un gig). El peldaño 3 («como uno») ya suena a conversación. Quedan cosas que **el motor todavía no sabe hacer** y que harían que el 3 suene de verdad a una sola banda:

1. **Unísono exacto.** Que el segundo seguidor copie los golpes nuevos del primero en lugar de decidir por su cuenta. Hoy `avoidClaimedAccents = false` solo deja de evitar; no obliga a coincidir.
2. **El fill de la batería en el turno.** La batería compone primero (PASS 0) y no sabe cuándo contesta el bajo. Sabiéndolo, podría dejarle hueco o cerrar con él.
3. **El eco condicionado (D6).** Con una melodía plana el eco baja (CONEXION-ESCALERA 6 ✗). El nivel solo debería pedir eco cuando la melodía tiene variedad, o el protagonismo de la voz es alto.
4. **La respuesta en tempos lentos.** Callar en el fill deja demasiado silencio (escalera 9).

Como no existen en el motor, **antes de programar va una página de oído** (receta: `reference/receta-pruebas-de-oido.md`).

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

1. Página de oído A–Z con los cuatro casos, sin código del motor (MIDI o renders del Banco con recetas a mano).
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

> Sesión CONEXION-1, rebanada 4 (MidiGenPlay + ALWTTT). Lee `MidiGenPlay/Documentation~/planning/active/ARRANQUE_conexion_rebanada4.md`, Orquestación §5.7, el final de `research/2026-12-02-conexion-pruebas/resultados-2026-12-02.md` y `reference/receta-pruebas-de-oido.md`, y `ALWTTT25/Docs/reference/Herramientas_de_prueba.md`. Primero dime si la suite sigue en verde tras el cierre del 3-dic. Después proponme R4-1 a R4-4 con opciones y recomendación, y con mi OK monta la página de oído de los cuatro casos antes de tocar el motor.
