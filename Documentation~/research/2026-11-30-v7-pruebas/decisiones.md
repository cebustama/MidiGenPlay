# V7 · Decisiones: la melodía escucha a la banda (2026-11-30)

Estado: **aprobadas por Claudio el 2026-11-30** («adelante con tus recomendaciones»): D0 = A, D1 = C, D3 con la pasada 1c y el hueco por defecto, D4 = B, D5 = A, D6 y D7 como abajo. D2 (a–h) y D3 (hueco/unísono) se deciden en la página de oído. Planificación, no autoridad: al implementarse mandan los SSoT (Melody, Orquestación §5.7 y §5.9, Backing §8.8–8.9).

Sesión de hoy: **solo preparación** (decisión de Claudio, 2026-11-30: la semana de ALWTTT aún no está cumplida y el vie 4-dic sale la build 0.11.2). Referencias, decisiones, consulta a Music Lab (`musiclab-melodia-y-banda.md`) y página de oído A–Z; el código, en otra sesión.

## Hallazgos del código (comprobados el 2026-11-30)

- **Modo figura:** `MelodyFigurePlanner.Plan` devuelve `List<Note>` en **grados y tiempos** (`beat`, `dur`, `degree`, `alter`, `velocity`, `bar`, `phraseEnd`, `slur`…). `ComposeFigure` lo pasa a MIDI y llena la caché de notas guía (`SetMelodyForPartMusician`) que lee Harmony. Entre las dos cosas hay un punto limpio para un post-proceso puro, sin tocar el planificador (y sin romper la paridad JS = C# de 5.088 casos).
- **El planificador ya «oye» los acordes, pero en su sitio escrito.** `ChordRootLookup` y `ChordPcsLookup` (`MelodyTrackComposer.cs:332–397`) leen `startStep` de la progresión. Con ellos decide la nota de acorde en los tiempos fuertes (`chordOnStrong`), evita la nota a un semitono de un tono del acorde (`FitToChords`, **todas las notas**) y resuelve los finales (`ResolveEnds`). Con el empuje de WH-1b, acordes y bajo cambian media corchea antes (`at`), así que **una nota de la melodía en el «y» del 4 se ajusta al acorde viejo mientras la banda ya toca el nuevo**. Hoy ninguna carta del juego enciende el empuje (`anticipation: 0` en el único asset que lo tiene), así que nadie lo ha oído todavía.
- **Procedural:** `ComposeMelodyFromProgression` emite nota a nota dentro del bucle (frases del `PhrasePlanner`). Un post-proceso ahí pide recoger las notas antes de emitir: más trabajo y riesgo de mover bytes.
- **Lo que la banda publica** (en `GenContext`):
  - acentos de la batería: `GetAccentsForPart(part, TrackRole.Rhythm)` → `AccentPoint { beat, weight, isFill }`; onsets por carril: `GetRhythmOnsetsForPart`;
  - **reclamos** de acordes y bajo: `AccentFollowPlanner.ClaimedBeats(get, part, Backing, Bassline)`. Solo existen si esa carta tiene Accent Follow encendido, y solo cuentan los golpes **nuevos**;
  - **plan de ritmo armónico** (`ctx.harmonicRhythmPlan`, antes de la PASADA 0), por cambio: `nominal`, `at`, `ant`, `breath`, `leadAt`, `bar`, `barInPhrase`, `phrase`, `turnBar`, `winStart`/`winEnd`;
  - utilidades: `FillEdges` (entrada y cierre de cada fill), `IsStrong`, `FilterByLanes`.
- **Orden de pasadas:** Rhythm (0) → Backing (0b) → el resto en el orden de la lista (1b) → Harmony (2). En ALWTTT la lista sigue el orden de las cartas: la melodía puede componer antes que el bajo y entonces no ve sus reclamos.
- **Card Bench:** la línea `melody` solo acepta `card=` y `who=`.

## ¿Sirve el plan de ritmo armónico para la melodía? Sí, para el «cuándo»

El plan no es un compositor: es un **calendario compartido** de los cambios de acorde (dónde está escrito, dónde suena, si hay respiro antes, en qué compás de la frase cae). Batería, acordes y bajo lo leen para coincidir; la melodía puede leerlo igual, sin calcular nada propio. Le da cinco cosas:

1. **El acorde que de verdad suena** en cada instante (D0). Es lo más importante y lo único que es casi un arreglo.
2. **Empujar con la banda:** la nota de la melodía que cae en el 1 de un cambio empujado se adelanta a `at` (la sílaba anticipada del pop). O lo contrario, a propósito: la voz se queda en el tiempo y la banda empuja.
3. **Respirar con la banda:** si el plan tiene `breath`, la nota que lo cruza se corta ahí, a la vez que acordes y bajo.
4. **La preparación** (`leadAt`, nota muerta del bajo y bombo fantasma): la melodía puede callar en ese punto para que se oiga.
5. **La frase:** `barInPhrase` y `turnBar` dicen cuál es el compás de giro, donde la batería pone su fill y los acordes su adorno. La cadencia de la melodía puede alinearse con él.

Lo que el plan **no** sabe: los golpes de batería dentro del compás (bombo, caja, crash), los fills (están en los acentos, `isFill`) ni las notas del bajo que no son cambio de acorde. Por eso la melodía necesita las dos fuentes: **el plan para el «cuándo cambia», los acentos para el «dónde pega la batería»**.

Y existe solo si la carta de acordes tiene ritmo armónico encendido; si no, la melodía escucha solo los acentos (y los reclamos).

## Lo que dice Music Lab (`musiclab-melodia-y-banda.md`)

Fuente principal: Tan, Lustig y Temperley (2019), *Music Perception*, corpus de 80 canciones de rock. Cómo cambia cada decisión:

- **D0, reforzada [C]:** la nota anticipada pertenece al acorde **siguiente** (ejemplo documentado: «Billie Jean»). Anticipar con el acorde viejo es justo el fallo del generador ingenuo.
- **D2 g, empujar [C]:** una síncopa es una anticipación. La sílaba del «y» **deja vacío** el tiempo siguiente: hay que **mover** la nota, no añadir otra; si la melodía también toca el 1, anula el empuje. Se anticipan sobre todo el 1 y el 3 (el 77 % de las síncopas caen en el «y» del 2 o el «y» del 4). Dosis: ~23 % de las sílabas fuertes en corcheas, ~10 % en semicorcheas, casi nunca por encima de 120 BPM.
- **D2 d, respirar en el fill [C]:** el fill va entre frases, en el respiro del cantante (Hendrix mete los suyos ahí). Es la regla más respaldada.
- **D2 e, responder [C]:** en el blues la voz canta hasta cerca del c. 3 y el instrumento responde; en jazz, *trading fours*. Music Lab ya tiene el recurso «Pregunta-respuesta + espacio» con 5 casos (`recursos-armonicos.md`).
- **D3 B, doblar: con cuidado [C]:** en el *stop-time*, la banda se para en golpes al unísono y **la voz sigue y rellena**, no los dobla. El unísono voz-banda es un momento especial **[I]**, no un modo permanente. Así que A (dejar hueco) es el comportamiento por defecto y B un momento con nombre (V8, combos).
- **D2 c, nota larga en el acento:** solo **[I]**; que la duración acentúa sí está confirmado.
- Fuera de V7, pero anotado: la voz es zona protegida (registro y momentos) [C, iZotope]; que el bajo se simplifique cuando la voz está ocupada tiene un respaldo débil.

## D0–D7 a fondo

### D0 · La melodía lee el acorde donde suena (nueva)

Qué decide: si los lookups de acordes del modo figura usan el tiempo del plan (`at`) en lugar del escrito.

- **A. Siempre que haya plan.** El composer arma los lookups con los `at` del plan. Sin plan, idéntico. *Trade-off:* cambia bytes en las cartas con empuje, pero hoy no hay ninguna en el juego.
- **B. Solo con la escucha encendida.** Más conservador; deja una melodía «desafinada» posible con empuje y escucha apagada.

**Recomiendo A.** Es corregir un desajuste, no un comportamiento nuevo. No toca el planificador (solo la función que se le pasa), así que la paridad sigue. Test: sin plan, byte-idéntico; con plan, la nota del «y» del 4 se ajusta al acorde nuevo.

### D1 · Dónde escucha

Qué decide: en qué parte del código vive la escucha y qué caminos de melodía la reciben.

- **A. Dentro del planificador de figuras** (taller JS + C#). Lo más musical: elegiría las celdas sabiendo dónde pega la batería. *Trade-off:* hay que portarlo al taller (que no tiene batería) y rehacer la paridad de 5.088 casos; doble trabajo en cada ajuste.
- **B. Post-proceso para los dos caminos.** *Trade-off:* el procedural emite dentro del bucle y habría que reestructurarlo, con riesgo de mover bytes de cartas que hoy suenan.
- **C. Post-proceso, solo figura; procedural después.**

**Recomiendo C.** Un `MelodyListenPlanner` puro: recibe las notas del planificador (en tiempos y grados), los acentos, los reclamos y el plan, y devuelve notas movidas, cortadas, alargadas o quitadas. Las cinco cartas de melodía del juego (Balada, Blues, Grito, Rise Up, Showtime) están en modo figura (`melodyMode: 1`, comprobado en los assets): ahí está todo lo que suena. Límite: un post-proceso no reelige alturas con la lógica de la figura. Una nota que se mueve a otro acorde pasa otra vez por `FitToChords` (que habría que exponer). Si la página muestra que hace falta más (celdas elegidas según la batería), eso es A en una fase posterior.

### D2 · Qué hace con la batería

Qué decide: qué comportamientos existen. Se decide **de oído**; aquí, qué es cada uno y su riesgo.

| | Comportamiento | Qué hace exactamente | Riesgo |
|---|---|---|---|
| a | **Reforzar** | +velocidad a la nota que cae en un acento fuerte | Casi inaudible en la voz de Zig; barato |
| b | **Imantar** | Un ataque a ≤ 1 semicorchea de un acento fuerte salta al acento | Borra la síncopa propia de la celda; limitar a notas débiles |
| c | **Nota larga en el acento** | La nota sobre un acento muy fuerte (crash, bombo + caja ≥ 0,9) se sostiene hasta la siguiente fuerte, quitando las cortas de en medio | Se solapa con `holds` (que hoy sostiene al azar en 1 y 3); aquí sería en el acento |
| d | **Respirar en el fill** | Ninguna nota empieza dentro de un fill; la que lo cruza se corta en su entrada | Si el fill ocupa todo el compás, ese compás calla (es la idea). Es la regla más clara de arreglos y la que más se oirá: la cadencia de la frase (compás 4) cae justo donde la batería hace el fill |
| e | **Responder al fill** | La primera nota de la frase siguiente cae en el cierre del fill (el crash del 1) | Si ya empieza en el 1, no cambia nada |
| f | **Esquivar golpes** | Un ataque que cae justo en bombo o caja fuertes se corre a la corchea libre siguiente (la voz entre los golpes, como en el funk) | Puede sonar a desfase si se abusa; con tope por compás |
| g | **Empujar con la banda** (plan) | La nota del 1 de un cambio empujado se adelanta a `at` | Solo con plan; con lead, callar en `leadAt` |
| h | **Respirar con la banda** (plan) | Corte en `at − breath` | Solo con plan y breath |

Fuera de V7 (para V8): **pregunta y respuesta por turnos entre voz y bajo** (la voz canta 2 compases y el bajo responde 2, el pedido de la reunión del 23-oct). Pide que el bajo escuche a la melodía, es decir, el orden inverso, que es justo lo que resuelve «el orden de entrada decide». En la página puede ir **un caso de referencia** para oír si vale la pena.

### D3 · Relación con bajo y acordes

Qué decide: qué hace la melodía donde acordes y bajo ya atacan.

- **A. Dejar hueco:** no atacar en un golpe reclamado; la nota se corre a la corchea libre siguiente o, si es corta, se quita.
- **B. Doblar:** un ataque cercano (≤ 1 semicorchea) se pega al golpe reclamado y forma unísono. Es el peldaño «unísono» de los niveles, y en ALWTTT puede ser un combo.
- **C. Ignorar** (lo de hoy).

**De oído, A y B.** Fuente: los reclamos (si hay Accent Follow) y los `at` del plan (si hay plan); sin ninguno de los dos, D3 no hace nada (dicho en el inspector).

**Orden:** para leer los reclamos del bajo, la melodía tiene que componer después.
- **Propuesta:** con la escucha encendida, la melodía pasa a una **pasada 1c** propia, después del resto de 1b. Apagada, todo igual. Las semillas por pista no dependen del orden de composición (ORDER-1), así que no se mueve nada más.
- **Alternativa:** leer solo los reclamos de acordes (0b) y el plan, sin tocar el orden. Pierde el bajo.

Ojo: si en V8 el bajo escucha a la melodía (turnos), el orden fijo se rompe. Eso lo resuelve la línea «el orden de entrada decide», no V7.

### D4 · Superficie en la carta

Qué decide: cómo se enciende en `MelodyCardConfigSO`.

- **A. El mismo `AccentFollowSettings`.** *Trade-off:* sus modos añaden golpes (re-ataques y golpes en el hueco); en una voz eso cambia la línea y la letra. Stab y acorde completo no significan nada, y los tooltips de bajo y acordes quedarían ambiguos.
- **B. Un bloque propio `MelodyListenSettings`.** Reutiliza lo común: el enum `AccentLanes`, el umbral con el mismo significado y las utilidades (`FillEdges`, `IsStrong`).

**Recomiendo B.** Esbozo, a cerrar con la página: `mode` (Off / On), `threshold`, `lanes`, `breatheInFills`, `onAccent` (None / Reinforce / Magnet / Hold), `dodgeHits`, `bandHits` (Ignore / Avoid / Double), `pushWithBand`, `maxMovesPerBar`. Solo entra lo que gane en la página. Para V8, un futuro `level` (0–5) rellenaría estas perillas desde una tabla: el bloque se diseña para eso, pero `level` no entra en V7.

### D5 · Harmony (la segunda voz)

- **A. Hereda:** la caché de notas guía se llena después de escuchar, así que la segunda voz respira y empuja con la primera.
- **B. Se excluye:** tendría que leer otra caché. Sin razón musical.

**Recomiendo A.** No cuesta nada. Riesgo: ninguno visto (Harmony ya sigue la caché en tiempos).

### D6 · Determinismo y semilla

Sin azar propio: todo sale de los acentos, los reclamos y el plan, que ya son deterministas. Los empates van al tiempo anterior. Si una variante pide azar (p. ej. no imantar siempre), una sal propia (`"lis"`) para no mover `mel` y `rit`.

### D7 · ALWTTT: caché y pruebas

- **Caché de stems (importante):** con la escucha, la melodía depende de la batería (y del plan y los reclamos). La clave de la melodía en `SongConfigBuilder.ListenSegment` tiene que incluir el hash de la batería y del primer Backing, como `|bx:` y `|hr:`. Si no, cambiar la carta de batería no recompone la melodía.
- **Card Bench:** claves nuevas en la línea `melody` (las que ganen) y una batería de pruebas en JSON por script, como en WH-1d.

## Si dices «adelante»

D0 = A, D1 = C, D3 con la pasada 1c, D4 = B, D5 = A, D6 y D7 como arriba. D2 (a–h) y D3 (A/B) se deciden en la página de oído.

## Los solos de los Finisher (pregunta de Claudio, 2026-11-30)

¿Sirve para el solo de Sibi o de Conito? **La idea sí, el código de V7 no llega solo.** Comprobado en ALWTTT `CompositionSession.TryInjectBonusSoloTrack`: el solo entra como pista Melody con `melodyStrategyId` (p. ej. `ScaleFlow`) y un `MelodicLeadingConfig`, **sin carta de melodía**, así que va por el camino **procedural**, no por el de figura. Con D1 = C no escucha.

Es, además, donde más sentido tiene: en el loop final suena la banda entera y un solo que respira en los fills y responde a la batería es el *trading fours* del jazz.

Dos caminos, para después de V7 (no amplían este batch):
- **Solos por figura** (recomendado): el Finisher lleva un `MelodyCardConfigSO` en modo figura para su solo (campo nuevo en la carta, junto a `FinisherSoloStrategy`). Hereda la escucha y la variedad del modo figura sin tocar el procedural. Pequeño, y en su mayor parte del lado de ALWTTT.
- **Escucha en el procedural** (D1 = B): llega a todo, pero hay que reestructurar la emisión nota a nota.

Idea anotada para V8: si C2 también juega su Finisher, solo de batería y solo melódico podrían turnarse (cuatro y cuatro).

## Página de oído

https://claude.ai/artifact/XNBLh82zADCk27ht9r5hJv (fuente `index.html`, construida por `build.py` con `head.part` de WH-1d, `body.part`, `listen.js` (prototipo de `MelodyListenPlanner`), `cases.js`, el Taller de melodías (`motor-canto.js`, `componer`) y los patrones reales en `patterns.json`). 24 casos (A–X); `node dump.js [caso]` vuelca el plan de cada uno. Resultados, cuando lleguen, en `resultados-2026-11-30.md`.

## En código (2026-11-30, sesión 2)

Claudio: «Dentro de V7, versión mínima» para los turnos (X). Lo que entró:

- **`MelodyListenPlanner`** (`Runtime/CoreScripts/Composition/MelodyListenPlanner.cs`): port 1:1 de `listen.js`, puro. **Paridad 690 de 690** (`node parity.js` → `paridad/listen-cases.json`; `cd paridad && dotnet run -c Release`): los 30 casos de la página × las opciones del caso, cada opción sola, todas juntas y respirar al 50 %.
- **`listen.js` cambió** (la referencia manda; el C# la sigue): `breatheChance` + `seed` (respirar en cada fill con una probabilidad sembrada, FNV-1a de `"seed|lis|i"`; nota de Claudio en A) y el umbral con `− 1e-6`, como `AccentFollowPlanner.IsStrong`. Con `breatheChance = 1` todo es igual que antes (los 30 casos de `dump.js` no cambian).
- **`MelodyListenSettings`** (D4 = B) en `MelodyCardConfigSO.listen`, Off por defecto. Encendido: respirar en el fill, empujar (nivel 1) y dejar hueco; lo demás, opciones. Empuje por **niveles** (`pushWithBand` Off / Push / PushLeadBreath). D0 en la escucha (`fit`) siempre encendido. **X mínima:** `turnsWithBass` = la voz calla en los compases 3–4 de cada frase; el bajo aún no responde.
- **D0 = A** en el composer: con un plan que empuja, los lookups de acordes del planificador leen el acorde donde suena (`SoundingBeatLookup`). Sin plan o sin empuje, null: idéntico.
- **PASS 1c** en el orquestador (los dos caminos): una melodía de figura que escucha compone después del resto de 1b. Apagada, la pasada está vacía.
- **Tests** `MelodyListenTests` (11): planificador, D0, Off = byte-idéntico, On sin nada que oír = byte-idéntico, pasada 1c, turnos.
- **ALWTTT:** clave de stems (`|rx:` + `|bx:` para la melodía que escucha, `|hr:` para toda melodía de figura); Card Bench `listen=on` y `lis.<campo>`; batería `juego.json` (15 pruebas, cartas de Zig, de `build_juego.py`).

Fuera, a la cola: el bajo que responde en los compases 3–4 (la otra mitad de X) y qué carta lo activa; «la voz responde al fill» (G ~); escucha en el camino procedural (solos de los Finisher).
