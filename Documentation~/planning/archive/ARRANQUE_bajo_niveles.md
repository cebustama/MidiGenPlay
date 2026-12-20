# Arranque · BAJO-NIVELES-1: las notas del bajo que se escapan

Escrito el 2026-12-20 al cerrar MUSICA-2. Planning, no autoridad. Tamaño: corta. Frase: **«continuemos»** desde MidiGenPlay.

## De dónde viene

Claudio, en el gig de MUSICA-2 (canción 2, armonía 3 y eco): prefiere los niveles encendidos, «aunque me da la sensación de que algunas
notas del bajo se escapan». En jazz y bossa, con armonía 3, no chocó nada.

## Paso 0 · Claudio (10 min)

Card Bench ▸ Test battery ▸ Load battery… → `ALWTTT25/Docs/planning/active/niveles-armonicos/bajo-niveles.json` (3 pruebas). Pegar los resultados
y, si se puede, el compás donde se escapa la nota. Los acordes que sonaban: Em9 · D9 (G7) · C9 | Em7♭5 A7 · D9, a 140 BPM.

Preguntarle también, si no lo ha dicho, por dos comprobaciones que quedaron de MUSICA-2 en ALWTTT: que «Quitar prueba y restaurar lo mío»
dejó apagados el mazo y la semilla fijos, y que la pista proyectada enseña el nivel del músico.

Estado al cerrar el 2026-12-20: los tres repos subidos. Leer antes `Sesiones_MidiGenPlay.md` (filas BAJO-NIVELES-1 y SCAT-1) y mirar
`git status` en ALWTTT: la sesión del público por loop (LOOP-TIMERS-1) tenía cambios sin commit.

## Cierre (2026-12-20, noche)

**Cerrada.** Batería repetida tras el arreglo: 1 ✓ · 2 ✓ · 3 ✓; suite en verde (dicho por Claudio). Gig con `bajo-gig.prueba.json`
(mazo fijo, armonía 3 y eco forzados): loops 1 y 2 ✓; en el loop 3 algo sonó raro y se fue con «Acordes tal cual».
El loop 3 calculado con la semilla del gig es `Em9 · A7 | D9 · G7 | Cmaj9 | D9`. En el Banco (`bajo-niveles-2.json`) no se reproduce:
el loop 3 entero ✓, sin bajo ✓ y sin voz ~ («algo raro, no mucho»). Queda como hilo suelto, sin arreglo: si vuelve a oírse,
empezar por el A7 del compás 2 (el «ii–V hacia ♭VII» del nivel 3 en menor) con la voz real de Ziggy.
Comprobado de paso en ALWTTT: los pasos de F5 y «Quitar prueba y restaurar lo mío» funcionan (DEV-PRUEBA-1).

## Resultado de la batería (2026-12-20, noche)

`1 ~ Only the chords · 2 ✓ Only the echo · 3 ~ Both together`. El eco queda descartado: la causa son los acordes del nivel 3.
En esta canción, el nivel 3 mete Em7♭5 y A7 en el compás 6, y Finger Bass (ChordToneWalk) recorría su tríada: tocaba Si♭ y Do♯ contra una
voz en Mi menor. El nivel 2 no trae esos acordes (la 3A sonó bien).

**Arreglo hecho (compila, sin oír):** `ChordEvent.levelAdded` (serializado, oculto, falso en todos los assets) marca los acordes
que añade el nivel. En ellos, el recorrido de fundamental, tercera y quinta toca solo la fundamental y las notas de la tríada que están en la escala
(`BassTrackComposer.InScaleWalkTones`; Em7♭5 → Mi Sol, A7 → La Mi). Sin nivel no hay acordes añadidos: idéntico.
Tests en `BassLevelAddedWalkTests` y una aserción en `ProgressionLevelApplyTests`. El planificador del eco no cambia (paridad intacta).

**Falta:** repetir las pruebas 1 y 3 de la batería. Si siguen en ~, la siguiente hipótesis es la octava sorteada por acorde.

## Qué mirar según el resultado (hipótesis del código, sin confirmar)

| Falla | Causa probable | Dónde | Arreglo propuesto ✦ IA |
| --- | --- | --- | --- |
| Prueba 1 (solo acordes) | Em7♭5 y A7 traen Si♭ y Do♯ mientras la voz canta en Mi menor | `ProgressionLevelArranger` (ii–V hacia VII) | Que el bajo toque solo fundamental y quinta en los acordes de adorno, o pesar menos ese ii–V en menor |
| Prueba 2 (solo eco) | El eco copia la duración de la voz | `BassAnswerPlanner.Answer`, rama Echo | Escuchar más: con los acordes escritos casi no hay cruces |
| Prueba 3, solo B | Una nota del eco sigue sonando cuando entra el acorde de adorno (medio compás) | `BassAnswerPlanner.Answer`: `d = min(n.d, w.we − s)` | Cortar la nota en el cambio de acorde, o repetirla con la nota del nuevo |
| Cualquiera, con saltos | La octava de la fundamental se sortea por acorde; más acordes, más saltos | `BassTrackComposer`, `rng.Next(minOct, maxOct + 1)` | El acorde de adorno hereda la octava del acorde que lo aloja |
| Solo en semidisminuidos | El «−5» del eco es siempre quinta justa y choca con la ♭5 | tablas `L` y `R` de `BassAnswerPlanner` | Usar la quinta del acorde una octava abajo |

## Reglas

- Todo arreglo, idéntico byte a byte sin nivel armónico: hay paridad de 8.100 casos con `answer.js`. Si cambia el planificador, cambiar también el JS.
- Un arreglo por causa confirmada; no las cinco a la vez.

## Hecho cuando

La batería se repite sin ✗, la suite está en verde y Wormus Minor en nivel 3 se juega en un gig sin notas raras.

## Después

SCAT-1 con FIG-VAR (cola).
