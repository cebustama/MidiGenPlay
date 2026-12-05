# Armonía no funcional y fusión: contraste con MidiGenPlay y Music Lab (2026-12-05)

Research, no autoridad. Sale de la captura de dos videos de 8-bit Music Theory: «Nonfunctional Harmony in Chrono Trigger» (2017, https://youtu.be/h3T0q0gXapQ) y «The Musical Fusion of the Castlevania Series» (https://youtu.be/5zGqN1ZOEJQ). Wrapped «Bosques y castillos»: https://claude.ai/artifact/Sq1MdM8DgYmXFRwenGA4BM. Entrada de la captura: `Music Lab/Composición/2026-12-capturas.md`.

Claudio pidió contrastar el primer resumen del agente (hecho solo con búsquedas en los docs) con dos consultas que solo leen: MidiGenPlay contra el código y Music Lab contra la teoría. Este documento las junta.

- **Cola:** filas `PARSER-M7-1` y `CONTRASTE-1` en `planning/active/Sesiones_MidiGenPlay.md`.
- **ALWTTT:** el mismo contraste, visto desde la música que suena, en `ALWTTT25/Docs/reference/musica-wrapped/informe.md` §12.
- **Fotogramas:** referencias visuales, i 3248–3268 (`Music theory`), lote `referencias-visuales/lotes/2026-12-05.md`.

## 1. Qué hay en el motor (verificado en el código)

| # | Afirmación inicial | Veredicto | Evidencia | Corrección |
|---|---|---|---|---|
| 1 | El motor hace vamps | ⚠️ | `ChordTrackComposer.cs:40, 1684-1821`; `TonalityProfileSO.cs:55-82` | Solo en el camino procedural (parte sin progresión); `maxVampCoverage` 0,5; solo `Phrygian.asset` define un vamp. En ALWTTT casi no actúa |
| 2 | Dórico vamp, Lidio, Eólico giro, Rotación VII y Andaluza solo diseñadas | ❌ | `ALWTTT25/Assets/Resources/ScriptableObjects/Patterns/Chords/*.asset` | Las 5 existen como asset. Eólico giro (`i7–VI–VII–i7`) ya es el ♭VI–♭VII–i de Castlevania |
| 3 | Eólico giro nunca ha sonado | ✅ | `ALWTTT25/Docs/reference/musica-wrapped/informe.md` §5 | Una de 7; las modales solo salen de «Wormus Modal» |
| 4 | R7 y R11 en cola, sin código | ✅ | `ARRANQUE_reglas_de_jazz.md:64,68`; fila JAZZ-1 | — |
| 5 | Alfabeto sin ♯11 | ✅ | `MusicTheory.ChordQuality.cs:8-41` | 18 calidades. `Em♯5` no es `Augmented`: es `♭VI/3`, y la inversión se pierde (#9) |
| 6 | `ModulationPlanner.commonTonePitchClasses` da el contraste | ⚠️ | `ModulationPlanner.cs:87-88, 167-175` | Compara escalas de tonalidad, no acordes; solo lo usan los tests. Dos acordes del mismo modo darían contraste 0 |
| 7 | `ChordInversionHints` construido | ⚠️ | `SongConfig.cs:72`; `ChordTrackComposer.cs:460-463, 1940` | `NonSerialized`; ALWTTT no lo asigna; el bajo sigue en la fundamental (`BassTrackComposer.cs:732`) |
| 8 | Único pedal: el del bajo en el fill | ❌ | `BassAnswerPlanner.cs:31, 236-242`; `MelodyFigurePlanner.cs:29,33,318, 654-721` | También figura `Pedal` (tónica o quinta) y `Riff` con pedal grave y colores ♭2/♭3/♭5 en la melodía. En acordes no hay pedal |
| 9 | Se pierden los bajos con barra | ✅ | `ChordProgressionData.cs:18-32`; `ChordMidiImporter.cs:93-95`; `RomanProgressionParser.cs:483-488` | En texto romano «I/3» además da aviso y pierde la calidad |
| 10 | El parser acepta ♭II, ♭VI, ♭Vm6… | ⚠️ | `RomanProgressionParser.cs:241-253, 259, 451` | Sí, pero la alteración es relativa al modo (en eólico `VI` ya es ♭VI; `bVI` baja otro semitono). No hay forma de escribir planing |
| 11 | La melodía no tiene nada para los choques | ⚠️ | `MelodyFigurePlanner.cs:520-556` (`FitToChords`) | Ya **suaviza** de forma automática. No hay escala por acorde ni pentatónica |
| 12 | `JazzWalkPlanner` llega por semitono | ✅ | `JazzWalkPlanner.cs:12-31, 138, 199` | Solo si la carta lo activa |
| 13 | Medida de sorpresa | ⚠️ | `research/2026-11-02_Chord_Surprise_Measurement.md` | Script fuera de línea (`Tools~/surprise/`); sí capta el vamp (la sorpresa cae a ~0 al repetirse) |
| 14 | El pedal implícito encaja en FIG-VAR | ⚠️ | `Sesiones_MidiGenPlay.md:41, 64` | La figura Pedal ya existe; lo nuevo sería pedal en acordes o en bajo |
| 15 | Andaluza de Sibi, fallo ♭VI→V, D70 | ⚠️ | `Design_Starter_Deck_v2_DRAFT.md:127,158`; `revision-music-lab-reglas-P1-P5.md:397,416-418` | La carta solo está en diseño; el fallo se corrigió en P6 (taller JS), sin probar de oído. D70 = C vigente |

**Ya sirve y no se había mencionado:** `LinePlanner` (`LinePlanner.cs:7-30`, activo vía `ChordTrackComposer.cs:1335`: notas comunes entre acordes, ancla, clusters); `VoiceLeadingConfig.weightCommonTone`; `ConstrainedMelodyStrategy`/`MelodicStyleSO` (motivo exacto o transportado); figura `Riff`; `#VII°7` en eólico escribe el disminuido sensible; `ModulationOctaveHint` y `TryDirectionalFirstChord`.

## 2. Qué dice Music Lab (teoría)

| Afirmación | Etiqueta | Corrección |
|---|---|---|
| *Secret of the Forest* = `G♭maj13♯11 → Fm9`, sol♭ lidio contra fa menor, una nota de contraste | Acordes C; ♯11 S; recuento I | Con fa **eólico** sí cambia una sola nota (sol♭/sol♮). Game Developer lo lee en si♭ menor: `♭VImaj7 – v9` (= `E♭m9/G♭ – Fm9`). El ♯11 no está probado |
| *A Strange Happening* `Dm7 ↔ A♭m6`, tres notas de contraste | Acordes S; recuento I | Ninguna combinación de escalas da 3 (dan 4 o 5). Dos colecciones a tritono son las más lejanas posibles |
| Más contraste = más inquietud | I, simplifica | Primera aproximación. No mide raíz, registro ni qué nota choca: una mediante cromática (C → A♭) tiene 4 de contraste y suena a asombro |
| «Contraste = 7 − notas comunes» | I | Se estanca a partir de 5 quintas y falla con pentatónicas. Mejor dos ejes: distancia con signo en el círculo de quintas (aclara u oscurece; o tamaño mínimo de conducción de voces, Tymoczko) y notas de los acordes que se mueven por semitono |
| Suavizar con la pentatónica común frente a subrayar | I | Mitsuda acaba frases en la nota en conflicto (Game Developer). Es la distinción entre tocar *sobre* los cambios y tocar *los* cambios |
| *Vampire Killer* ♭VI–♭VII–i | C, con matiz | Hooktheory: `i7 – ♭VI7 – ♭VII`; el ♭VI es dominante (♭VI7 de color) |
| «Acorde de James Bond» = cliché de línea menor | C, pero distinto | Bond **sube** desde la 5.ª (5–♯5–6); *My Funny Valentine* baja desde la raíz. Dos nodos |
| `i–♭VII–♮6–♭6–V`, WMGGW, *25 or 6 to 4*, *Brain Stew* | C (Brain Stew), I (los otros) | Lamento cromático, pariente de la andaluza. *Brain Stew* son power chords: no se puede llamar menor |
| Disminuido sensible medio tono bajo el destino | C | `°7` = dominante ♭9 sin fundamental (RA ①). Una de tres maneras: también de vecino y descendente |
| Planing desde Debussy; lo no funcional es anterior a los videojuegos | C | `Am–Cm–E♭m` es planing real y cabe en una colección octatónica (I) |

**Music Lab ya tiene:** deslizamiento cromático paralelo ① (3 casos), línea de bajo cromática ① (2), disminuido de paso ① (3), ♭VI7 de color ① (3), contraste ♭6/♮6 ② (1), cliché de línea menor ② (1, nodo propuesto sin ficha). Estos videos no suman casos (regla de *Ipanema*, 2026-08-06).

**Fichas que propone:** lamento cromático `i – ♭VII – viø7 (o IV6) – ♭VImaj7 – V`; cliché ascendente `i – ♭VI6 – i6 – i7`; vamp `i7 – ♭VI7 – ♭VII`; vamp sin tónica `♭VImaj7 – v9`. **Errores que evitaría:** planing como ficha (es una operación), contraste como etiqueta (es una medida), leer `G♭ → Fm` como modulación, llamar menor a *Brain Stew*.

Fuentes: https://gamedeveloper.com/audio/deconstructing-quot-secret-of-the-forest-quot-from-chrono-trigger · https://www.hooktheory.com/theorytab/view/kinuyo-yamashita/castlevania---vampire-killer · https://tabs.ultimate-guitar.com/tab/green-day/brain-stew-chords-165394 · https://musictheory.pugetsound.edu/mt21c/Impressionism.html · Tymoczko, «Scale Networks and Debussy» (2004) · Lerdahl y Krumhansl, «Modeling Tonal Tension» (*Music Perception*, 2007).

## 3. Fallo encontrado

`Runtime/CoreScripts/Composition/RomanProgressionParser.cs` (~l. 362) normaliza el sufijo con `ToLowerInvariant()` antes del `switch`: «M7» cae en `case "m7"` → `Minor7`; «mm7» y «mmaj7» → `Major7`. Comprobado en el código el 2026-12-05. Fila `PARSER-M7-1`.

## 4. Plan propuesto (fila CONTRASTE-1; después del 18-dic)

1. Hacer sonar lo que existe: Eólico giro y vamp dórico (con «Wormus Modal» en el mazo) y la andaluza corregida, de oído. Tarea de ALWTTT.
2. Las 4 fichas de Music Lab, por `chord-progression-importer` (ojo: alteración relativa al modo).
3. Medida de contraste sobre `LinePlanner`, con los dos ejes; también como métrica en `musica_stats.py` de ALWTTT.
4. Mando «subrayar» en la melodía, complemento de `FitToChords`.
5. Línea cromática del bajo (disminuido sensible general, bajada 8–♭7–6–♭6), junto a R7 en `JazzWalkPlanner`.
6. Planing como operación (mover en bloque sin cambiar calidad) y pedal en acordes.
