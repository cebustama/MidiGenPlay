# Arranque — V4 (sesión 2b): el comping de acordes escucha los acentos

Prompt de arranque de la fila **V4** de `Sesiones_MidiGenPlay.md` (sesión 2b de «La línea»). Escrito el 2026-11-12 al cerrar la 2a; **revisado el 2026-11-17** al cerrar PATRON-BPM-1. Es planificación, no autoridad: manda el SSoT y el código.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_comping_escucha.md`. Modo IMPLEMENTATION. Objetivo: que la pista de acordes (Backing, `ChordTrackComposer`) siga los acentos que publica la batería, como ya hace el bajo. Un batch, solo el comping; la melodía es la 2c. Antes de escribir código: `/buscar-referencias --all` (comping que cierra con la batería, stabs, hits de banda) y las decisiones en formato D.

## Antes de empezar: ¿toca?

- **La regla:** una sesión de MidiGenPlay solo si esa semana ya se cumplieron las de ALWTTT (`ALWTTT25/Docs/planning/active/DEMO-1211_Plan_de_Sesiones.md`). Una vez cumplidas, sin límite.
- **La demo:** congelación el vie 27-nov. Lo que salga de aquí entra al juego solo por **MUSICA-1** de ALWTTT, carta a carta y con oído; si no se oye bien, se queda apagado. Si la sesión cae después del 27, ya no hay prisa: va al bloque B de `POST-DEMO_Plan_de_Sesiones.md`.

## Qué es, en una frase

Cuando la batería marca un golpe fuerte (bombo y caja acentuados, el remate de un fill), el acorde lo marca con ella: más fuerte, o volviendo a atacar. Una banda que «cierra» junta, no cuatro pistas superpuestas.

## Lo que hay (comprobado el 2026-11-17; releer antes de afirmar)

- **Acentos publicados.** `RhythmTrackComposer` deriva acentos de lo que suena (`AccentDeriver.FromOnsets`), marca los del fill (`AccentDeriver.MarkFills`, `AccentPoint.isFill`) y los publica con `ctx.SetAccentsForPartMusician(part, TrackRole.Rhythm, …)`. Se leen con `ctx.GetAccentsForPart(part, TrackRole.Rhythm)` (`MidiGenerator.cs`).
- **El bajo ya escucha.** `BasslineCardConfigSO.accentFollow` (`AccentFollowMode`: `Off`, `Reinforce`, `Attacks`, `Phrases`), con `accentThreshold`, `accentMaxAttacksPerBar`, `accentVelocityBoost` (16), `accentOffVelocityCut` (8) y `accentFillMode` (Gap/Follow). `BassTrackComposer` lo conecta en `ExpandForAccents` (líneas ~420–440) y, en `Phrases`, con `BassPhrasePlanner`.
- **`BassAccentFollow`** (`Runtime/CoreScripts/Composition/BassAccentFollow.cs`) es un planificador puro, sin azar. Recibe «átomos» (golpes ya planificados por `ChordArticulator.PlanHits`) y acentos, y devuelve refuerzo (+boost en el acento, −cut fuera, suelo 50) y ataques (tope por compás, separación mínima 0,25 pulsos, 90 % de duración para que se oiga el reataque). **Es genérico**, pero su nombre dice «Bass»: renombrar, envolver o dejar.
- **Las figuras de acorde** (`ChordExpressionType`): Block, PerBeat, Offbeat y las demás (Bossa, BassUpperSplit con `NoteIndex = -2`, Chugging…). Cada una expande distinto: decidir cuáles pueden atacar.
- **El orden de pasadas** (`SongOrchestrator.cs`, `RunPass` ~335–343 y `GeneratePass` ~648–657): **0 = Backing** (publica la armonía compartida), **1a = Rhythm**, **1b = el resto**. El comping se compone **antes** que la batería: hoy no puede leer sus acentos. Es la decisión central (D1).
- **Hash de escucha en ALWTTT.** `SongConfigBuilder.ListenSegment` (`SongConfigBuilder.cs` ~474) mete el hash de la batería en el del bajo cuando este escucha, para que la caché no sirva una pista vieja. Si el comping escucha, hay que extenderlo a Backing.

## Lo nuevo desde el 12-nov (afecta a esta sesión)

- **Banco de cartas de ALWTTT** (*ALWTTT ▸ Banco de cartas*): renderiza la parte A con la cadena del gig, sin Play, con columnas A/B, semilla y BPM forzados, la línea ↳ (de dónde sale cada pista), la tabla de golpes de la batería y, desde PATRON-BPM-1, **forzar un patrón de batería** bajo cada carta de ritmo. Es el banco de pruebas de V4: misma semilla, mismo patrón, comping con y sin escucha, en A/B.
- **PATRON-BPM-1:** el patrón de batería (y por tanto los acentos) puede cambiar con el BPM si la paleta tiene rangos. Para comparar, forzar el patrón.
- **BATERÍA-SOLO-1:** en el loop final de un Finisher de C2, la pista de ritmo se re-renderiza como solo (`TrackParameters.DrumSolo`). **Sin comprobar:** si ese render vuelve a publicar acentos y si el comping de ese loop debería seguirlos (un solo no es un groove). Mirarlo en la sesión.
- **Los pendientes de la 2a ya están hechos:** suite en verde y frases del bajo en el juego (2a bis, `Phrases`).
- **Idea relacionada de Claudio:** el bajo y los acordes se reparten el acorde (`ALWTTT25/Docs/reference/ideas/2026-11-12_bajo_y_piano_reparten_el_acorde.md`). Esa idea no entra aquí, pero D5 no debe cerrarle la puerta.

## Decisiones a presentar (formato D, antes del código)

1. **D1 · El orden con el Backing.** Cómo lee el comping los acentos si la armonía va antes que la batería. Opciones a estudiar:
   - **A.** Partir el Backing: la armonía se sigue publicando en la pasada 0 y el ritmo del comping se compone o se retoca después de Rhythm (pasada 1b o 1c).
   - **B.** El comping lee los golpes del patrón de batería ya resuelto sin componerlo. Así se duplica la resolución del patrón, y hay que garantizar que coincide (sorteo, filtro de tempo, normalización, fills).
   - **C.** Post-proceso: componer el comping como hoy y aplicar refuerzo y ataques sobre sus notas después de Rhythm.

   Pesa la sesión 3 («el orden de entrada manda»): la opción elegida no debe impedirla.
2. **D2 · Qué hace el acorde en un acento:** solo refuerzo; refuerzo y reataque (stab), como `Attacks`; y qué figuras pueden atacar (¿Block y PerBeat sí, Bossa y BassUpperSplit no?).
3. **D3 · Dónde viven los ajustes:** los mismos campos en `BackingCardConfigSO`, o un bloque común serializable (`AccentFollowSettings`) compartido con el bajo. Si se comparte, el bajo debe quedar byte-idéntico.
4. **D4 · Los fills:** hueco, seguir o ignorar (`accentFillMode`), y si el comping sigue al solo de batería de C2.
5. **D5 · Bajo y acordes a la vez:** si los dos atacan en los mismos acentos, ¿se suman, uno cede o se reparten (tope común)?
6. **D6 · Taller:** acordes en el Taller de bajo, que pasaría a ser un «Taller de banda» con batería, bajo y acordes en A/B por pista (falta portar los voicings de `ChordVoicer` o usar triadas simples y decirlo), o sin taller en esta sesión y oírlo solo en el Banco de cartas.

## Restricciones

- **Opt-in y byte-idéntico apagado** (test), como los fills, los acentos y las frases del bajo. Determinista: misma semilla, misma salida. Si se toca el orden de pasadas, test de que con todo apagado las pistas salen iguales que antes.
- Reglas del paquete: `Documentation~/project_instructions.md` (formato D, SSoT, sin escrituras silenciosas). **No editar el paquete desde ALWTTT; nunca escribir `.meta`.**
- Claude Code no ejecuta Unity: **la suite y los smokes los corre Claudio.** Commits locales; push solo con su OK.
- Las dudas musicales (qué figuras atacan, cuánto refuerzo) van a Music Lab.

## DoD

- Apagado = byte-idéntico (test). Encendido: el comping refuerza o ataca en los acentos fuertes, con tope, y los tests del planificador lo cubren.
- El hash de escucha de ALWTTT incluye la batería cuando el comping escucha.
- Claudio lo oye en el Banco de cartas: una carta de acordes con la escucha encendida sobre un groove de acentos claros (patrón forzado), en A/B contra apagado.
- SSoT del comping (`runtime/SSoT_Composer_Backing_Track.md`) y de orquestación al día; `changelog-ssot.md`.
- Fila V4 marcada en `Sesiones_MidiGenPlay.md`, este arranque archivado y el siguiente escrito (2c, la melodía escucha; o el que decida Claudio). `proyectos.md`, `foco.md` y la página de frentes al día.

## Archivos para empezar (mínimo)

- `Runtime/CoreScripts/Composition/BassAccentFollow.cs`, `AccentDeriver.cs`
- `Runtime/CoreScripts/Composition/Composers/ChordTrackComposer.cs`, `BassTrackComposer.cs` (`ExpandForAccents`)
- `Runtime/CoreScripts/Composition/SongOrchestrator.cs` (pasadas)
- `Runtime/CoreScripts/Composition/Data/BackingCardConfigSO.cs`, `BasslineCardConfigSO.cs`, `ChordExpressionType.cs`
- `Documentation~/runtime/SSoT_Composer_Rhythm_Track.md` §3ter (acentos), `SSoT_Composer_Bass_Track.md` §3.8, `SSoT_Composer_Backing_Track.md`, `SSoT_Runtime_Generation_Orchestration.md` §5.7
- ALWTTT: `Assets/Scripts/Music/SongConfigBuilder.cs` (`ListenSegment`), `Assets/Scripts/Music/Editor/CardBench/CardBenchWindow.cs`
