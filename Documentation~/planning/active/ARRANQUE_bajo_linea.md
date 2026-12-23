# Arranque · BAJO-LINEA-1: el bajo canta la línea

Escrito el 2026-12-23 al cerrar SCAT-1. Planning, no autoridad. Tamaño: media. Frase: **«continuemos»** desde MidiGenPlay.

**Estado (2026-12-23):** pasos 1–3 hechos. Página de oído, sin contestar: https://claude.ai/artifact/Rj3wMjbBt7oie2Scf5yX3m (prototipo y decisiones en `research/2026-12-23-bajo-linea-pruebas/`). `LinePlanner` no sirve de base. Siguiente: con sus notas, el paso 4.

## De dónde viene

Claudio, 2026-12-22, con el wrapped del suspiro plagal (https://claude.ai/artifact/EFqKtXj4uG1V6wrmXu4JK1): «Me encantó la versión del bajo con línea, y creo que
habría que integrarlo». Aceptado ese día. Notas en `research/2026-12-capturas.md` (21-dic). Falta un caso real de la línea 6–♭6–5 en el bajo.

## Qué es

Modo nuevo «Línea»: en cada acorde, el bajo toca la nota del acorde más cercana a la anterior, bajando si puede (6–♭6–5 en IV–iv–I).

## Pasos

1. Leer `BassTrackComposer.cs` y ver si `LinePlanner` (WH-1a) sirve de base. **Ojo:** `InScaleWalkTones` (BAJO-NIVELES-1) evita la ♭6 en los
   acordes que añade el nivel (`levelAdded`); la línea la busca en los escritos, así que no debe pasar por ahí.
2. Decisiones D: si el primer acorde y el último van en fundamental, qué hace en un acorde largo y qué pasa cuando el nivel añade acordes.
3. **Página de oído** A–Z antes de programar (memoria «pruebas de oído por casos»).
4. Código apagado de fábrica y byte-idéntico apagado, con pruebas. Clave en la receta `bass` del Card Bench.
5. Batería A/B corta (borradores de ALWTTT) y prueba de gig en archivo. Primera carta: Ballad Hold.

## Hecho cuando

La línea suena en Ballad Hold en un gig y le gusta a Claudio, la suite está en verde y lo apagado no cambia.
