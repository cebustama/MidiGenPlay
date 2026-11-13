# Arranque: banco de combinaciones (P1)

Prompt de arranque de la sesión P1 de la tanda extra de `Sesiones_MidiGenPlay.md`. Lo escribí el 2026-11-13, al cerrar las pruebas repetibles (MGP-REPRO-1). Es planificación, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_banco_combinaciones.md`. Objetivo: oír combinaciones de cartas sin jugar un gig. En una ventana de editor, una carta por rol (o un mazo JSON de DEV-HAND-1) y una semilla fija; cambio una carta y vuelvo a oír, comparo A/B y exporto a `.mid`. Preséntame las decisiones en formato D antes de construir.

## Antes de empezar

- **Regla de Claudio:** MidiGenPlay va cuando esa semana ya se cumplieron las sesiones de ALWTTT del plan DEMO-1211. Una vez cumplidas, no hay límite.
- **Commits** solo con pathspec. En ALWTTT puede haber otra sesión trabajando a la vez: mira `git status` antes de tocar un archivo.
- **Dudas musicales**, a Music Lab (subagente).

## Lo que hay (comprobado el 2026-11-13; releer antes de afirmar)

- **`Editor/CompositionSmokeWindow.cs`** (685 líneas) ya arma una parte multipista sin ALWTTT:
  - tiene semilla (`Override seed`), BPM fijo y un `TrackStyleBundleSO` por pista, validado por rol (`RhythmCardConfigSO`, `BackingCardConfigSO`, `MelodyCardConfigSO`, `BasslineCardConfigSO`, ≈ 467);
  - llama a `SongOrchestrator.GenerateSinglePart(…, bpmOverride, null, seedOverride)`;
  - guarda y carga su configuración (`setup`, ≈ 522 y 573).
  - Falta: elegir **cartas** (no bundles sueltos), A/B entre dos configuraciones y exportar a `.mid`. Compruébalo.
- **Las cartas viven en ALWTTT** (`CardDefinition` con payload y bundles), no en el paquete. Una ventana del paquete no puede leer cartas sin depender de ALWTTT. Esta es la primera decisión.
- **Pruebas repetibles (MGP-REPRO-1):** con semilla, ALWTTT ya decide el BPM, la raíz, los instrumentos y el kit sin azar suelto. El paquete ya era determinista con semilla. El banco puede apoyarse en eso.
- **Mazo fijo (DEV-HAND-1):** el formato es `{ "name": "…", "cards": ["id", …] }`, en `GigDevSettingsSO`.

## Decisiones que hay que presentar

1. **Dónde vive el banco:**
   - **A:** en ALWTTT, como ventana de editor que lee cartas reales y usa la ruta de render del juego (`MidiMusicManager`). Es más fiel al juego.
   - **B:** en el paquete, ampliando `CompositionSmokeWindow` con bundles. ALWTTT solo aporta un botón «abrir con estas cartas». Es más limpio, pero no ve los efectos de carta (tempo, tonalidad, instrumento).
2. **Qué se compara:** dos columnas A/B con una carta distinta, o una matriz (una pista fija y las demás variando).
3. **Cómo se escucha:** reproducir en el editor (¿hay sintetizador fuera de Play?) o exportar `.mid` y abrirlo fuera. Hay que comprobar qué permite MPTK en el editor.
4. **Instrumentos:** los del músico (como en el juego) o elegibles a mano.

## Para probarlo

Una combinación de 4 cartas con la semilla fija tiene que sonar igual que en el gig con la misma semilla y el mismo orden. Después, cambia una sola carta y oye la diferencia en A/B.

## Después

- V2: melodías por figura (`ARRANQUE_melodias_por_figura.md`, ya escrito).
- Luego V3, V4 e I1 (orden de la tanda extra).

## Al cerrar

- Archivar este arranque.
- Marcar la fila en `Sesiones_MidiGenPlay.md`.
- Poner al día el SSoT que toque, el changelog y `CURRENT_STATE.md`, con el OK de Claudio.
- Dejar listo el arranque siguiente.
- Actualizar los frentes: `proyectos.md`, `foco.md` y la página de estado.
