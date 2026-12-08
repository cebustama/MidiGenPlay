# CONEXION-R4-PRUEBAS · resultados del 2026-12-08

Material de apoyo, no es autoridad. Oído por Claudio en la página (https://claude.ai/artifact/7n7aatYdieuGKRYoP3ev3R). Voz preferida: **Ópera**, sobre todo en el caso D.

## Bloque tal cual

```
CONEXION-R4-PRUEBAS
A ~ Funk · el bajo copia los golpes de los acordes — Ambas tienen su espacio, y A suena a "mayor nivel"
B ✓ Funk · los acordes copian los golpes del bajo — B está increíble, más de esto o de este estilo
C ✓ Funk · el bajo conserva lo suyo y suma lo de los acordes — Suma, pero es un estilo en particular, mas "busy"
D ✓ Rock · el bajo copia los golpes de los acordes — Muy bien, me gusta mucho.
E ~ Rock · los acordes copian los golpes del bajo — Está bien, pero tienen que sentirse intencionado, ya que si no, suena como si eso es lo que hace "el motor", tocar al unísono. Entiendes a qué me refiero? En cualquier caso, está muy bien para un alto nivel de conexión pero nivel relativamente bajo de pista.
F ✓ Disco · unísono solo en el último compás de la frase — Para el estilo Disco, B suena perfecto. Cómo entendemos la razón y lo guardamos si eventualmente queremos componer disco?
G ✓ Funk · referencia: el peldaño 2 → 3 de hoy — ta bien
H ✓ Rock · la batería deja hueco: no hace fill en el turno — Ambas funcionan, pero A estaba bien también. Lo importante es que la batería sepa y tome la decisión con conocimiento.
I ✓ Rock · la batería adelgaza durante la respuesta — Me gusta, interesante. Da mucho espacio.
J ✓ Rock · el fill toca el ritmo del bajo y cierran juntos — Prefiero B, suena como que se escuchan de verdad
K ✓ Rock · el fill se muda al final del turno de la voz — Ambas funcionan. Tal vez si el fill "se pareciera" a lo que va a hacer el bajo, sería aún más chulo.
L ~ Rock · relevo: el bajo acaba y la batería remata en el último tiempo
M ✓ Funk · con eco: el fill cierra con el ritmo que cantó la voz — Excelente. Más de esto.
N ✓ Referencia · una sola nota en corcheas — A ver, es un poco monónotono, pero se entiende que está copiando a la voz y me gusta
O ✓ Referencia · una sola nota, con síncopa — Mejor
P ✓ Grito (carta real) · funk · el caso del ✗ — Muy bien
Q ✓ Balada (carta real) · pocas notas, largas, que se mueven — genial. 
R ✓ Blues (carta real) · la que te gustó
S ✓ Showtime (carta real) · muchas notas, todas distintas — Genial
T ✓ Grito · variante: el ritmo de la voz con las notas del arco — También funciona bastante bien
U ✓ 66 BPM · el bajo no calla en el fill
V ✓ 66 BPM · una nota fija bajo el fill
W ✓ 66 BPM · callar solo la segunda mitad del fill
X ✓ 84 BPM · calla o sigue (el tempo de la Balada)
Y ✓ 100 BPM · calla o sigue
Z ✓ 120 BPM · calla o sigue
```

Sobre el formato: «son demasiados tests de una y se me hizo engorroso verlos todos».

## Lectura breve (de Claude; las decisiones R4-1 a R4-4 siguen abiertas)

- **R4-1 · unísono.** Las dos direcciones gustan; ninguna gana siempre. Lo que pide es que el unísono **se sienta intencionado** y no «lo que hace el motor» (E): un recurso puntual, no un estado fijo. Pistas para la dirección:
  - «El bajo copia a los acordes» suena a «mayor nivel» (A) y gusta mucho en rock (D).
  - «Los acordes copian al bajo» es lo mejor del funk (B) y, en rock, vale para «alto nivel de conexión pero nivel relativamente bajo de pista» (E): la dirección parece cruzarse con el nivel de la pista o el protagonismo.
  - «El bajo suma» (C) es un estilo concreto, más cargado.
  - **Unísono solo en el último compás (F) es «perfecto» para disco.** Pregunta de Claudio: cómo guardar la razón para cuando se componga disco. Candidato: una fila por estilo en `PartConfig.ConnectionTable` (el hueco de la rebanada 3) con «dónde cae el unísono».
- **R4-2 · la batería y el turno.** Lo importante es que la batería **sepa del turno y decida con conocimiento** (H); no hay una única respuesta buena. Lo que más gustó: el fill con el ritmo del bajo (J, «se escuchan de verdad») y el fill que cierra con el ritmo de la voz (M, «más de esto»). Adelgazar (I) da espacio. Idea nueva (K): un fill que se parezca a lo que va a tocar el bajo. El relevo de un tiempo (L) queda en ~, sin nota.
- **R4-3 · eco condicionado.** Los siete casos tienen ✓, incluido el Grito (P), que fue el ✗ de la escalera 6 en el juego. En la página el eco no baja con melodías planas: incluso con una sola nota «se entiende que está copiando a la voz». Esto cuestiona que haga falta condicionar el eco a la variedad; antes de programarlo hay que entender por qué falló en el juego (allí pudo pesar otra cosa: registro, mezcla, el arco con el que se comparaba). La variante T (ritmo de la voz, notas del arco) también vale.
- **R4-4 · tempo lento.** Todo ✓ y sin notas: los casos no separan opciones. No hay preferencia que justifique un mecanismo nuevo; candidata la opción más barata.
- **Formato.** 26 casos en una página fue demasiado. Próximas páginas: una decisión por página o unos 8 casos.
