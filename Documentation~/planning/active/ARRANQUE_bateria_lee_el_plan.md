# Arranque — WH-1d: la batería lee el plan de ritmo armónico

Prompt de arranque de la fase **WH-1d** de `Sesiones_MidiGenPlay.md`. Lo escribí el 2026-11-28, al cerrar WH-1b en el juego, a pedido de Claudio. Es planificación, no autoridad: mandan el SSoT y el código.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_bateria_lee_el_plan.md`. Modo IMPLEMENTATION.
>
> **Objetivo:** que **la batería (C2) marque el empuje** del plan de ritmo armónico de WH-1b: bombo, o bombo y crash, en el instante adelantado (`at`), junto con los acordes y el bajo. Opcionalmente, una **nota muerta antes del empuje** en el bajo y en el bombo (idea de Claudio). El plan pasa a calcularse en el orquestador (D1 de WH-1b, opción A).
>
> Va opt-in y **byte-idéntico apagado**. Antes del código: las decisiones en formato D y una **página de oído A–Z con batería**. Al final, pruebas en el juego con la **batería de pruebas del Card Bench** (un JSON, primer uso real). Antes de diseñar cualquier prueba, lee `D:\Projects\ALWTTT25\Docs\reference\Herramientas_de_prueba.md`.

## Antes de empezar: ¿toca?

- **La regla de la semana** (`Sesiones_MidiGenPlay.md`, «La regla»): comprobar que se cumplieron las sesiones de ALWTTT del plan DEMO-1211. La demo es el **11-dic**.
- **Lo pendiente de WH-1b:** que Claudio confirme la suite EditMode en verde y que el Card Bench nuevo compila: categorías plegables y batería de pruebas, `CardBenchBattery.cs`, con su `.meta` por commitear. Si algo falla, se arregla primero.
- **El orden:** la cola dice WH-1d → V7. Confirmar con Claudio.

## Qué es, en una frase

En WH-1b los acordes y el bajo se adelantan juntos, pero la batería sigue tocando en el tiempo. Claudio lo oyó en las pruebas:
- «no es lo que me refería de la batería» (pruebas 1–3);
- la semicorchea «sigue sin funcionar. La única opción es que la batería también lo marque» (prueba 14 ✗);
- en Phrases, el bajo «parece que deja de seguir al bombo» (prueba 19 B).

WH-1d hace que la batería también lea el plan y marque el empuje.

## Lo que hay (comprobado el 2026-11-28; releer antes de afirmar)

- **El plan (WH-1b):**
  - `Runtime/CoreScripts/Composition/HarmonicRhythmPlanner.cs` (puro, sin rng) y `Data/HarmonicRhythmSettings.cs`;
  - SSoT del backing **§8.9** y del bajo **§3.10**;
  - por cada cambio, `Entry` da `nominal`, `at`, `ant`, `breath`, `first`, `why`, `bar`, `barInPhrase`, `phrase`, `pass`, `turnBar` y los re-ataques.
- **Quién calcula el plan hoy:** la carta de acordes resuelve las `Options` en `ChordTrackComposer` y las publica en `GenContext.harmonicRhythm` (gana el primer Backing). El bajo recalcula el mismo plan con esas opciones.
- **El problema de orden:** la **batería se compone antes** que los acordes. Publica sus onsets (`SetRhythmOnsetsForPartMusician`) y sus acentos (`SetAccentsForPartMusician`, `RhythmTrackComposer.cs` ~l. 323–337). Los acordes (V4) y el bajo (Pocket) los leen. Cuando la batería compone, el plan todavía no existe. Por eso D1 lo calcula antes, en el orquestador (`MidiGenerator`).
- **La batería:** `Composers/RhythmTrackComposer.cs` (~1.000 líneas) tiene:
  - patrón fijo o paleta (`DrumPatternData`);
  - fills (`fillEveryNMeasures`, `lastMeasuresAsFill`, MGP-DRUM-FILL-1);
  - el solo de batería (`TrackParameters.DrumSolo`, que debería quedar fuera).
  - La carta es `Data/RhythmCardConfigSO.cs`.
- **Las ideas de Claudio** están en `research/2026-11-28-wh1b-pruebas/resultados-juego-2026-11-28.md`:
  - la batería marca el empuje;
  - una nota muerta antes del empuje, en el bajo y en el bombo (prueba 5).
  - Diseño original de la fase: `research/2026-11-26-wormhole-y-neorriemanniana.md` §13:
    - bombo en el cambio;
    - el tiempo de antes rebajado;
    - fantasmas hacia el cambio;
    - rampa en el último compás de la frase;
    - el género house.
- **Un fallo abierto en ALWTTT:** `SongConfigBuilder.ListenSegment` solo mete el hash del Backing en la clave del bajo para los acentos (`|bx:`). Si solo cambia el `harmonicRhythm` de la carta de acordes, el juego podría reutilizar un bajo, y ahora también una batería, ya compuestos. Está anotado en el SSoT del bajo §3.10. Hoy no afecta porque ninguna carta del juego enciende el plan, pero **hay que arreglarlo antes de que una lo haga**.
- **Pruebas:** el Card Bench tiene ahora una batería de pruebas: un JSON con `id`, `setup`, `before` y `tests[]`, cada test con `n`, `group`, `title`, `listen`, `a` y `b`. Formato en `Herramientas_de_prueba.md`. Ejemplo: `research/2026-11-28-wh1b-pruebas/juego.json` y `repeticion-breath8.json`, generados por `build.py` / `to_json.js`. La receta del Banco **no tiene línea para la carta de ritmo**: hoy solo existe `bench pattern=`. Hará falta una (p. ej. `drums card= who= hrmark=…`).

## Alcance de WH-1d

**Entra:**
1. **El plan en el orquestador** (D1). Se calcula una vez por parte, antes de componer, desde la carta de acordes. Va en el contexto. Los acordes y el bajo lo leen de ahí, y los bytes de WH-1b no cambian.
2. **La batería marca el empuje** (D2, D3), en los caminos de patrón (rejilla y paleta). Por cada cambio empujado:
   - bombo en `at`;
   - qué pasa con el golpe del tiempo nominal;
   - si va crash, y cuándo.
   - Convive con los fills (D4).
   - Los acentos y los onsets que publica la batería ya incluyen el empuje. Así el bajo Pocket lo sigue solo y los acordes (V4) no lo duplican.
3. **La nota muerta antes del empuje** (D5): una opción del plan, compartida por el bajo (nota muerta) y la batería (bombo o caja fantasma).
4. **La carta de ritmo** con una opción para seguir el plan (como `followHarmonicRhythm` en el bajo), una fila en el Card Bench (en inglés, en su categoría plegable) y una línea de receta para la batería.
5. **El arreglo de la clave de caché en ALWTTT** (D6).
6. **Página de oído A–Z con batería** y **pruebas en el juego con la batería JSON del Card Bench**. Hay que repetir:
   - la semicorchea (S y 14);
   - el bajo en Phrases (19);
   - las pruebas 1–3.

**Queda fuera, o al final si sobra tiempo (D7):**
- el género **house** (patrones y skill `rhythm-pattern-generator`);
- la **rampa** del último compás de la frase (va con WH-1e).

**Tangentes en la cola, fuera de esta fase:**
- `restrike=bar`;
- `breath=4`;
- el bajo en Phrases en el juego (ALWTTT).

## Decisiones a presentar (formato D, antes del código)

1. **D1 · Dónde se calcula el plan.**
   - A: en el orquestador, antes de componer, leyendo la carta de acordes de la parte. Se publica en el contexto y se borra el cálculo del compositor de acordes.
   - B: lo calcula el primer compositor que lo necesite, sea el que sea.
   - *Propuesta: A*, lo que ya preveía WH-1b. Hay que fijar qué pasa si hay varias cartas de acordes: gana la primera, como hoy.
2. **D2 · Qué hace la batería en el empuje.**
   - A: **el golpe se adelanta.** El bombo del tiempo nominal se mueve a `at`, como hacen los acordes (D5 de WH-1b).
   - B: se añade un bombo en `at` y se conserva el del tiempo.
   - C: como A, más un crash en `at`.
   - *Propuesta: A por defecto, con C como opción, y el crash solo en el primer cambio de cada frase.* Se decide de oído en la página.
3. **D3 · Qué instrumentos.** ¿Solo el bombo? ¿También la caja si el empuje cae en su tiempo? ¿El hi-hat se abre en `at`? *Propuesta:* bombo, más crash opcional; el hi-hat sigue su patrón. Se oye en la página.
4. **D4 · Fills.** Si el empuje cae dentro de un fill:
   - A: el fill manda y el empuje se omite;
   - B: el último golpe del fill pasa a ser el empuje.
   - *Propuesta: B.* El fill desemboca en el acorde adelantado.
5. **D5 · La nota muerta antes del empuje** (idea de Claudio). Claudio dijo «el beat anterior a la entrada», que puede ser:
   - A: un tiempo antes (`at − 1`);
   - B: una corchea antes (`at − 0.5`), como un «pick-up».
   - ¿Bajo y batería juntos, o cada uno con su opción?
   - *Propuesta:* opción del plan `lead = Off|Ghost` (en `HarmonicRhythmSettings`), A y B como casos de la página de oído, bajo y bombo juntos por defecto.
6. **D6 · La clave de caché en ALWTTT.** Que el hash del `harmonicRhythm` del Backing entre en las claves del bajo y de la batería en `ListenSegment`. *Propuesta: arreglarlo en esta sesión* (cambio pequeño, entre proyectos), con smoke en el Card Bench.
7. **D7 · House.** ¿En esta sesión o en una propia (WH-1d2)? *Propuesta: aparte.* No depende del plan, y la demo aprieta.

## Definición de hecho

- Opt-in y **apagado byte-idéntico**, probado por test (plan apagado, y carta de ritmo que no sigue el plan). Determinista.
- Tests EditMode:
  - el plan es el mismo calculado en el orquestador que antes (los bytes de WH-1b no cambian);
  - el bombo cae en `at` en los cambios empujados;
  - el primer acorde va en tierra, sin bombo movido;
  - los acentos publicados incluyen el empuje;
  - el bajo Pocket lo sigue;
  - fills según D4;
  - la nota muerta en `at − x` según D5.
- Página de oído A–Z con batería, aprobada por Claudio.
- Pruebas en el juego con la batería JSON del Card Bench (primer uso), con los resultados guardados en `resultados-juego-<fecha>.md`.
- Suite en verde (la corre Claudio).
- SSoT al día con su OK:
  - ritmo;
  - backing §8.9 (el plan se mueve al orquestador);
  - bajo §3.10;
  - `CURRENT_STATE`, `ssot_manifest`;
  - el mapa de herramientas de prueba de ALWTTT, si el Banco gana una línea de receta.

## Archivos mínimos

- `Runtime/CoreScripts/Composition/MidiGenerator.cs` (`GenContext`, orden de composición, canales de onsets y acentos)
- `Runtime/CoreScripts/Composition/Composers/RhythmTrackComposer.cs`, `Data/RhythmCardConfigSO.cs`
- `Runtime/CoreScripts/Composition/HarmonicRhythmPlanner.cs`, `Data/HarmonicRhythmSettings.cs`
- `Composers/ChordTrackComposer.cs` (`PlanHarmonicRhythm`, `_hrOptions`) y `Composers/BassTrackComposer.cs` (`hrIndex`), para moverlos a leer del contexto
- `Tests/Editor/HarmonicRhythmPlannerTests.cs` (fixtures `Dbg1Fixtures`)
- `Documentation~/runtime/SSoT_Composer_Rhythm_Track.md`, `SSoT_Composer_Backing_Track.md` §8.9, `SSoT_Composer_Bass_Track.md` §3.10
- `Documentation~/research/2026-11-28-wh1b-pruebas/` (`hrplan.js`, `build.py`, `to_json.js`, resultados): base de la página de oído y del JSON
- `Documentation~/reference/receta-pruebas-de-oido.md` y `D:\Projects\ALWTTT25\Docs\reference\Herramientas_de_prueba.md`
- ALWTTT:
  - `Assets/Scripts/Music/SongConfigBuilder.cs` (`ListenSegment`, D6);
  - `Assets/Scripts/Music/Editor/CardBench/CardBenchWindow.cs` y `CardBenchBattery.cs` (fila, línea de receta, batería).
