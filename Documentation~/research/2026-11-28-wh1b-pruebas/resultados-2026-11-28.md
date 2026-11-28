# WH-1b · Resultados de la página de oído (2026-11-28)

Página: https://claude.ai/artifact/3Y4m1ydcJByCs5XnS3toXN · Decisiones: [decisiones.md](decisiones.md)

## Bloque tal cual

```
WH1B-PRUEBAS
A ✓ Cm11 ↔ D♭m11 (semitono) — Si, pero si la batería no acompaña, no funciona igual de bien.
B ✓ Cm11 ↔ E♭m11 (tercera menor) — Igual, funciona pero la batería tendría que acompañar para el efecto completo.
C ✓ C–G–Am–F — Funciona muy bien.
D ✓ Dm7–G7–Cmaj7 (2 compases) — Muy bien
E ✓ Core Minor (ALWTTT) — Funciona muy bien!
F ~ 1 + 3 (ep. 2) — El segundo acorde se hace muy muy largo. La síncopa en sí funciona bien.
G ✓ Cm11 ↔ D♭m11 — Muy muy bien. Me gusta mucho. No se amontona, suena muy bien.
H ✓ Cm11 ↔ E♭m11 — Igual que arriba, funciona muy bien.
I ✓ C–G–Am–F — Excelente.
J ✓ Dm7–G7–Cmaj7 — Excelente, aquneu el primer acento del Cmaj7 me parece extraño, no suena mal. Es interesante.
K ✓ Core Minor — Me gusta, aunque parece que le faltan algunos acentos.
L ✓ 1 + 3 — Mucho mejor que dejarlo plano.
M ✓ Cm11 ↔ D♭m11 — Excelente.
N ✓ Cm11 ↔ E♭m11 — Excelente.
O ✓ C–G–Am–F — Suena genial.
P ✓ Dm7–G7–Cmaj7 — Suena bien, aunque no puedo evitar pensar que el Cmaj durando tantos measures es una oportunidad perdida para un ii-V-i llegando al Dm7 siguiente
Q ✓ Core Minor — Genial.
R ✓ 1 + 3 — Mejor que F, pero se sigue haciendo muy largo.
S ✗ Semicorchea · Cm11 ↔ E♭m11 — Creo que este NO funciona sin una batería o bajo o algo que lo acompañe.
T ✓ Densidad 0,5 · C–G–Am–F — Me gusta muchísimo esta variedad.  Además, con estas variaciones se multiplican muchísimo la cantidad de progresiones posibles.
U ✓ El bajo no sigue · Cm11 ↔ D♭m11 — Me gsuta muchísimo. Suena como un juego entre los instrumentos. Genial, hay que incluirla.
V ✓ Todo junto · 1 + 3 — Mucho mejor. Aun se siente largo el segundo acorde pero ahora tiene suficiente variedad para que sea interesante.
W ✓ Offbeat · C–G–Am–F — Genial
X ✓ Arpegio en corcheas · ii–V–I — excelente.
Y ✓ Bass Upper Split + re-ataque · Cm11 ↔ D♭m11 — Genial
Z ✓ PerBeat · C–G–Am–F — Excelente.
```

## Lectura

**Recuento:** 24 ✓, 1 ~ (F), 1 ✗ (S).

**Aprobado para el código, sin cambios en D1–D7:**
- Anticipación de corchea (A–E ✓).
- Re-ataque en el & del 3 (G–L): es el grupo más elogiado («no se amontona»).
- Silencio antes del cambio (M–Q).
- Densidad (T): gusta mucho la variedad, porque multiplica las progresiones posibles.
- Las cuatro figuras de la carta conviven con el empuje (W–Z), como pide D5.

**Ajustes que salen de las notas:**
1. **`followHarmonicRhythm` = off es un modo de pleno derecho (U).** Claudio pide incluirlo: «un juego entre los instrumentos». Ya cabe en D3, porque es la casilla de la carta de bajo. El valor por defecto sigue encendido; en la receta, `hrfollow=off` se prueba aparte.
2. **Semicorchea (S ✗).** No funciona sin batería o bajo que la acompañen. La opción se queda en el código (cuesta poco y D4 la incluye), pero no se recomienda. Se vuelve a escuchar en WH-1d, cuando la batería lea el plan.
3. **La batería tiene que acompañar (A, B, K).** El efecto completo llega con WH-1d, que ya estaba previsto. No se adelanta nada.

**Fuera del plan (apuntado, no se hace en WH-1b):**
- **El acorde largo de «1 + 3» (F, R, V).** El segundo acorde se hace largo, aunque el re-ataque, el silencio y todo junto lo mejoran. Es cosa de la progresión (D4) o de V8, no del plan.
- **P: tangente de armonía.** Un Cmaj7 de varios compases podría llevar un ii–V de vuelta hacia el Dm7. Sería un turnaround o una sustitución en el compás de giro, que D6 ya expone como dato. Candidato para WH-1e o para el taller de progresiones.
- **J.** El primer acento del Cmaj7 suena «extraño pero interesante»: no es un fallo.

**Siguiente:** el código según D1–D7: `HarmonicRhythmPlanner` (portado de `hrplan.js`), los dos sitios de emisión, el bajo, las cartas y los tests EditMode. Después, las pruebas en el juego con recetas A/B.
