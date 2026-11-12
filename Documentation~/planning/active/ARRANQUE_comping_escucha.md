# Arranque: el comping de acordes escucha los acentos

Prompt de arranque de la sesión 2b de la cola `Sesiones_MidiGenPlay.md`. Lo escribí el 2026-11-12, al cerrar la 2a (el bajo, MGP-BASS-ACCENT-1). Es planificación, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_comping_escucha.md`. Objetivo: que la pista de acordes (Backing, `ChordTrackComposer`) siga los acentos que publica la batería, igual que ya lo hace el bajo, y añadir los acordes al Taller de bajo (o crear un «Taller de banda»). Un batch, solo el comping; la melodía va en la 2c. Empieza leyendo lo que existe y preséntame las decisiones en formato D antes de construir.

## Antes de empezar: ¿toca esta semana?

Regla de Claudio: las sesiones de MidiGenPlay van **cuando esa semana ya se cumplieron las de ALWTTT** del plan DEMO-1211. Una vez cumplidas, MidiGenPlay no tiene límite. Comprobarlo en `ALWTTT25/Docs/planning/active/DEMO-1211_Plan_de_Sesiones.md`.

## Lo que dejó la 2a (comprobado el 2026-11-12; releer antes de afirmar)

- **`BassAccentFollow`** (`Runtime/CoreScripts/Composition/BassAccentFollow.cs`) es un planificador puro, sin azar. Recibe «átomos» (los golpes ya planificados por `ChordArticulator.PlanHits`) y acentos, y devuelve refuerzo (+boost en el acento, −cut fuera, con suelo de 50) y ataques (vuelve a tocar notas largas o el pulso en los acentos fuertes de dentro, con tope por compás compartido entre eventos, separación mínima de 0,25 pulsos y 90 % de duración para que se oiga el reataque). **Es genérico: lo puede usar el comping.** Su nombre dice «Bass»: decidir si se renombra o se envuelve.
- **El bajo lo conecta** en `BassTrackComposer.ExpandForAccents`: expande los segmentos con `PlanHits`, planifica y emite golpes Block de uno en uno con jitter apagado. Para el comping hay que resolver cómo se expande un acorde (voicings, Bossa/BassUpperSplit con `NoteIndex = -2`, Chugging). `ResolveHitNotes` del bajo ya replica la selección de `Emit`.
- **Carta:** `BasslineCardConfigSO` lleva `accentFollow`, `accentThreshold`, `accentMaxAttacksPerBar`, `accentVelocityBoost` (16), `accentOffVelocityCut` (8) y `accentFillMode` (Gap/Follow). La de Backing es `BackingCardConfigSO`: ¿los mismos campos, o un bloque compartido?
- **Acentos de fill:** `AccentPoint.isFill`, marcado por `AccentDeriver.MarkFills` en `RhythmTrackComposer`.
- **Orden (D0 de la 2a):** el orquestador compone Rhythm en una pasada propia (1a) antes que el resto (1b). **El Backing sigue en la pasada 0, antes que la batería**, porque publica la armonía compartida. Así que el comping **no puede leer los acentos** sin cambiar el orden. Esta es la decisión central de la sesión. Opciones a estudiar: separar en el Backing «publicar la armonía» (pasada 0) de «componer el ritmo del comping» (después de Rhythm); o leer los onsets del patrón de batería resuelto sin componerlo. Encaja con la sesión 3 («el orden de entrada manda»).
- **Hash en ALWTTT:** `SongConfigBuilder.ListenSegment` mete el hash de la batería en el del bajo cuando este escucha. Si el comping escucha, hay que extenderlo a Backing.
- **Taller de bajo:** `ALWTTT25/Docs/reference/taller-bajo/` (artefacto https://claude.ai/artifact/4jqLinQEZaRZLQ8PByhopd), con paridad `paridad/` (608 casos, todo igual). Su motor `BASS` porta Block y el pulso. Para los acordes falta portar los voicings (`ChordVoicer`) o tocar triadas simples, y decirlo.

## Decisiones que la sesión debe presentar (formato D)

1. **El orden con el Backing:** cómo lee el comping los acentos si la armonía se compone antes que la batería.
2. **Qué hace el comping con un acento:** reataque del acorde (stabs), refuerzo, o los dos como en el bajo; y qué figuras pueden atacar (¿Block y PerBeat sí, Bossa no?).
3. **Dónde vive:** los mismos campos en `BackingCardConfigSO`, o un bloque compartido con el bajo (`AccentFollowSettings` serializable).
4. **Bajo y acordes a la vez:** si los dos atacan en los mismos acentos, ¿se duplica el golpe? Idea de Claudio relacionada: «el bajo y los acordes se reparten el acorde» (`ALWTTT25/Docs/reference/ideas/2026-11-12_bajo_y_piano_reparten_el_acorde.md`).
5. **Taller:** ampliar el Taller de bajo a «Taller de banda» (batería + bajo + acordes con A/B por pista) o crear un taller aparte.

## Pendiente de la 2a, a comprobar al empezar

- La **suite EditMode** con los tests nuevos (`BassAccentFollowTests`, 14) y el de pocket invertido (`PocketOn_BasslineBeforeRhythmInTrackList_StillEngages`). Fuera de Unity compila, pero no se ha ejecutado.
- **Oír en el juego** una carta de bajo con `accentFollow = Attacks` sobre un groove con acentos claros. ALWTTT no tiene todavía ninguna carta con el campo encendido.
- Las **actualizaciones de los SSoT** propuestas al cerrar la 2a, si Claudio las aprobó.

## Restricciones

- Reglas del paquete: `project_instructions.md` (formato D, SSoTs, sin escrituras silenciosas, determinismo). Claude Code no ejecuta Unity: la suite la corre Claudio. Para compilar fuera de Unity: copiar los csproj de ALWTTT al scratchpad, poner rutas absolutas y añadir los archivos nuevos a mano (ver la 2a).
- Las dudas musicales van a Music Lab (subagente).
- Al cerrar: archivar este arranque, marcar la sesión en `Sesiones_MidiGenPlay.md` y dejar listo el arranque de la siguiente.
