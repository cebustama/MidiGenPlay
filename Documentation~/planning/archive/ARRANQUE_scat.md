# Arranque · SCAT-1: que el scat suene a scat

Escrito el 2026-12-20 al cerrar BAJO-NIVELES-1. Planning, no autoridad. Tamaño: media. Frase: **«continuemos»** desde MidiGenPlay.

## CERRADA el 2026-12-23: suite en verde, batería 6 ✓, gig PASS, encendida en Scat Cat

Ziggy sigue callándose en los rellenos (caso 5: «dejando espacio al fill»). Lo de abajo es el estado de esa mañana.

## Estado previo

Página de oído: 10 ✓ (`research/2026-12-23-scat-pruebas/resultados-2026-12-23.md`). Las carreras están en el motor (`Settings.runs`,
MGP-MEL-RUNS-1) y las sílabas por ritmo y las consonantes marcadas, en ALWTTT (`SSoT_Singer_Voice` §5.1). Compila; paridad con lo que oyó.

**Al retomar, cuando Claudio haya probado:**

1. Suite de EditMode en verde (nuevo: `MelodyRunsTests`).
2. Notas de la batería `ALW/Docs/planning/active/scat/scat-1.json` (6 casos). El 5 decide si Ziggy sigue callándose en los rellenos,
   que pueden cortar una carrera: si es ✗, `breatheInFills` se apaga en la carta desde `SCAT1_ContenidoTool`.
3. Gig con `scat-gig.prueba.json`, tras el menú *SCAT-1 ▸ 2. Encender*. Con PASS: actualizar los «Not verified», wrapped y cerrar.

Sin decidir: si otra carta de jazz de Ziggy (blues, balada) lleva carreras. Si Ziggy pasa a cantar con Garganta en el gig, las
consonantes marcadas no le afectan; las carreras y las sílabas, sí.

Después: **BAJO-LINEA-1** (su arranque está por escribir).

## De dónde viene

Claudio, 2026-12-20, con Scat Cat (`zig_swing`) en un gig: «habría que hacer más notas o “runs” subiendo y bajando, y pronunciar
sílabas para que suene más scat». Fila SCAT-1 en `Sesiones_MidiGenPlay.md`; va junto con FIG-VAR (figuras de solo corcheas y una que baje).

## Dos mitades

1. **Aquí, las notas:** carreras de corcheas y tresillos que suben y bajan. Hoy `MelodyFigurePlanner` tiene las figuras Staircase, ZigZag,
   Leaps, Wave, Pedal, Sequence, Walk y Riff, y dos modos de ritmo (Cells, RiseUp). Cada figura nueva se escribe también en `motor-canto.js`
   con paridad (ver `research/2026-11-30-v7-pruebas/`).
2. **En ALWTTT, las sílabas:** ya existen los bancos `Voice Profiles/Bancos/Silabas_Scat.asset` y `Silabas_Scat_frases.asset`. Lo primero
   es comprobar qué hacen hoy y por qué en el gig no se oyen como sílabas (`SSoT_Editor_Authoring_Tools` §28, VOZ-BANCO-1).

## Pasos

1. Leer `MelodyFigurePlanner.cs`, la carta `zig_swing` y los dos bancos de sílabas. Sin código.
2. Decisiones D (qué carreras y con qué ritmo; si van solo en las cartas de scat) y **página de oído** A–Z de unos 8 casos, con la voz real
   de Ziggy (memoria «pruebas de oído por casos»).
3. Código opt-in, idéntico byte a byte apagado; después, batería corta en el Banco y una prueba de gig en archivo (`*.prueba.json`).

## Hecho cuando

Scat Cat canta carreras que suben y bajan y se le oyen sílabas de scat en un gig, la suite está en verde y lo apagado no cambia.
