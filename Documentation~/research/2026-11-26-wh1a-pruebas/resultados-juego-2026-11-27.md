# WH-1a · Resultados de las pruebas en el juego (2026-11-27)

Página: https://claude.ai/artifact/B8DEzuvcBX5EwRQjya73xA (`juego.html`). Las marcas juzgan B. En las pruebas 1–8 y 13, A es el planificador apagado y B encendido. En las 9–12, A es encendido y B la variante. «·» = sin marca.

```
WH1A-JUEGO
1 ✓ Semitono con once (ep. 3) — Me gusta mucho más B, de hecho A suena hasta mal. Be suena bien.
2 ✓ Tercera menor (ep. 2) — Igual, B mucho mejor.
3 ~ Tercera mayor (ep. 1) — Ambas suenan bien en este caso. Cambiaría que los voicings cambien a partir de la segunda measure.
4 ~ Semitono con novenas — Ambas funcionan y siguen inquietantes. B es más aguda, pero además de eso no noto una diferencia tan grande.
5 ✓ Tritono — Me gusta más B, pero ambas funcionan. Me gusta cómo se mueve el bajo en B.
6 ~ Pop diatónico — Ambas suenan bien.
7 ✓ ii–V–I con séptimas — Me gusta más B, suena muy bien. A no está mal.
8 ~ Una progresión real de ALWTTT — ok las dos
9 · Ancla arriba — Me gusta mas B, se entiende la diferencia. Sería posible que las melodías de "arriba" se movieran por toda la canción? Actualmente son solo 2 notas intercaladas.
10 ~ Ancla doblada — Mismo que antes.
11 ✓ Sin segundas — Mejor B.
12 ~ Con fundamental · Block — No noto la diferencia, honestamente.
12b ~ Con fundamental · Bass Upper Split — Ambas de gustan. Niguna suena mal. A si suena ligeramente mas "rara", pero no en el mal sentido.
12c ~ Con fundamental · Bossa — Ambas bien. Cambia con articulación de bossa, me gusta más que planos en bloque
13 · Arpegio — Si, un poco menos, pero se nota. Me gusta más B. Es requisito que B siempre sea más aguda que A?
```

## Lectura

- **Ningún ✗.** El planificador gana claramente donde los acordes están cerca o chocan: semitono (1), tercera menor (2), tritono (5) y ii–V–I (7). En A, la prueba 1 «suena hasta mal».
- **Donde la progresión ya es consonante o diatónica (3, 6, 8), da igual.** El modo no estropea nada, así que puede ir encendido sin riesgo.
- **Con novenas (4), la diferencia que se nota es sobre todo el registro:** B suena más aguda.
- **Registro (4, 13).** B siempre suena más aguda porque la banda del planificador empieza en el do de la octava central menos 2 (`LinePlanner.BandBelowC`; en el piano, B♭4). El voicing normal queda más abajo. No es un requisito: es una constante que se puede bajar.
- **Variantes:**
  - **ancla arriba (9) y doblada (10):** gustan más que el modo base;
  - **sin segundas (11):** mejor que con segundas, y eso pone en duda el valor por defecto `lineAllowSeconds = true`. Solo se probó con `WH1a_01`;
  - **con fundamental (12):** no se nota en Block, porque el bajo ya toca la fundamental. En Bass Upper Split y Bossa, las dos versiones valen.
- **La articulación importa más que el voicing (12c):** Bossa gusta más que los bloques planos.

## Ideas nuevas

- **Una voz de arriba que se mueva por toda la canción (9).** Con dos acordes alternados, el ancla de arriba solo puede alternar dos notas. Una línea que recorra la canción es una contramelodía con ritmo propio (WH-1c), con variación según el lugar en la frase (WH-1e).
- **Prueba 3, «que los voicings cambien a partir de la segunda measure».** Claudio aclaró que quiere que los acordes se muevan más a partir del segundo compás: que la vuelta no se repita igual. Es variación según el lugar en la frase (WH-1e).

## Decisiones aplicadas (Claudio, «go», 2026-11-27)

- **D1 = A:** `lineAllowSeconds` pasa a `false` por defecto. En el Banco, `lines=on` ya va sin segundas, `lines=seconds` las permite y `noseconds` se acepta como `on` para que las recetas viejas sigan funcionando.
- **D2 = B:** nueva opción `lineLowRegister` en `VoiceLeadingConfig`, que planifica una octava más abajo (`band − 12`). En el Banco es `lines=low`, para compararla de oído antes de decidir el valor por defecto.
- **El bajo de la prueba 5 «se mueve» en B.** El bajo no lo toca el planificador, así que probablemente es la voz de abajo del piano la que se mueve con él. Está por confirmar.
