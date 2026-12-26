# Arranque · El canto matemático en el motor (CANTO-1 y lo que sigue)

Planning, no autoridad. Se abre con «continuemos».

## Dónde estamos (2026-12-24)

**CANTO-1, la voz sola, cerrada:** gig aprobado y carta «Canto matemático» (Rock, por el math rock) como recompensa de Ziggy. En el motor queda apagada de fábrica (`Figure.Rule`; Melody SSoT §7.3). Suite en verde y batería 5 ✓, 1 ~: `ALWTTT25/Docs/planning/active/canto/resultados-2026-12-24.md`.

- Sin oír: la carta con bases que no sean Pop. La ilustración es la de «Get Up», provisional.

- Toda carta nueva necesita su nombre en `ConceptGlossary_EN/ES`: sin él, el juego enseña el id. El menú de CANTO-1 no lo hacía.

**CUENTA-1, C2 copia la cuenta, cerrada:** suite en verde, batería 5 ✓ y 1 ~, gig PASS, y «Cuenta matemática» (Rock) como recompensa de C2. El bombo hace la cuenta y C2 contesta en la pausa (`RhythmCardConfigSO.followRule`; Rhythm SSoT §3quinquies): `ALWTTT25/Docs/planning/active/canto/resultados-cuenta-2026-12-24.md`.

- Confirmado a oído: el bombo mantiene la cuenta lenta cuando Ziggy corre, y la respuesta es fija.
- Coste, efecto e ilustración son los de «Rock Routine», provisionales.
- **Las dos cartas son de Rock.** Falta oírlas con acordes y bajo de Rock: en los gigs, la base era Pop.

## CANON-1, primera parte: el bajo, programado y sin oír

Compila y pasan las pruebas que no necesitan Unity. Falta la suite, la batería y el gig (ficha «Conito en canon» en «Pendientes por probar»). Autoridad: Bass SSoT §3.14 y Backing SSoT §8.11.

- **Carta:** «Canon matemático» (`conito_canon_matematico`, Rock, de Conito), en borrador; la crea el menú `ALWTTT/Sesiones/CANON-1/1`. Coste, efecto e ilustración son los de «Root Pump», provisionales.
- **El canon:** Conito repite a Ziggy un compás después y Sibi toca la fundamental de cada acorde abajo.
- **«De vez en cuando» (✦ IA, por confirmar):** cualquier bajo contesta en la última pausa con conexión 2, y en todas con conexión 3. Una carta puede pedirlo siempre (`followRule = Answer`); ninguna lo hace todavía. **Esto ya cambia los gigs con «Canto matemático».** Se apaga en `BandConnectionTable`, `bassRuleAnswer`.
- **Sin página de oído previa:** lo aprobado ya estaba en los casos C y F; las variantes nuevas se comparan en la batería.
- Batería: `ALWTTT25/Docs/planning/active/canto/canon-2.json` (9). Gig: `canon-gig.prueba.json`, con acordes de Rock.

## Página de oído del 2026-12-25, contestada el 26

«La banda matemática, segunda parte», con Gastón: https://claude.ai/artifact/9w9Krw2Q1tPezD6jNWYTYt (`research/2026-12-25-banda-regla-2-pruebas/`). Decide la segunda voz, Sibi y cuándo contesta Conito. **Con los resultados, se programan los puntos 3 y 4**, sin esperar a la batería de Unity. Decisiones y choques medidos entre Conito y Sibi: `resultados-2026-12-26.md`, en la misma carpeta.

## Página de oído del 2026-12-26, contestada el mismo día

«La banda matemática, todo junto»: https://claude.ai/artifact/GH9yN45uQJ5hxmCdtg3nGm. Decisiones: `research/2026-12-26-banda-regla-3-pruebas/resultados-2026-12-26.md`.

## CANON-2 y ESCALAS-1: programado entero, sin probar en Unity (2026-12-26)

El motor está en `master` (Bass SSoT §3.14, Backing SSoT §8.12, Melody SSoT §7.3) y ALWTTT ya lo usa: clave de caché, claves del Banco, sílabas de la segunda voz, cartas, baterías y gigs. **Cómo se prueba, en orden:** `ALWTTT25/Docs/planning/active/canto/README.md`.

- **Cartas en borrador** (✦ IA; nombres, coste, efecto e ilustración provisionales): de Sibi, «Espejo matemático», «Cinco Lunas» y «Ondas de cinco notas» (Psychic Waves en bati); de Ziggy, «Voz en canon», «Canto de cinco notas» y «Mano abierta»; de Conito, «Canon matemático».
- **La segunda voz** canta las sílabas de la nota que repite. Sus propias sílabas (no, na, lu) son una casilla de `SingerVoiceDirector`, apagada.
- **Sin hacer:** que «Canto matemático» gire al subir de nivel. Hoy el giro es una carta aparte.
- **Al volver:** si hay resultados, primero esos; después, el final plagal y ENCUENTRO-1.

## También aceptado (2026-12-26)

Final plagal, sin programar: `research/2026-12-26-respuestas-suspiro-y-cinco-de-doce.md`.

## Al abrir

Si hay resultados, primero esos.

Lo que sonó en «La banda en la misma regla» y Claudio aprobó: `research/2026-12-24-banda-regla-pruebas/` (`cases.js` y `resultados-2026-12-24.md`). Leerlo antes de programar.

1. **El bajo en canon**, con Sibi cubriendo los graves.
2. **Conito contesta en la pausa «de vez en cuando»**, según sus cartas, su nivel y el de conexión (pedido de Claudio, 24-dic). Regla propuesta, arriba.
3. **La segunda voz** con momento y sílabas propios (Doble Armonía sobre el canto).
4. **Sibi en espejo.**

Para cada una: qué carta la lleva y de quién (✦ IA propone, Claudio decide). El molde es CUENTA-1: un planificador puro apagado de fábrica, clave en el Banco, clave de caché en `SongConfigBuilder`, borrador por menú, batería y gig. **El menú que crea la carta va antes que la suite:** `DevTestSetupTests` falla si un gig nombra una carta que no existe.

## La pregunta del loop, contestada leyendo el código

**¿Puede la regla seguir donde iba al pasar de un loop al siguiente?** Hoy no: con las mismas cartas, ALWTTT repite el loop ya compuesto. Se puede hacer por el camino que ya usan los adornos de los acordes (`HarmonicLevelSettings.lapOffset`): `CompositionSession` conoce el número de loop y si es el último (`_loopsRemainingForPart <= 1`) antes de componer. Harían falta tres cosas: un campo en `PartConfig`, que entre en la clave de la caché de la parte (como `harmonicKey`) y que entre en la clave de la pista de melodía (`SongConfigBuilder`).

**ENCUENTRO-1 no lo necesita** (✦ IA): sus cuentas se colocan hacia atrás desde el último compás, así que caben dentro del último loop. Le basta con saber que es el último. Ojo: si la canción se alarga, ese loop deja de serlo.

## Orden propuesto (✦ IA)

1. **CUENTA-1 (cerrada):** C2 copia la cuenta con el bombo (`MelodyFigurePlanner.RuleCount`) y contesta en la pausa (1,5 tiempos al final de cada frase).
2. **CANON-1:** el bajo (programado, por oír); la segunda voz con momento y sílabas propios; Sibi en espejo.
3. **ENCUENTRO-1:** la meta, y el cierre del Finisher.

La carta de velocidad (cada vez que se juega sube un escalón) necesita que ALWTTT cuente las veces; en el motor es `ruleBurst` 0, 2, 3, 4.

## De la batería, sin programar

- **Otros saltos** (pregunta de Claudio). Con la octava como tope, en una escala de siete notas las quintas son las cuartas al revés y las sextas, las terceras al revés: ya suenan en la segunda frase, con la vuelta. Lo nuevo de verdad (✦ IA): dos saltos que se alternan (tercera y cuarta), un salto que crece (1, 2, 3, 4…) y la misma regla en una pentatónica. Página de oído antes de programar.
- **El bajo quieto cuando el acorde se repite** (caso 1): `BassLinePlanner.Move` cobra 0 por repetir nota sobre el mismo acorde. Propuesta (✦ IA): en el segundo compás, bajar a otra nota del acorde. Cambia Ballad Hold, ya aprobada: oír antes y después.

Las reglas exactas que oyó Claudio están en los `cases.js` y `resultados-2026-12-24.md` de `research/2026-12-24-*regla*-pruebas` y `-espejo-pruebas`. En la cola, aparte: GIROS-1, TEMA-1, ESPEJO-1 («Wormhole»), DISTANCIA-0 y CAPAS-MATE-1.
