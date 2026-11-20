# V4 · Resultados de la prueba de oído (2026-11-20)

Página: https://claude.ai/artifact/Uw3R7cfAzvkYQyWLxzFTxv (fuente `index.html` en esta carpeta). Notas de Claudio, tal cual.

```
V4-PRUEBAS
A ✓ Block — Me encanta como suena, muy bien.
B ✓ PerBeat — Muy bien!
C ~ Staccato — No noto ninguna diferencia.
D ✓ Staccato + golpe en el silencio — Me gusta, está interesante!
E ✓ Offbeat — Sutíl, pero me gusta y se ajusta al estilo.
F ✓ Offbeat + golpe en el silencio — Este está genial, es como el anterior pero de un "nivel" superior. Podría plantearse así.
G ✓ Arpegio, se parte — Me gusta, sutil.
H ✓ Arpegio, el acento toca el acorde — Me gusta mucho, está genial. Podrían ajustarse los volúmenes de los acordes respecto a las notas arpegiadas, ya que actualmente están muy fuertes en comparación.
I ✓ Chugging — Muy bien, juego de dinámicas, me parece lo correcto sobretodo con este efecto tipo teclado.
J ✓ Bossa — Muy bien, se podría intercalar entre measures también, dejar el original y luego acentuar.
K ~ BassUpperSplit — No noto mucha diferencia la verdad.
L ✓ Sostener (0) — Me gusta. Lo mismo que antes, creo que podría dejarse el acento en el primer measure y el segundo dejarlo sin, etc. Que se pueda randomizar de cierto modo.
M ✓ Stab de ½ tiempo — Me gusta mucho! Le da mucha personalidad.
N ✓ Stab de ¼ de tiempo — Me gusta. Como idea, el último podría ser en offbeat, al menos el oído me llama a eso.
O ✓ PerBeat + stab de ½ — Me gusta.
P ~ Los dos escuchan todo — Suena bien, están coordinados, pero no se si me convence para que siempre sea así. Tal vez que se pueda hacer a proósito con alguna carta o mecánica?
Q ✓ Bajo: bombo · acordes: caja y platos — Me gusta mucho, se complementan muy bien.
R ✓ Los dos: bombo — No está mal. Creo que sí es importante que difieran en algo todos los que leen los acentos. Idealmente tratar de cubrir lo que el otro no cubre. En algún momento hablamos, por ejemplo, de que el teclado toque todas las notas menos la root, y que los acordes se armen entre ambos instrumentos.
S ✓ Funk · bajo: bombo · acordes: caja — Me gusta muchísimo, se siente como que están tocando juntos. 10/10.
T ✓ Funk · acordes: bombo y caja — Suena bien.
U ✓ Gap — No está mal, me gustaría también probar dejando solo el fill, tal vez la última nota podría cortar justo cuando entra el fill.
V ✓ Follow (solo acordes) — Igual que anterior, no está mal.
W ~ Gap + acorde fuerte al entrar — No es igual al de arriba?
X ✓ Gap + bajo marca la entrada — Igual que el anterior pero versión bajo, no está mal.
Y ✓ Gap + la banda cierra con el fill — Me gusta bastante, suena como que están esperando a terminar el fill para volver a entrar. Me gusta. También podríamos agregar ese tipo de notas en medio de los measures, como ya mencioné antes, que a veces salgan notas en offbeats u otros beats no "tradicionales"
Z ✓ Gap + entrada y cierre — Muy bien, me gusta bastante.
```

## Lectura (agente)

- **W = V, comprobado con el volcado del plan:** acordes en 1, 3, 5, 6 en los dos casos. Con tope 2 por compás, Follow gasta su segundo golpe en el primer acento del fill (6) y ahí se queda; es el mismo resultado que forzar la entrada. W sí difiere de U (golpe extra en 6).
- **Al motor:** stab (M favorito), golpes en el silencio (D, F, Y), acorde entero en el acento del arpegio (H) con su propio volumen, entrada y cierre del fill (X, Y, Z), carriles con valores recomendados bajo = bombo, acordes = caja y platos (Q, S).
- **Ideas nuevas, sin probar:** compases alternos o sorteados por semilla (J, L); último stab a contratiempo (N); «ceder» el fill: cortar las notas largas al entrar el fill (U); escuchar todo como mecánica de carta o combo (P); voces complementarias, el teclado sin la raíz (R).
- **Sin efecto audible:** Staccato solo (C) y BassUpperSplit (K); se quedan como están.
