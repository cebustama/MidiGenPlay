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
- Batería: `ALWTTT25/Docs/planning/active/canto/canon-1.json` (6). Gig: `canon-gig.prueba.json`, con acordes de Rock.

## Página de oído del 2026-12-25, contestada el 26

«La banda matemática, segunda parte», con Gastón: https://claude.ai/artifact/9w9Krw2Q1tPezD6jNWYTYt (`research/2026-12-25-banda-regla-2-pruebas/`). Decide la segunda voz, Sibi y cuándo contesta Conito. **Con los resultados, se programan los puntos 3 y 4**, sin esperar a la batería de Unity. Decisiones y choques medidos entre Conito y Sibi: `resultados-2026-12-26.md`, en la misma carpeta.

## Página de oído del 2026-12-26, contestada el mismo día

«La banda matemática, todo junto»: https://claude.ai/artifact/GH9yN45uQJ5hxmCdtg3nGm. Decisiones: `research/2026-12-26-banda-regla-3-pruebas/resultados-2026-12-26.md`.

## CANON-1, segunda parte (MGP-BASS-RULE-2): motor programado, falta el juego

Puntos 3 y 4, en la rama `banda-regla-motor`, sin fusionar. Autoridad: Bass SSoT §3.14 (con la regla de registros) y Backing SSoT §8.12.

**En el motor:** Conito una octava arriba y sin choques, de fábrica; segunda voz en canon (`HarmonyCardConfigSO.ruleCanon`); entradas cada compás o medio (`ruleEntry`, `canonEntry`); espejo de Sibi (`BackingCardConfigSO.ruleMirror`: desde el principio, el compás 2 o la mitad); y con conexión 2 cualquier bajo contesta en todas las pausas.

**Falta en ALWTTT**, cuando `SongConfigBuilder` y `CardBenchModel` no tengan cambios de otra sesión:

1. Clave de caché (`RuleSegment`): la segunda voz en canon y el espejo dependen de la voz; el bajo, además, de la entrada de la segunda voz. Sin esto, un loop puede sonar con la versión anterior.
2. Claves del Banco: `avoid=`, `entry=`, `mirror=` y `canon=` de la segunda voz.
3. Sílabas propias de la segunda voz (no, na, lu) como opción; de fábrica, las mismas. Comprobar qué sílabas canta hoy la segunda voz cuando entra más tarde.
4. Cartas (✦ IA propone): «Canon matemático» de Conito; una copia de «Doble Armonía» en canon, de Ziggy; una de acordes con espejo, de Sibi. Orden: acordes de Sibi, «Canto matemático», la segunda voz y Conito al final.
5. Batería ampliada: octava y notas corregidas juntas, espejo en el compás 2 frente a la mitad (la idea de Claudio, sin oír) y entradas de medio compás.

**ESCALAS-1, motor programado en la misma rama** (Melody SSoT §7.3): `figureSettings.scale` = Bati, Tizita o Ambassel, y `ruleSpin` (el canto matemático gira). Si el modo de la parte no tiene esa escala, Ziggy canta las siete notas. Falta en ALWTTT: claves del Banco (`scale=`, `spin=`), comprobar que entran en la clave de caché, y las cartas.

Cartas (✦ IA propone): bati como variación de una melodía de Ziggy ya existente, sobre acordes mayores de Sibi o Wormus; «Canto matemático» gana bati al jugarse sobre esos acordes y el giro al subir de nivel. En la batería: siete notas frente a bati, igual frente a girando, y bati menor (es la pentatónica menor).

## También aceptado (2026-12-26)

Final plagal (sin programar) y escalas de cinco notas para la voz (ESCALAS-1, arriba), con «Cinco Lunas» y bati en Psychic Waves del lado de ALWTTT: `research/2026-12-26-respuestas-suspiro-y-cinco-de-doce.md`.

## Al abrir

Si hay resultados del bajo, primero esos. Después, la parte de ALWTTT de los puntos 3 y 4, arriba.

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
