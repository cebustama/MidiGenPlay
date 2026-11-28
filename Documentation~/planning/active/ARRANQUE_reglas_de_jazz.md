# Arranque · JAZZ-1: las reglas de progresión de jazz

Preparado el 2026-11-28 en Music Lab (paso 0 de los standards de jazz: `Music Lab/Repertorio/standards-jazz/paso0-triaje.md`). **Sin fecha.** No reordena la cola: manda la regla de `Sesiones_MidiGenPlay.md` y decide Claudio.

**Lugar propuesto en la cola (✦ IA, sin aplicar):** después de la demo del 11-dic, **después de WH-1b y de V7**, y **junto a V3** (niveles armónicos en el motor), porque las dos tocan el mismo sitio: lo que pasa con la progresión después de elegirla. Si V3 va antes, JAZZ-1 se monta sobre su arreglista; si no, JAZZ-1 deja el hueco para que V3 lo use. Mejor si antes se ha cerrado el lote J1 de Music Lab, que da respaldo a las reglas R5 y R10b.

## Pegar en la sesión nueva

```
<attached_material>
- MidiGenPlay/Documentation~/planning/active/ARRANQUE_reglas_de_jazz.md — este arranque; el catálogo de reglas de abajo es la entrada de la sesión (planning, no autoridad).
- MidiGenPlay/Documentation~/planning/active/Sesiones_MidiGenPlay.md — la cola y su regla (manda sobre el orden).
- Music Lab/Repertorio/standards-jazz/paso0-triaje.md — el triaje de los 34 standards: de dónde sale cada regla y su respaldo.
- Music Lab/Biblioteca/indice.md y Music Lab/Biblioteca/FORMATO.md — las fichas con barras que sirven de casos de prueba (autoridad sobre cada canción).
- Music Lab/recursos-armonicos.md — las casillas y sus casos (autoridad sobre qué recurso está validado).
- Código a leer, no a pegar: Runtime/CoreScripts/Composition/ChordProgressionRequality.cs, RomanProgressionParser.cs, ChordProgressionRuntimeImporter.cs, Data/ChordGenreVocabularySO.cs, Data/ChordProgressionPaletteSO.cs, LinePlanner.cs, JazzWalkPlanner.cs, MusicTheory/MusicTheory.ChordQuality.cs.
</attached_material>

<baseline>
Workstream: MidiGenPlay · JAZZ-1, reglas de progresión de jazz (estilo jazz hecho de piezas combinables).
Phase/milestone: primera sesión del frente. Va después de la demo de ALWTTT (11-dic) y, según la propuesta, después de WH-1b y V7, junto a V3.

Accepted as true (verified):
- WH-1a (planificador de líneas, LinePlanner, VoiceLeadingConfig.lineMode) está hecha — evidencia: commit 46e5749 y Sesiones_MidiGenPlay.md (2026-11-27).
- WH-1b tiene sus decisiones D1–D7 aprobadas y una página de oído publicada, sin código todavía — evidencia: commit 8ca772b y ARRANQUE_ritmo_armonico.md §Estado (2026-11-28).
- El alfabeto de calidades del motor es: Major, Minor, Diminished, Augmented, Major7, Minor7, Dominant7, HalfDiminished7, Diminished7, Sus2, Sus4, Major6, Minor6, Dominant7sus4, Dominant9, Major9, Minor9, Minor11 — evidencia: enum ChordQuality en MusicTheory.ChordQuality.cs (leído el 2026-11-28). No hay m(maj7), maj7♯11, 7♯11, 7♭9, 7♯9 ni 7alt.
- JazzWalkPlanner existe y lo usa BassTrackComposer — evidencia: grep del 2026-11-28.
- No existe en C# ningún ProgressionLevelArranger ni HarmonicLevelProfileSO (V3 sin hacer) — evidencia: grep del 2026-11-28.
- Las fichas de la Biblioteca citadas abajo existen y pasan el validador — evidencia: Music Lab/Biblioteca/indice.md (lote 1, 2026-11-11, respaldo «Confirmado»).

Carried forward UNVERIFIED (re-check before relying on):
- Dónde se elige hoy la progresión procedural (ChordGenreVocabularySO + ChordProgressionRequality + paletas): no se leyó el flujo entero, solo los nombres de archivo.
- Si los compases de cada regla (abajo) coinciden con las fichas: se citan de memoria del triaje; abrir cada ficha antes de usarla como oro.
- Si el parser Roman acepta ♭VII7, ♭II7 y ♯I°7 tal cual: no se comprobó.
- Todo lo del triaje de Music Lab es [I] o [C, vídeo]: nada está verificado de partitura salvo lo que ya está en la Biblioteca.

Explicitly NOT done / out of scope:
- No hay código de jazz. No se tocó el generador.
- Los seis temas del examen de agente-armonia (Autumn Leaves, All the Things You Are, Blue Bossa, Take the A Train, Giant Steps, Stella by Starlight) no tienen cifrado en ningún archivo y no deben tenerlo: aquí solo sirven de prueba de oído, generando con la regla y escuchando, nunca como oro escrito.
- Ni melodía, ni ritmo, ni bajo nuevos en esta sesión (ver «dónde encaja», como notas para después).
</baseline>

<open_items>
Unresolved decisions (no implementar más allá sin resolverlas):
- D1 · Forma de las reglas. A: reescrituras sobre una progresión base (insertar el ii antes del V, cambiar V por ♭II7, cambiar V por la backdoor, VI7 por ♯I°7), como hace un reharmonizador. B: plantillas de progresión enteras por estilo. Propuesta: A, porque se combina con todo lo que ya genera el motor y es lo que pide la idea de Claudio («piezas combinables»).
- D2 · Dónde viven. A: un paso nuevo después de ChordProgressionRequality, opt-in por carta. B: dentro del arreglista de V3. Propuesta: A, con la firma pensada para que V3 lo llame después.
- D3 · Superficie. Un asset de reglas (lista ponderada, con nivel N1–N4 por regla) en la carta de acordes, o un campo en el vocabulario de género. Propuesta: asset aparte, enlazado desde la carta.
- D4 · Calidades que faltan (m(maj7), maj7♯11, 7♯11, 7alt). A: añadirlas a ChordQuality ahora. B: reducir (♭VII7♯11 → Dominant7, m(maj7) → Minor) y anotar. Propuesta: B en JAZZ-1, A en una sesión propia con paridad del taller.
Known bugs / risks:
- El alfabeto reducido hace que Solar y Blue in Green suenen reducidos (aviso del lote 1 de Music Lab, sin resolver).
- Las reglas sin dos casos en la Biblioteca (R5, R10b, R12, R13) pueden sonar mal sin que haya un oro contra el que comparar: van apagadas por defecto.
</open_items>

<task>
Current objective: que el motor pueda aplicar, opt-in, las reglas de jazz con respaldo de la Biblioteca (R1–R4, R6–R9) a una progresión, de forma determinista, y que se oigan.

Catálogo de reglas (nombre · grados · cuándo · efecto en llano · respaldo):
- R1 · ii–V a cualquier grado · antes de un acorde destino X (ii, iii, IV, V, vi): iim7 de X + V7 de X; si X es menor, el ii es m7♭5 · X suena por un instante como casa · Biblioteca: jazz/all-of-me.md, jazz/there-will-never-be-another-you.md, jazz/satin-doll.md, jazz/misty.md. Oído: Autumn Leaves, It Could Happen to You (candidato).
- R2 · ii–V–I por tonos · tres centros que bajan un tono, cada uno con su ii–V–I · cambio de tonalidad sin costura · jazz/solar.md, jazz/tune-up.md. Oído: Cherokee, How High the Moon (candidatos).
- R3 · Pivote «I mayor → ii menor de la siguiente» · la tónica recién alcanzada se vuelve m7 y es el ii del siguiente centro · jazz/tune-up.md, jazz/solar.md, jazz/wave.md. Oído: All the Things You Are.
- R4 · Backdoor · ivm7 – ♭VII7 → Imaj7 en lugar de ii–V–I · llegar sin sensible, suave · jazz/misty.md, jazz/there-will-never-be-another-you.md. Oído: Stella.
- R5 · ii–V menor que abre a mayor · iiø7 – V7 → Imaj7 · promete tristeza y abre a luz · sin Biblioteca todavía (lote J1: Alone Together, What Is This Thing Called Love?): apagada por defecto.
- R6 · IV → iv · el IV seguido del iv menor (o iv6) antes de volver al I · una nube que cruza · jazz/all-of-me.md, jazz/misty.md, jazz/wave.md, jazz/there-will-never-be-another-you.md.
- R7 · Disminuido de paso · ♯I°7 en lugar del VI7 entre I y ii; ♯IV°7 entre IV y I/V · el bajo sube por semitonos · jazz/billies-bounce.md, jazz/wave.md (variantes). Oído: Have You Met Miss Jones? (candidato).
- R8 · Sustituto de tritono · V7 → ♭II7 (con o sin su ii) · el bajo baja un semitono en vez de saltar · jazz/satin-doll.md, jazz/wave.md, jazz/footprints.md.
- R9 · Rhythm changes · A: I–vi–ii–V y iii–vi–ii–V; puente: cadena de dominantes por quintas (III7–VI7–II7–V7) · el motor de cientos de temas · jazz/oleo.md.
- R10 · ♭VI7 de color · ♭VI7 antes del V7 o del i · cae desde medio tono arriba · jazz/cantaloupe-island.md, jazz/blue-in-green.md. R10b (♭VII7 tras el I, Days of Wine and Roses): apagada, sin Biblioteca.
- R11 · Vamp modal · un acorde 8–16 compases, escala dórica; el puente medio tono arriba · jazz/so-what.md, jazz/cantaloupe-island.md, jazz/footprints.md.
- R12 · Ciclo de terceras mayores · tres centros a distancia de 3.ª mayor unidos por V7 · sin Biblioteca (candidato: Have You Met Miss Jones?) · Oído: Giant Steps. Apagada.
- R13 · A Train changes · I – II7 – iim7 – V7 – I · sin Biblioteca (Ipanema tiene análisis con partitura; su ficha va en el lote J2) · Oído: Take the A Train. Apagada.

Dónde encaja cada regla en lo que ya existe (notas para después; esta sesión solo hace el paso de reglas):
- Generador de progresiones / V3: R1–R10 son reescrituras de la progresión; su sitio natural es después de ChordProgressionRequality, y V3 podría elegirlas por nivel.
- WH-1b (ritmo armónico): R1, R2, R4 y R8 meten dos acordes por compás; R11 es lo contrario (un acorde por 8–16). El plan de WH-1b tiene que poder leer «dos por compás» sin romper la anticipación.
- WH-1a (LinePlanner): las cadenas de R1 y R2 son la prueba natural de las notas guía (la 7.ª baja un semitono a la 3.ª del siguiente).
- JazzWalkPlanner (bajo): R7 y R8 piden que el bajo caminante apunte a la fundamental nueva por semitono.
- V7 (melodía): R11 pide la escala por acorde (dórico) en vez de la tríada.
- Patrones de ritmo: bossa (Wave; oído Blue Bossa), latino recto (Song for My Father), 6/8 (All Blues), 6/4 (Footprints), swing muy rápido (Cherokee, por encima de los 220 del rango VeryFast propuesto).

Must not be redone: el triaje de los 34 temas y el origen de cada regla (están en paso0-triaje.md); las decisiones D1–D7 de WH-1b.
Constraints: opt-in y byte-idéntico apagado (regla de la tanda); determinista con la semilla de la canción; ningún cifrado de los seis temas del examen en código, tests ni documentos; solo cuentan como oro las fichas de la Biblioteca.

Deliverable: (1) decisiones D1–D4 presentadas y resueltas por Claudio antes del código; (2) el paso de reglas para R1–R4 y R6–R9 (R5, R10–R13 declaradas y apagadas); (3) tests EditMode: apagado = byte-idéntico; cada regla produce los grados esperados sobre una progresión base; con R1–R4 y R6–R9 encendidas, al menos una ficha de la Biblioteca por regla queda reproducida en los compases que la usan; (4) una página de oído A/B (base frente a regla) para Claudio; (5) la fila en Sesiones_MidiGenPlay.md.
DoD: suite en verde; apagado byte-idéntico; página de oído publicada y escuchada por Claudio, con sus resultados guardados; ninguna regla sin respaldo encendida por defecto.
</task>

<startup_ritual>
Before doing anything else:
1. Review Sesiones_MidiGenPlay.md (¿toca MidiGenPlay esta semana? ¿WH-1b y V7 están hechas? ¿V3 va antes?), git log -10 de MidiGenPlay y Music Lab/Repertorio/standards-jazz/paso0-triaje.md (¿qué lotes de la Biblioteca se han cerrado desde el 2026-11-28?).
2. Re-verify every item in the UNVERIFIED list (el flujo de elección de progresión, los compases citados, lo que acepta el parser); report results before proceeding.
3. Run la suite EditMode de MidiGenPlay y anota el recuento de verde de partida.
4. Confirm your understanding of the baseline in ≤5 lines, then present D1–D4.
Do not start implementing before steps 1–3 are done and reported.
</startup_ritual>
```

## Archivos mínimos

1. Este arranque.
2. `Sesiones_MidiGenPlay.md`.
3. `Music Lab/Repertorio/standards-jazz/paso0-triaje.md`.
4. `Music Lab/Biblioteca/indice.md` y las fichas citadas en R1–R11.
5. `ChordProgressionRequality.cs`, `RomanProgressionParser.cs`, `MusicTheory.ChordQuality.cs`, `Data/ChordGenreVocabularySO.cs`.

**Hueco:** no hay archivo de estado de JAZZ-1 todavía; crearlo al cerrar su primera sesión.

**Lote J1 cerrado (2026-11-28, Music Lab):** **R5** ya tiene dos fichas en la Biblioteca (`jazz/alone-together.md`, `jazz/what-is-this-thing-called-love.md`), así que cumple el criterio de dos casos y podría encenderse por defecto si Claudio aprueba la casilla nueva en `recursos-armonicos.md`. **R10b** tiene un caso (`jazz/days-of-wine-and-roses.md`, `Fmaj7 → E♭7`, cc. 1–2): sigue apagada. La **backdoor** suma `jazz/just-friends.md` y `jazz/yardbird-suite.md` (4 casos).

**Decidido (2026-11-28, Claudio aprueba la casilla en Music Lab):** la casilla «ii–V menor → mayor» está en ① con dos casos, así que **R5 puede ir encendida por defecto** como R1–R4 y R6–R9. R10b sigue apagada (el ♭VII prestado está en ② con un caso).
