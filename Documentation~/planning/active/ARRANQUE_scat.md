# Arranque · SCAT-1: que el scat suene a scat

Escrito el 2026-12-20 al cerrar BAJO-NIVELES-1. Planning, no autoridad. Tamaño: media. Frase: **«continuemos»** desde MidiGenPlay.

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
