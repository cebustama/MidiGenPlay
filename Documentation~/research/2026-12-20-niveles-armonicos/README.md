# Niveles armónicos en el motor (V3, MGP-HARM-LEVEL-1) · 2026-12-20

Investigación y registro de sesión; no es autoridad. El estado vigente está en `CURRENT_STATE.md`.

## Qué se hizo

- **`ProgressionLevelArranger`** (`Runtime/CoreScripts/Composition/`): port 1:1 de `arrange()` del taller armónico (`ALWTTT25/Docs/reference/taller-armonia/template.html`, la versión con semillas y P6). Es puro: sin Unity y sin `System.Random`.
- **`ProgressionLevelApply`**: el lado de Unity. Aplica el nivel al clon de la progresión, después de `ChordProgressionRequality`, en los dos sitios donde se publica (el compositor de acordes y la siembra del orquestador). El bajo y la melodía leen los acordes ya arreglados.
- **`HarmonicLevelSettings`** en `SongConfig.PartConfig.HarmonicLevel`: lo pone el anfitrión en cada render. Nulo o intensidad 0 = la progresión tal cual.
- **`HarmonicLevelProfileSO`**: las perillas de los niveles 2 y 3 como asset. Un asset nuevo trae las de fábrica.
- **En ALWTTT, solo el Banco de cartas:** fila «Harmonic level» y clave de receta `bench harm=0..6 lap=N harmseed=on|off`. El gig todavía no lo usa.

## La escalera de intensidad (la del taller, D14 = A)

| Intensidad | Qué hace |
| --- | --- |
| 0 | Tal cual (nivel 1). |
| 1 | Solo color: séptimas, sin acordes nuevos. |
| 2 | Nivel 2 de fábrica: séptimas y un adorno por vuelta desde la vuelta 2 (dominante secundaria, sus4, remate simple). |
| 3 | Nivel 3 de fábrica: novenas, ii–V, iv prestado, disminuido de paso, ♭VImaj7, dos adornos por vuelta. |
| 4 | Nivel 3 desde la vuelta 1. |
| 5 | Hasta tres adornos por vuelta. |
| 6 | Exagerado: un adorno en cada hueco que quepa. |

## Paridad (comprobada con `dotnet`, no en Unity)

`paridad/`: `node casos.js` vuelca las entradas del catálogo del taller; `dotnet test` compila el `ProgressionLevelArranger.cs` real y compara.

| Prueba | Casos | Resultado |
| --- | --- | --- |
| `oro-v6.json` (sin semilla) y `oro-v6-semillas.json` (semillas 1, 7, 42, 2026), perillas de fábrica | 792 + 2.112 | idéntico |
| `oro-v4.json` y `oro-v5.json`, con las perillas anteriores a la v6 (`Legacy`) | 792 + 2.112 | idéntico |
| Escalera de intensidad 0–6, generada con el mismo `arrange()` | 924 | idéntico |
| Perillas sueltas (cromático, remate fiel, tríadas, deslizado, iiV, acorde nuevo, sin «respetar la bajada»…) | 660 | idéntico |

Además, 16 tests puros (`Tests/Editor/ProgressionLevelArrangerTests.cs`) corren en el mismo arnés: líneas de oro fijadas, reglas que se cumplen en 1.500 progresiones al azar (los acordes escritos no se quitan ni se mueven, la vuelta dura lo mismo), semilla determinista y rejilla del motor sin huecos. Si se altera un peso de P6, la paridad falla (comprobado).

**En Unity:** compila y la suite pasa, también después de la regla v6 (Claudio, 20-dic).

## Decisiones tomadas en la sesión (revisables)

| Id | Decisión | Por qué |
| --- | --- | --- |
| D-HL-1 | El núcleo es puro y tiene sus propios enums (`Q`, `Mode`), en el mismo orden que `ChordQuality` y `Tonality`. Un test lo fija. | Se puede probar con `dotnet` contra los oros, como el planificador de melodías. |
| D-HL-2 | **`lapOffset` y `turnaround`**, que el taller no tiene. Con 0 y `true` es el taller exacto. | En ALWTTT un loop tiene 8 compases y 56 de las 72 progresiones también: cada render es una sola vuelta. Sin esto, «adornos desde la vuelta 2» no se cumpliría nunca. El anfitrión pasa su índice de loop. Un test fija que vuelta a vuelta sale lo mismo que todas juntas. |
| D-HL-3 | El resultado lleva las vueltas escritas una tras otra (`Measures` × vueltas) y una marca en memoria (`harmonicLevelApplied`) para no arreglarlo dos veces. | Los consumidores ya saben leer una progresión más larga; no hubo que tocarlos. |
| D-HL-4 | Los adornos ocupan medio compás, o un compás entero en 3/4. En compases de 5, 7 y 9 tiempos no se hace nada. | Es lo que el taller oyó. Lo demás no está oído. |
| D-HL-5 | Un acorde que el nivel no toca conserva su escritura, su velocidad y su marca de diatónico. Uno añadido o recoloreado es diatónico solo si todas sus notas están en la escala. | La melodía ajusta sus notas a los acordes no diatónicos. |
| D-HL-6 | `Minor11`, que el taller no conoce, pasa sin cambios y cuenta como menor. | No inventar reglas sin oído. |
| D-HL-7 | La semilla del nivel es un hash propio; no gasta el `rng` de la canción. | Encender el nivel no cambia ningún otro sorteo. |
| D-HL-8 | Los pesos de P6 quedan fijos en el código, no en el perfil. | Recorte de alcance; pasarlos al asset es fácil si un estilo los necesita. |
| D-HL-9 | **v6, «respetar la bajada»** (`protegeDescenso`, encendida de fábrica) y `sus4` también en el nivel 3. Hecha primero en el taller, con oros nuevos, y luego aquí. | Prueba 6 de la batería, ✗ de Claudio: «si lo que buscamos es cadencia andaluza, el adorno en el segundo acorde sí choca». Los adornos que no cambian la fundamental siguen entrando. |

## Oído en el juego (20-dic)

NIVELES-ARMONICOS-1: **7 ✓ y 1 ✗**; notas de Claudio en `ALWTTT25/Docs/planning/active/niveles-armonicos/niveles-1.resultados.md`. Lo que más pesa para lo que viene: el sus4 «funciona excelente» y pide más adornos de ese tipo, variados compás a compás; el nivel 3 sobre Cincuentas «suena hasta city pop»; el escalón 6 no le pareció exagerado.

## Riesgos que la batería debe mirar

- **Choques de la melodía y el bajo.** Los señaló la captura de los acordes aburridos (`research/2026-12-capturas.md`, 20-dic): la melodía por figura se apoya en la tríada de la escala en los tiempos 1 y 3, y el bajo usa siempre quinta justa. Con sus4, disminuidos y dominantes secundarias puede oírse. Prueba 3 de la batería.
- **La parte se repite con el mismo MIDI.** Si un anfitrión repite la parte sin volver a renderizar, todas las repeticiones llevan el mismo adorno.

## Cómo oírlo

Card Bench ▸ Test battery ▸ Load battery… → `ALWTTT25/Docs/planning/active/niveles-armonicos/niveles-1.json` (8 pruebas, oídas) y `niveles-2.json` (3 pruebas de la regla v6: 2 ✓ y 1 ~, aprobada). Recetas sueltas en la misma carpeta.

## Lo que queda

1. Hecho el 20-dic: `niveles-2.json` oída y la suite repetida en verde. V3 queda cerrada en el motor.
2. **ALWTTT (MUSICA-2, siguiente tras TIEMPO-MUERTO-1):** que el gig ponga el nivel (del músico o de la carta) y el índice de loop. Arranque: `ALWTTT25/Docs/planning/active/niveles-armonicos/ARRANQUE_niveles_en_el_gig.md`.
3. Lo que venga del oído: sus entre acordes sin notas comunes y línea cromática (la captura), menú de movimientos de MODO-RELATIVO-2 y reglas de JAZZ-1 como perillas nuevas. Cada una pasa primero por el taller y su oro.
