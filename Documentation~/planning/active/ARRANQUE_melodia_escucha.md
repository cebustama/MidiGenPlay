# Arranque — V7 (sesión 2c): la melodía escucha a la banda

Prompt de arranque de la fila **V7** de `Sesiones_MidiGenPlay.md` (sesión 2c de «La línea»). Escrito el 2026-11-20 al cerrar V4. Es planificación, no autoridad: manda el SSoT y el código.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_melodia_escucha.md`. Modo IMPLEMENTATION. Objetivo: que la melodía (Melody, `MelodyTrackComposer`, sobre todo el modo figura) escuche a la banda como ya lo hacen el bajo y los acordes: los acentos de la batería y lo que ya tomaron bajo y acordes. Un batch, solo la melodía. Antes de escribir código: `/buscar-referencias --all` (melodía que responde a la batería, pregunta y respuesta, la voz que entra en los huecos), las decisiones en formato D y **una página de pruebas de oído por casos** antes de programar (receta en `Documentation~/reference/receta-pruebas-de-oido.md`). Al final, pruebas en el juego con la batería de pruebas del Card Bench (un JSON generado por script, como `research/2026-11-28-wh1d-pruebas/build_juego.py`). Antes de diseñar cualquier prueba, lee `D:\Projects\ALWTTT25\Docseference\Herramientas_de_prueba.md`.

## Antes de empezar: ¿toca?

- **La regla:** una sesión de MidiGenPlay solo si esa semana ya se cumplieron las de ALWTTT (`ALWTTT25/Docs/planning/active/DEMO-1211_Plan_de_Sesiones.md`).
- **La demo:** congelación el vie 27-nov. Lo de aquí entra al juego solo por **MUSICA-1** de ALWTTT, carta a carta y con oído.
- **Después de esta sesión:** la **ronda 2 de pruebas con toda la banda** (niveles de coordinación; `IDEA_niveles_de_coordinacion.md`). Decisión de Claudio del 2026-11-20: primero la melodía, luego la ronda 2.

## Novedades desde que se escribió (2026-11-30)

- **WH-1a, WH-1b y WH-1d cerradas.** Hay un plan de ritmo armónico compartido (`HarmonicRhythmPlanner`, Backing SSoT §8.9): los acordes empujan el cambio una corchea, el bajo lo sigue y la batería lo marca (Rhythm SSoT §3quater). El plan del part está en `GenContext.harmonicRhythmPlan` **antes de PASS 0** (prepass de WH-1d): la melodía puede leerlo (dónde cae cada cambio, `leadAt`, `barInPhrase`). Proponerlo como opción en las decisiones.
- **El Card Bench** tiene recetas con `drums` y la **batería de pruebas en JSON** (primer uso real en WH-1d, funcionó): las pruebas en el juego se cargan desde un JSON generado por script.
- Releer la regla de la cola y el plan de ALWTTT antes de empezar: la demo cambió de fechas (prueba cerrada el 11-dic).

## Qué es, en una frase

La melodía deja de ir por su cuenta: se apoya en los acentos fuertes, respira donde la batería hace un fill, y no se amontona encima de los golpes que ya marcaron bajo y acordes (o, a propósito, los dobla).

## Lo que hay (comprobado el 2026-11-20; releer antes de afirmar)

- **V4 cerrada** (MGP-COMP-ACCENT-1 / -2): `AccentFollowSettings` (bloque compartido de bajo y acordes), `AccentFollowPlanner` (puro, sin azar), modos Off / Reinforce / Attacks / AttacksAndGaps / Random, stab, carriles, golpes de entrada y cierre del fill, **claims** (cada seguidor publica los instantes de sus golpes nuevos con su rol: `TrackRole.Backing`, `TrackRole.Bassline`; se leen con `AccentFollowPlanner.ClaimedBeats`). Contrato: SSoT Backing §8.8, Bass §3.8, Orquestación §5.7.
- **Orden de pasadas** (`SongOrchestrator`): PASS 0 Rhythm → PASS 0b Backing → PASS 1b el resto **en el orden de la lista** (bajo y melodía) → PASS 2 Harmony. La melodía puede ir antes o después del bajo según la lista: si debe leer los claims del bajo, es una decisión de orden (como D1 de V4).
- **La melodía hoy:** `MelodyTrackComposer` (~1.560 líneas). Dos caminos: procedural (arquetipos de frase) y **figura** (`MelodyCardConfigSO.melodyMode = Figure`, `MelodyFigurePlanner.Plan`, port del Taller de melodías con paridad JS = C# en 5.088 casos; solo 4/4). No lee acentos ni onsets todavía.
- **Harmony** (la segunda voz) lee la melodía por la caché de notas guía (§5.9): lo que cambie en la melodía cambia a Harmony.
- **Banco de cartas de ALWTTT:** columnas A/B, recetas («📥 Pegar receta», líneas `bench` / `chords` / `bass`), filas por carta (Accent Follow, Chord Expression, Arpeggio Rate, progresión, Accent Follow Settings plegables), línea «escucha» con 📋. **Falta una línea `melody`** en la receta y las filas bajo las cartas de melodía.
- **Taller de melodías** (ALWTTT `Docs/reference/taller-melodia/`): la fuente JS del modo figura. Si la escucha va en el planificador de figuras, hay que llevarla a los dos lados con paridad.
- **TEST Melody / TEST Melody Figure** en `ALWTTT25/Assets/Dev/TestCards/`.

## Lo aprendido en V4 (aplicarlo)

- **Página de oído por casos antes de programar** (A–Z apagado/encendido): ahorró código y salieron las mejores ideas (claims, carriles, cierre del fill).
- **Recetas pegables** en la checklist del juego: evitan errores de configuración (el Threshold 0.75 de TEST Bass escondió el efecto en la prueba 7).
- **Nombres del inspector** (inglés) en todas partes; explicaciones en español.
- Un fallo viejo puede aparecer al probar (MGP-BASS-TILE-1): la progresión corta.

## Decisiones a presentar (formato D, antes del código)

1. **D1 · Dónde escucha la melodía.** A: en el planificador de figuras (taller + C#, con paridad). B: post-proceso sobre las notas ya planificadas (como `AccentFollowPlanner`), sirve para los dos caminos. C: solo el modo figura, el procedural después.
2. **D2 · Qué hace con un acento.** Opciones a oír: reforzar la nota que cae en el acento; mover (cuantizar) el ataque cercano al acento; nota larga en el acento fuerte; silencio en los fills (respirar); responder justo después del acento (pregunta y respuesta).
3. **D3 · Relación con bajo y acordes.** Leer sus claims para no amontonarse (dejar huecos), o doblarlos a propósito (el unísono de la prueba 7c). Implica el orden melodía/bajo en la pasada 1b.
4. **D4 · Superficie.** ¿El mismo bloque `AccentFollowSettings` en `MelodyCardConfigSO` (modos con otro significado) o un bloque propio? Debe encajar con los futuros **niveles de coordinación** (un dato que resuelve las perillas).
5. **D5 · Harmony.** Si la segunda voz hereda los cambios por la caché de notas guía o se excluye.

## Definición de hecho

- Opt-in; **apagado = byte-idéntico** (test). Determinista.
- Página de oído A–Z aprobada por Claudio; checklist del juego con recetas (`melody` en «📥 Pegar receta»).
- Si toca el planificador de figuras: paridad JS = C#.
- Suite en verde (Claudio); SSoT Melody al día con su OK.

## Archivos mínimos

- `Runtime/CoreScripts/Composition/Composers/MelodyTrackComposer.cs`, `MelodyFigurePlanner.cs`, `Data/MelodyCardConfigSO.cs`
- `Runtime/CoreScripts/Composition/AccentFollowPlanner.cs`, `Data/AccentFollowSettings.cs`
- `Documentation~/runtime/SSoT_Composer_Melody_Track.md`, `SSoT_Runtime_Generation_Orchestration.md` §5.7 y §5.9
- ALWTTT: `Assets/Scripts/Music/Editor/CardBench/CardBenchWindow.cs`, `Assets/Scripts/Music/SongConfigBuilder.cs` (`ListenSegment`), `Docs/reference/taller-melodia/`
- `Documentation~/research/v4-comping-pruebas/` (formato de página y checklist a copiar)
