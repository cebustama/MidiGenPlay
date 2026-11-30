# V7 · Resultados de la página de oído (2026-11-30)

Página: https://claude.ai/artifact/XNBLh82zADCk27ht9r5hJv (versión 1; la versión 2 solo destaca el botón que suena).
Total: **21 ✓ · 2 ~ · 1 ✗**.

## Bloque de Claudio, tal cual

```
V7-PRUEBAS
A ✓ Rock · respirar en el fill — Si, me gusta. También podría ser random, con % configurable. Pero suena como que se escuchan y eso vale mucho. (prioridad)
B ✓ Funk · menor · respirar en el fill — Mismo caso que arriba. Me encantan estas melodías. Cómo se están generando exactamente? Son las mismas que se generan en el juego? Es posible por ejemplo, generar esta misma con las cartas actuales?
C ~ Disco · respirar + aterrizar con el crash (e) — En este caso no se nota mucho la coordinación con el crash. Se entiende si la buscas pero no destaca lo suficiente.
D ✗ Rock · reforzar (a) — No noto diferencia.
E ✓ Funk · imantar (b) — Me gusta mucho mas B. Se siente mucho más orgánica.
F ✓ Rock · nota larga en el crash (c) — Me gustan ambas. Suena bien la mezcla con el crash. Ahora se aprecia mejor creo.
G ~ Disco · nota larga en cada crash (c + d + e) — Ambas están bien. Igual que arriba, reitero que tal vez sería bueno variar entre dejar espacio a los fills o acompañarlos con alguna nota "plana" o interesante. Incluso, si es posible "leer" el fill y acentuar la melodía de manera similar, sería grandioso.
H ✓ Rock · anticipar el bombo del 3 (f) — Me gusta más B. Se nota la diferencia.
I ✓ Rock · anticipar solo en los compases pares (f, la mitad) — Igual que arriba.
J ✓ Rock · esquivar la caja (f′) — A mi me gusta, no desfasa para nada.
K ✓ Rock · empujar (g) — Uff, difícil. Ambas me gustan mucho. B es más llamativo y suenan coordinados, creo que habría que destacar eso. Pero A también es interesante. Tal vez nivel 1 y 2?
L ✓ Funk · empujar — Igual que arriba
M ✓ Rock · empujar + callar en la preparación — Me gusta mucho. Se sienten los espacios. Está genial.
N ✓ ii–V–I · empujar + respirar con la banda (h) — Mismo que arriba. Ambas me gustan mucho. EStá muy interesante la música! Me gustaría que existieran las 2 opciones.
O ✓ D0 · la nota del «y» del 4 en el acorde que ya suena — Perfect. Me gusta la variedad.
P ✓ Funk · dejar hueco (D3 A) — Me gusta más B. Se sienten como silencios intencionados y eso está muy bien.
Q ✓ Funk · unísono (D3 B) — Esta es tá maravillosa. Me encanta! Ya quiero escuchar estos ejemplos con la voz real.
R ✓ Funk · unísono corto, como un hit — Excelente. Me gusta muchísimo.
S ✓ Rock · dejar hueco — Me gusta mucho más con huecos. Creo que es mi veredicto de casi todas las pruebas. Los huecos añaden mucho a la expresión.
T ✓ Rock · unísono solo en el compás de giro — Increíble. Suena intencionado.
U ✓ Rock · respirar en el fill + empujar — Increíble. El espacio al final del compás 4 sobretodo, está genial y le un carácter fantástico.
V ✓ Funk · todo: fill, empuje, hueco y síncopa — Igual que arriba. Genial
W ✓ Disco · fill, aterrizar, empujar y unísono de giro — Igual.
X ✓ Turnos · voz 2 compases, bajo 2 — Esto es lo mejor de todo. Maravilloso y exactamente lo que quiero lograr. Espectacular. Habría que pensar cómo lo hacemos con las cartas, pero esto TIENE que estar en el demo.
```

## Lectura (propuesta; las decisiones las cierra Claudio)

**Entra al motor (V7):**
- **d · respirar en el fill**: prioridad. Pide que sea probabilístico, con un % configurable (sembrado: determinista).
- **b · imantar**, **c · nota larga en el crash**, **f · anticipar el bombo** (todos y la mitad), **f′ · esquivar la caja**. Ojo: f′ va contra la consulta de Music Lab; a Claudio le suena bien, así que entra como opción, apagada por defecto.
- **g · empujar**, **g′ · callar en la preparación**, **h · respirar con la banda**: entran como niveles (K/L: «nivel 1 y 2»; N: «que existan las 2 opciones»). Propuesta: un nivel 0 apagado, 1 = empujar y 2 = empujar con preparación y respiro.
- **D0 (fit)**: entra siempre que haya empuje.
- **D3**: los dos modos son buenos. «Hueco» (P, S) es el preferido en general: «los huecos añaden mucho a la expresión». El unísono (Q, R, T) encanta, sobre todo el corto (R) y el del compás de giro (T). Propuesta: hueco por defecto y unísono de giro como opción.
- **Combinaciones U, V, W**: todas ✓. U (fill + empuje) es la candidata natural a valor por defecto de las cartas.

**Para revisar:**
- **e · aterrizar (C ~)**: no se nota. Propuesta: subir el contraste (velocidad +20 → nota en lo alto del rango o salto a la tónica) o descartarlo.
- **a · reforzar (D ✗)**: no se oye. Se descarta; con la voz de Zig quizá sí se note, así que hay que volver a probarlo allí antes de borrarlo.
- **G ~**: pide variar entre callar en el fill y acompañarlo con una nota larga «plana», y, si se puede, **leer el fill y acentuar la melodía igual** (eco de los golpes del fill). Idea nueva: «la voz responde al fill». Va a la cola, no entra en V7.

**X · turnos voz–bajo**: lo mejor de la página, y Claudio lo quiere **en el demo**. Era la referencia de V8. Decisión pendiente: entra en V7 (o en un V7b justo después) o se mantiene en V8. Le falta la pieza de cartas (qué carta o combo lo activa) y que el bajo tome los compases 3–4.

## Preguntas de Claudio (respondidas en la sesión)
- La melodía de la página sale del mismo motor que el modo figura del juego (el C# es un port 1:1, con paridad en 5.088 casos). Cambian los ajustes (los de referencia del Taller, figura Zig-zag, frente a los de cada carta) y algunas piezas que solo tiene el C# (forma, holds, slides, blue notes, rise, CHORDFIT).
- Oírla con la voz de Zig: `motor-voz.js` ya es el port fiel de la voz del juego (Pink Trombone, con paridad) y el Taller de melodías ya la usa con sus modos de canto (Punk rock, Ópera…). Ver la propuesta en la conversación.
