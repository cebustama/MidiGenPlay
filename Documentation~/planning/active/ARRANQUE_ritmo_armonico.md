# Arranque — WH-1b: el plan de ritmo armónico compartido

Prompt de arranque de la fase **WH-1b** de `Sesiones_MidiGenPlay.md`. Lo escribí el 2026-11-27, al cerrar WH-1a (el planificador de líneas), porque Claudio pidió este arranque. Es planificación, no autoridad: mandan el SSoT y el código.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_ritmo_armonico.md`. Modo IMPLEMENTATION.
>
> **Objetivo:** un **plan de ritmo armónico compartido** (D-WH-1 = A). Es una función pura que, antes de componer, calcula desde la progresión dónde suena cada cambio de acorde:
> - si el cambio va anticipado, y cuánto;
> - si hay re-ataque;
> - si hay silencio justo antes del cambio;
> - en qué lugar de la frase cae.
>
> Lo leen los acordes (Sibi) y el bajo (Conito); la batería lo leerá en WH-1d. Resuelve la anticipación aplazada de los acordes (`carries_next_harmony`).
>
> Va opt-in y **byte-idéntico apagado**. Antes de escribir código: las decisiones en formato D y una **página de oído A–Z** (receta en `Documentation~/reference/receta-pruebas-de-oido.md`). Al final, las **pruebas en el juego con recetas A/B** (segunda fase de la misma receta).

## Antes de empezar: ¿toca?

- **La regla de la semana** (`Sesiones_MidiGenPlay.md`, «La regla»): comprobar que se cumplieron las sesiones de ALWTTT del plan DEMO-1211. La demo es el 11-dic.
- **El orden:** la cola decía WH-1a → V7 → WH-1b. Claudio pidió este arranque al cerrar WH-1a, así que hay que confirmar con él si WH-1b va antes que V7 (la melodía escucha a la banda, `archive/ARRANQUE_melodia_escucha.md`). Las dos comparten datos: la melodía también querrá saber dónde caen los cambios.

## Qué es, en una frase

Hoy cada pista decide por su cuenta cuándo cambia el acorde: los acordes, en el tiempo 1 del compás, y el bajo, a veces antes (`BassPhrasePlanner` anticipa el acorde siguiente sobre un bombo sincopado). WH-1b calcula **una sola vez**, para todos, dónde suena cada cambio: así se empujan juntos, como una banda que se escucha.

## Lo que hay (comprobado el 2026-11-27; releer antes de afirmar)

- **Diseño:** `Documentation~/research/2026-11-26-wormhole-y-neorriemanniana.md`.
  - **§6.1** (D-WH-1 = A) dice qué contiene el plan, por cada cambio:
    - el paso de la rejilla;
    - si va anticipado, y cuánto (corchea o semicorchea);
    - si es el primer acorde, que va «en tierra»;
    - si cae en el compás de giro;
    - si es la 1.ª o la 2.ª vuelta.
  - **§6.4** (regla 3, «la piedra que rebota en el agua») y **§12** (silencio antes del cambio).
  - Fases en §13.
- **Reglas vistas en los videos:**
  - todos los cambios menos el primero se adelantan una corchea;
  - re-ataque en el & del 3 (ep. 1);
  - «1 compás de lanzamiento + 3 de estancia» (ep. 2).
- **La anticipación aplazada de los acordes:** `runtime/SSoT_Composer_Backing_Track.md`, «Harmony-carrying anticipation» (`carries_next_harmony`). También en `ssot_manifest.yaml` y `planning/active/Roadmap_Chord_Articulation.md`.
- **El bajo ya anticipa:** `BassPhrasePlanner` (`runtime/SSoT_Composer_Bass_Track.md`). Es el patrón que hay que generalizar, y ver si el bajo pasa a leer el plan o se queda con lo suyo.
- **La articulación de los acordes:** `Articulation/ChordArticulator.cs` (`PlanHits` / `EmitHits`), más HoldThenTurn y AlternateBars (`articulationSchedule`) y los acentos de la batería (V4, `AccentFollowSettings`). El plan tiene que convivir con todo esto.
- **El planificador de líneas (WH-1a, hecho):** `LinePlanner` decide las alturas; WH-1b decide **cuándo**. Ver SSoT del backing §7.6. Es puro y sin `ctx.rng`, con la semilla solo como clave de hash: el mismo patrón vale aquí.
- **Las pruebas en el juego:** Banco de cartas de ALWTTT, con recetas (`CardBenchWindow.PasteRecipe`). Para comparar A/B hará falta una clave de receta nueva (p. ej. `harmrhythm=off|on|…`), como `lines=` en WH-1a.

## Alcance de WH-1b

**Entra:**
1. **El plan, como función pura.** Recibe la progresión de la parte (eventos, duraciones), el compás y la longitud de la frase. Devuelve, por cambio:
   - el paso donde suena;
   - la anticipación (ninguna, corchea o semicorchea);
   - si hay re-ataque (& del 3) y si hay silencio antes;
   - la posición en la frase y la vuelta.

   Va sin sorteos, con la semilla solo como clave de hash.
2. **Los acordes lo leen.** La anticipación lleva la **armonía siguiente** (`carries_next_harmony`): el golpe adelantado ya suena con el acorde nuevo, y con el voicing del planificador de líneas si está encendido.
3. **El bajo lo lee**, o se decide que siga con su anticipación propia (D2).
4. **Superficie opt-in** en la carta de acordes o en un dato compartido de la parte (D3). Apagado = byte-idéntico.
5. **Página de oído A–Z**, con al menos:
   - las progresiones `WH1a_01`, `_02` y `_06` (ya existen en ALWTTT, `Assets/Dev/TestCards/WH1a/`);
   - un ii–V–I;
   - una progresión real de ALWTTT;
   - cada una, sin plan, con anticipación de corchea, con re-ataque y con silencio antes del cambio.

**No entra (otras fases):**
- la batería leyendo el plan, y el house (WH-1d);
- la contramelodía con ritmo propio (WH-1c);
- la variación según el lugar en la frase (WH-1e).

En WH-1e entra también el pedido de Claudio en las pruebas de WH-1a: «que los acordes se muevan más a partir del segundo compás».

## Decisiones a presentar (formato D, antes del código)

1. **D1 · Dónde vive el plan.** A: calculado en el orquestador (`MidiGenerator`) y pasado a cada compositor por el contexto. B: cada compositor lo recalcula con la misma función pura. *Propuesta: B al principio. Es puro y determinista, así que todos obtienen el mismo plan sin tocar el contexto. A, cuando lo lea la batería en WH-1d.*
2. **D2 · El bajo.** ¿Lee el plan, o sigue con su anticipación propia (`BassPhrasePlanner`)? Si lee el plan, ¿se pierde lo que ya suena bien?
3. **D3 · Superficie.** ¿Un campo en la carta de acordes, uno en la de bajo, o un dato de la parte que leen los dos? Tiene que encajar con los niveles de coordinación de V8 (un dato que resuelve las perillas).
4. **D4 · Qué reglas.** Las tres de los videos, más el silencio antes del cambio: ¿todas como opciones, o un solo «estilo de anticipación» con presets?
5. **D5 · Convivencia con la articulación.** ¿Qué hace la anticipación con HoldThenTurn, con los arpegios y con los golpes que siguen los acentos de la batería (V4)? Lo mismo para los huecos que reclama el bajo.

## Definición de hecho

- Opt-in, con **apagado byte-idéntico** probado por test. Determinista.
- Plan puro con tests EditMode:
  - el primer acorde va en tierra;
  - los demás van anticipados una corchea;
  - la anticipación suena con el acorde siguiente;
  - el re-ataque cae en el & del 3;
  - el plan es el mismo para acordes y bajo.
- Página de oído A–Z aprobada por Claudio.
- Pruebas en el juego con recetas A/B (página `juego.html` y una clave nueva en el Banco).
- Suite en verde (la corre Claudio). SSoT del backing, y el del bajo si cambia, al día con su OK.

## Archivos mínimos

- `Runtime/CoreScripts/Composition/Composers/ChordTrackComposer.cs`, `Articulation/ChordArticulator.cs`
- `Runtime/CoreScripts/Composition/LinePlanner.cs` (patrón de planificador puro)
- `BassPhrasePlanner` y su compositor (buscar con Grep)
- `Documentation~/runtime/SSoT_Composer_Backing_Track.md` («Harmony-carrying anticipation», §7.6, §8), `runtime/SSoT_Composer_Bass_Track.md`
- `Documentation~/research/2026-11-26-wormhole-y-neorriemanniana.md` §6.1, §6.4, §12, §13
- `Documentation~/reference/receta-pruebas-de-oido.md`, `research/2026-11-26-wh1a-pruebas/` (formato de las dos páginas)
- ALWTTT: `Assets/Scripts/Music/Editor/CardBench/CardBenchWindow.cs` (fila y clave de receta nuevas)

## Estado (2026-11-28)

- **Decisiones D1–D7 aprobadas** por Claudio tal cual: `research/2026-11-28-wh1b-pruebas/decisiones.md`.
- **Página de oído A–Z publicada** (26 casos): https://claude.ai/artifact/3Y4m1ydcJByCs5XnS3toXN. Fuente en `research/2026-11-28-wh1b-pruebas/` (`hrplan.js` es el plan en JS que se porta a C#; `python build.py` arma `index.html`).
- **Oído hecho (2026-11-28):** 24 ✓, 1 ~ (F, el acorde largo de «1 + 3», que es de la progresión) y 1 ✗ (S, semicorchea sin batería: se queda como opción, no recomendada, hasta WH-1d). `hrfollow=off` (U) gustó mucho: es un modo de pleno derecho. Lectura en `research/2026-11-28-wh1b-pruebas/resultados-2026-11-28.md`.
- **Código hecho (2026-11-28), sin probar en Unity:**
  - `Runtime/CoreScripts/Composition/HarmonicRhythmPlanner.cs` (puro). Los 26 casos de la página dan los mismos golpes en C# que en JS (`dotnet` + `node`).
  - `Data/HarmonicRhythmSettings.cs`, el bloque `harmonicRhythm` de la carta de acordes y `followHarmonicRhythm` de la de bajo.
  - `GenContext.harmonicRhythm`: lo publica el primer Backing.
  - Los dos sitios de emisión de `ChordTrackComposer` (el plan va después de V4).
  - `BassTrackComposer`: figuras normales y `Phrases`, con `ChordEv.planned` en `BassPhrasePlanner`. Pocket, SelfPocket y los walks avisan en el log y no lo leen.
  - Tests: `Tests/Editor/HarmonicRhythmPlannerTests.cs`.
  - Ajuste de D5: el re-ataque solo parte golpes de **más** de un tiempo, para que PerBeat no se toque (`hrplan.js` igual).
- **Pruebas en el juego listas:** https://claude.ai/artifact/9hRGbActWHm5tbBubDfG3X (19 A/B, con batería). Detalle en `research/2026-11-28-wh1b-pruebas/pruebas-en-el-juego.md`. En ALWTTT: claves del Banco y `WH1b_RitmoArmonicoTool.cs`.
- **Pruebas en el juego hechas (2026-11-28):** 13 ✓, 5 ~ y 1 ✗, aprobadas sin cambios de código. Lectura en `research/2026-11-28-wh1b-pruebas/resultados-juego-2026-11-28.md`.
- **Docs al día (2026-11-28, con el OK de Claudio):** SSoT del backing §8.9 (y `carries_next_harmony` resuelto en §8.6), SSoT del bajo §3.10, `CURRENT_STATE`, `ssot_manifest` y la cola.
- **WH-1b cerrada en el juego.** Falta solo que Claudio corra la suite EditMode y diga el resultado (sin confirmar).
- **Siguiente: WH-1d**, la batería lee el plan (fila en `Sesiones_MidiGenPlay.md`, arranque por escribir): la batería marca el empuje y la nota muerta un tiempo antes (bajo y bombo). Tangentes en la cola: `restrike=bar`, `breath=4` y el bajo en Phrases en el juego.
