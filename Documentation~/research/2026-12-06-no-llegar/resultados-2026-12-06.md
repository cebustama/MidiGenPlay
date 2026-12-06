# Resultados · página de oído «No llegar» (ronda 1, 2026-12-06)

Página: https://claude.ai/artifact/3MdPojBhKiycWPVxtAKivF (versión 1).

**Lo que dijo Claudio, tal cual:** «En todos los casos, la diferencia es demasiado pequeña. Ambos casos funcionan y deberían ser opción. La web no me permite copiar resultados.»

Marcó 15 de los 16 casos. Copiar no funcionó, así que no hay bloque por caso; en la captura de pantalla, P (Axis, raíz) lleva ~. Copiar se arregló en la versión 2: los resultados están siempre en un cuadro de texto, con un segundo método de copia si falla el primero.

## Lectura

- **Las cuatro opciones funcionan y se quedan como opción de la carta** (`ending`): Home, Open, ChordRoot y Hanging. Ninguna se descarta.
- **Cambiar solo la última nota no basta para oír el «no llegar».** Hace falta una palanca más grande. Las candidatas van a la ronda 2 en esta misma página, no directas al código (receta de pruebas de oído).

## Ronda 2 (preparada el 2026-12-06)

Criterio de Claudio para elegir palancas: «las que lleven a las composiciones más raras y sorprendentes». Página: https://claude.ai/artifact/S56w46YmS85AY8eyjKvYdr (`ronda2.html`, `build2.py`, `ronda2/Ronda2.cs`, `check2.js`).

Ocho palancas en 21 casos. Son prototipos: post-proceso sobre el planificador real, fuera del paquete.
- **Una sola nota, pero rara:** Fuera (Fa♯) y En la puerta (Si, la sensible).
- **La frase entera no llega:**
  - Nunca descansa: cada final de frase en una nota que no es de su acorde.
  - Sin casa: el Do no suena en todo el bucle.
  - Pregunta: las tres últimas notas suben a Mi.
- **Romper la costura del bucle:** Se corta (calla a mitad del último compás), Se adelanta (canta Fa en el «y» del 4) y el bajo que empuja (La–Sol–Mi → Fa).
- **Todo a la vez:** las palancas juntas, con las cinco cartas.

### Resultados de la ronda 2 (pegados por Claudio, tal cual)

```
NO-LLEGAR-R2
A ~ Balada · Fuera
B ✗ Showtime · Fuera — jajajajaja B se sale demasiado
C ✓ Balada · En la puerta — me gusta, interesante. mientras también tenga chance de salir A.
D · Blues · En la puerta — A suena mal. B is ok
E ~ Balada · Nunca descansa — Está bien implementado. Pero el loop por si solo no me convence, porque no resuelve nunca. Tal vez deberíamos reestructurar estos tests para siempre incluir al menos 2 loops, uno con la que no resuelve y el segundo sí, me entiendes?
F ~ Showtime · Nunca descansa — Ambas funcionan.
G ~ Balada · Sin casa — Ambas funcionan. Aunque habría que "contrarrestar" con laspistas de otros instrumentos
H ~ Rise Up · Sin casa — ambas OK
I ✓ Balada · Pregunta — B es muy interesante. Por qué?
J ✓ Showtime · Pregunta — Me gusta
K ✗ Grito (riff) · Pregunta — No se entiende sin la voz real de Ziggy. No tiene sentido probarlo así.
L ~ Balada · Se corta
M ✓ Showtime · Se corta — interesante y raro jajaj
N ✓ Balada · Se adelanta — Me gusta!
O ✗ Blues · Se adelanta — No entiendo las notas. Ambas suenan mal-
P ✓ Balada · Solo el bajo empuja — me gusta
Q ✓ Balada · Todo a la vez — M egusta mucho! Más de esto.
R ✓ Blues · Todo a la vez — B mucho mejor
S ✓ Showtime · Todo a la vez — B está genial .Más d eesto.
T ✓ Rise Up · Todo a la vez — B me gusta muchsíimo. Hace uque las melodías sean más impredecibles.
U ✗ Grito (riff) · Todo a la vez — Grito es untestable así.
```

Claudio, al pegarlos: «Tienes permiso para todo. Suite en verde.» (La suite incluía el `ending` de la ronda 1.)

### Lectura

- **Entra al motor, como opción de carta:**
  - En la puerta (C ✓);
  - Pregunta (I ✓, J ✓);
  - Se corta (M ✓, L ~);
  - Se adelanta (N ✓);
  - Nunca descansa y Sin casa (E–H ~: «ambas funcionan»);
  - el bajo que empuja (P ✓).
- **El combinado es lo que más gusta** (Q–T ✓: «Más de esto», «hace que las melodías sean más impredecibles»). Las palancas se diseñan para combinarse, no como un solo enum.
- **Pedido de Claudio, que el diseño tiene en cuenta:** «mientras también tenga chance de salir A». La sorpresa sale con una probabilidad por render; no siempre.
- **No entra:** Fuera (A ~, B ✗: «se sale demasiado»).
- **Pedido de método:** las pruebas de no llegar se oyen en **dos vueltas**, primero sin resolver y luego resolviendo (E). Se aplica desde la ronda 3 y va a la receta.
- **El Grito (riff) no se puede juzgar sin la voz real de Ziggy** (K, U ✗): se prueba en el juego.
- **El Blues suena mal sobre el Ōdō también con Home** (D, O: «A suena mal»). Sus notas blue (Si♭) chocan con IV–V–iii–vi. Es un problema aparte del no llegar; queda anotado.
- **«Sin casa» pide que las otras pistas compensen** (G). Va como idea para después.
- **Por qué funciona la Pregunta (I)** (respuesta del agente): la voz sube Do–Re–Mi sobre La menor y se queda en Mi, la 5.ª del vi, que se oye estable pero abierta. Cuando el bucle vuelve, el acorde siguiente es Fa (el IV), y Mi está a un semitono de Fa. El final que no llega se convierte en una sensible hacia el comienzo del bucle siguiente: la pregunta tiene respuesta, pero en la vuelta siguiente.
