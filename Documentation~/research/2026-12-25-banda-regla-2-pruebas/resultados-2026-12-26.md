# BANDA-REGLA-1 · resultados (Claudio, 2026-12-26)

Tal cual. Las notas de Gastón llegaron vacías; en C, D y F, Claudio dejó comentario sin nota.

```
BANDA-REGLA-2-PRUEBAS
A Claudio ✓, Gastón · · ¿Quién sostiene la canción? (A Nadie / B Sibi, con la mano izquierda) — B es mejor, aunque chocan algunas notas entre el bajo y el teclado
B Claudio ✓, Gastón · · ¿Cuánto contesta Conito? (A Una pausa sí y otra no / B En todas las pausas) — Prefiero todas, suena muy bien
C Claudio ·, Gastón · · ¿Cuándo entra? (A Un compás después / B Medio compás después) — Las dos me gustan y podrían ser opción.
D Claudio ·, Gastón · · ¿Qué sílabas canta? (A Las mismas: da, di, du / B Las suyas: no, na, lu) — Creo que funciona mejor A, pero es bueno tener B como opción
E Claudio ✓, Gastón · · Suelo o espejo (A Sostiene abajo / B Le da la vuelta a la voz) — Prefiero B, es nuevo, no había escuchado esa interacción antes
F Claudio ·, Gastón · · Una mano o las dos (A Solo el suelo / B Suelo y espejo) — Prefiero B la verdad
G Claudio ✓, Gastón · · Dos entradas o tres (A Conito entra con la segunda voz / B Conito entra un compás después que ella) — Prefiero B
```

## Qué se programa

| Caso | Decisión |
| --- | --- |
| A, E, F | Sibi con las dos manos: suelo y espejo |
| B | Conito contesta en todas las pausas. Hoy, en el motor, solo con conexión 3; con conexión 2, en la última (por ajustar) |
| C | Las dos distancias, como opción. De fábrica, un compás (✦ IA: choca menos, 7 % frente a 32 %) |
| D | Las mismas sílabas de fábrica; las propias, como opción |
| G | Canon a tres: con segunda voz, Conito entra un compás después que ella (`BassRulePlanner.CanonDelay` deja de ser fijo) |

## Los choques de A

Medido en la página: el bajo y la mano izquierda de Sibi están a segunda o séptima (o sus octavas) el 28 % del tiempo que suenan juntos en A y F, y el 23 % en G. Los dos tocan en la misma zona grave (bajo 34–45, Sibi 31–34). El peor compás es el 5 (46 %): el acorde cambia y Conito sigue repitiendo la frase del acorde anterior.

Arreglos posibles, sin oír (✦ IA): Conito una octava arriba; Conito cambia la nota que choca por la del acorde; Sibi calla abajo mientras Conito termina la frase. Sin comprobar si en el motor pasa igual.

Tampoco se ha oído todo lo elegido a la vez: tres entradas, suelo y espejo.
