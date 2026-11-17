# Arranque: BATERÍA-SOLO-1, el solo de batería del Finisher de C2

Sesión de MidiGenPlay con su consumidor en ALWTTT. Va **antes de la demo**: plan DEMO-1211, fila 5b, después de CARTAS-ARTE-1 (decisión de Claudio en ECON-2, 2026-11-14). La fila de la cola está en `Sesiones_MidiGenPlay.md`. Es planificación, no autoridad. Escrito el 2026-11-16 desde ALWTTT.

## Pegar en la sesión nueva

```
Mode: IMPLEMENTATION. BATERÍA-SOLO-1 — un solo de batería («break») para el loop
final de los Finisher de C2 (MidiGenPlay + consumidor en ALWTTT).

Leer primero:
- MidiGenPlay/Documentation~/planning/active/ARRANQUE_bateria_solo.md (este arranque)
- MidiGenPlay: Runtime/CoreScripts/Composition/DrumFillPlanner.cs (fills de
  biblioteca y procedurales, crash después, accentContrast, todo por hash de
  fillSeed y compás), RhythmCardConfigSO.cs (fillEveryNMeasures,
  lastMeasuresAsFill, fillPalette, proceduralFillWeight, crashAfterFill,
  accentContrast), RhythmTrackComposer (ComposeFromGrid y la rama de fills),
  AccentDeriver (el canal de acentos que el bajo escucha)
- MidiGenPlay: SSoT de fills y acentos (MGP-DRUM-FILL-1, MGP-DRUM-ACCENT-1) y la
  biblioteca de Music Lab en research/2026-11-12_biblioteca_fills_music_lab.md
- ALWTTT (solo lectura salvo el consumidor): Assets/Scripts/Music/CompositionSession.cs,
  PlaySinglePartLoop (~l. 1484): rama «no puede solear» → spotlightKeys, y el duck
  con breakDuck01 (~l. 1870); TryInjectBonusSoloTrack (modelo de inyección por
  render); ALWTTT.Data.InspirationRules (finisherSolo, breakDuck01,
  extraSoloistVolume01)
- ALWTTT: Docs/reference/taller-bateria/README.md (la vista «Parte con fills» copia el
  motor de fills como objeto FX: si cambia el motor, hay que cambiar las tres copias)

Contexto: ECON-2 (ALWTTT 3f527b5) hizo que cada Finisher ponga a su músico a solear en un
loop final. C2 es la batería y no tiene instrumento melódico, así que hoy su
loop final reproduce la parte cacheada con sus pistas a 1 y el resto agachado a
breakDuck01. Suena más fuerte, pero toca lo mismo. Los fills existen desde el
12-nov (opt-in, byte-idénticos apagados) y solo los usan las cartas TEST. Ninguna
carta del mazo los tiene encendidos todavía; eso es MUSICA-1.

Construir:
1. En MidiGenPlay, una forma de pedir «esta pista de ritmo, en modo solo» para un
   render, determinista por semilla:
   - más fills (en todos o casi todos los compases, más largos, empezando antes en
     el compás);
   - variantes procedurales con toms y redobles, y una cadencia al final (el último
     compás termina en un golpe con crash);
   - más contraste de acentos.
   Apagado = byte-idéntico (suite en verde).
2. En ALWTTT, la rama «no puede solear» de PlaySinglePartLoop: en vez de solo subir
   el volumen, re-renderiza ese loop con la pista de C2 en modo solo (con alcance de
   render, como TryInjectBonusSoloTrack: no toca el modelo) y mantiene el duck del
   break. Log con etiqueta [BATERIA-SOLO] (semilla, compases con fill, variante).
3. Si cabe: «▶ Solo» en el Banco de cartas para oírlo sin jugar, y la vista en el
   Taller de batería (parte con fills, casilla «Solo») con paridad.

Al empezar: /buscar-referencias --all (drum solo, drum break, trading fours,
stop-time, fills, breakbeat).

Abiertas (formato D antes de construir):
- D1 (contrato): ¿cómo se pide el solo?
  A: un flag de render en la pista Rhythm (sin rol ni canal nuevos, para no chocar
     con el MusicianTrackKey de C2).
  B: un rol nuevo.
  C: un RhythmCardConfigSO «solo» aparte que ALWTTT inyecta.
  Recomendado: A o C, nunca B antes de la demo.
- D2 (contenido): ¿qué toca el solo?
  A: groove + fills en todos los compases.
  B: fills encadenados (sin groove), y vuelta al groove en el último compás.
  C: «trading»: compás de groove y compás de fill alternados.
  Se decide de oído, con una hoja A/B.
- D3 (la banda): ¿qué hace el resto durante el solo?
  A: agachada, como hoy (breakDuck01).
  B: stop-time: la banda calla y solo golpea en los acentos del 1.
  B es más vistoso, pero toca a todos los compositores: probablemente después de
  la demo.
- D4: ¿lo usan solo los Finisher de C2 o también una carta de batería normal en el
  último loop?

Restricciones:
- MidiGenPlay: opt-in y byte-idéntico apagado. RNG solo por hash (el ctx.rng
  intacto). Suite en verde (la corre Claudio).
- ALWTTT: no editar el paquete desde ALWTTT; nunca escribir .meta; el Big Num y la
  ★ no cambian (es solo sonido).
- Commits locales; push solo con OK de Claudio.

DoD:
- Jugando un Finisher de C2 (Redoble Final), el loop final suena a solo de batería,
  distinto del loop normal y con un cierre claro (oído por Claudio).
- La misma semilla da el mismo solo.
- Apagado, todo igual que antes.
- Smokes con su log; SSoT de fills al día; fila de la cola marcada; arranque
  archivado y el de la siguiente sesión escrito.
```

## Después

MUSICA-1 en ALWTTT: encender fills, acentos y el bajo por frases en las cartas del mazo, carta a carta y de oído, antes del 27-nov.

## Estado al 2026-11-17: construida, falta el oído

Decisiones: D1 = A, D2 = las tres formas como perilla (B por defecto), D3 = A, D4 = solo los Finisher de C2 (Claudio dio las referencias: Bonham «Moby Dick», Keith Moon «Bargain», Gabriel Parra «La Poderosa Muerte», Buddy Rich, el final de *Whiplash*, beat industrial a lo NIN). Contrato y caracteres en `runtime/SSoT_Composer_Rhythm_Track.md` §3ter.1.

**Smokes (Claudio):**
0. Suite EditMode: 10 tests nuevos `Solo_*` y `Compose_Solo_*` en `DrumFillAndAccentTests`; los de fills de siempre siguen en verde.
1. Banco de cartas: misma semilla, columna A sin solo y B con «Solo de batería» (Encadenados, Semilla). ▶ las dos. Luego, B con cada carácter (Toms 3, Cascada, Rudim., Rituales, Máquina) y cada forma. Es la hoja A/B de D2.
2. Gig: jugar Redoble Final. En el loop final, la consola dice `[BATERIA-SOLO] Pedido: …` (ALWTTT) y `[BATERIA-SOLO] part=… | V… …` (paquete). Tiene que sonar a solo, con un cierre claro, y el loop siguiente vuelve a la normalidad.
3. Semilla fijada (GigDevSettings): repetir el 2 y comprobar que la línea `[BATERIA-SOLO]` y el sonido son iguales.
4. F12 ▸ Inspiración ▸ apagar «Solo de batería»: el break es como antes (solo volumen).

Dudas para el oído: ¿la cadencia en el último pulso deja demasiado hueco antes del loop siguiente? ¿«Máquina» pide un kit electrónico? Hoy usa el kit del músico; el kit es una idea para después de la demo.

Después: paridad en el Taller de batería (casilla «Solo» en «Parte con fills»; las tres copias del motor) y archivar este arranque.
