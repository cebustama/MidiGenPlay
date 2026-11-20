# V4 · Pruebas en el juego (Banco de cartas)

Para oír con los sonidos del juego lo que se aprobó en la página de pruebas (https://claude.ai/artifact/Uw3R7cfAzvkYQyWLxzFTxv). Cada prueba lleva la letra del caso de la página con que se compara.

## Material

En `ALWTTT25/Assets/Dev/TestCards/V4/` hay copias exactas de los ritmos y los acordes de la página (generados por script; Unity crea los `.meta` al refrescar):

| Asset | Qué es | BPM de la página |
| --- | --- | --- |
| `V4_Funk` | funk de semicorcheas, 2 compases | 96 |
| `V4_Rock` | rock de corcheas, crash en el 1 | 108 |
| `V4_Push` | anticipación con crash en el 4 y | 100 |
| `V4_Bossa` | bossa suave (aro y bombo) | 126 |
| `V4_Imaj7_vim7` | Imaj7 – vim7, un compás cada uno | — |

## Preparación (una vez)

1. `TEST_Rhythm_StyleBundle` → **Pattern Override** = el ritmo de cada prueba.
2. `TEST_Chords_StyleBundle` → **Progression Override** = `V4_Imaj7_vim7`; **Arpeggio Rate** = Eighth.
3. Banco de cartas, columna A: baterista con TEST Rhythm y teclado con TEST Chords; en las pruebas 7 y 8, también el bajo con TEST Bass. Semilla fija, **BPM** el de la tabla.
4. Para comparar: renderiza con **Mode = Off**, escucha, cambia el modo en el inspector y renderiza otra vez.

Al terminar, `git checkout Assets/Dev/TestCards/` en ALWTTT devuelve las cartas TEST a como estaban (Random, Phrases, DiscoPulse).

## Pruebas

En todas, el bloque **Accent Follow Settings** de TEST Chords empieza así: Threshold 0,6 · Max Attacks Per Bar 2 · Boost 16 · Cut 8 · Fill Mode Gap · Stab 0 · Lanes Everything · Avoid Claimed ✓.

| # | Página | Ritmo · BPM | TEST Chords | Qué deberías oír con el modo encendido |
| --- | --- | --- | --- | --- |
| 1 | A | Funk · 96 | Block · **Attacks** | El acorde se vuelve a atacar en la caja de los tiempos 2 y 4, más fuerte. |
| 2 | M | Push · 100 | Block · Attacks · **Stab 0,5** | Golpes cortos de medio tiempo sobre la caja y el «4 y» del crash. Compara con Stab 0 (caso L). |
| 3 | F | Funk · 96 | **Offbeat** · **Attacks And Gaps** | Además de los contratiempos, un golpe corto en la caja (2 y 4), que cae en silencio. Compara con Attacks (caso E): ahí solo se parte el contratiempo del 1 en el bombo de semicorchea. |
| 4 | H | Funk · 96 | **Arpeggio Up** · Attacks · **Full Chord On Accent ✓** | En los acentos suena el acorde entero en lugar de una nota. Si suena muy fuerte, sube el contraste bajando Boost o deja Full Chord Boost en 0. |
| 5 | I | Funk · 96 | **Chugging** · Attacks | Dinámica: el pulso se parte en los bombos de semicorchea y crece en la caja. |
| 6 | J | Bossa · 126 | **Bossa** · Attacks · **Threshold 0,35** | Voces partidas en el aro. Con 0,6 no pasa nada (la batería es suave). |
| 7 | S | Funk · 96 | Block · Attacks · **Lanes = Snare** | Con TEST Bass en **Mode Attacks**, Chord Expression **Block**, Arpeggio Tone Mode **Repeated Note**, **Lanes = Kick**: el bajo marca los bombos y los acordes la caja. |
| 7b | (nuevo, D10) | Funk · 96 | Block · Attacks · Lanes **Everything** | Bajo igual que en 7 pero con Lanes **Everything** y Avoid Claimed ✓: los acordes toman sus acentos primero y el bajo cubre los que quedan libres. |
| 7c | P | Funk · 96 | igual que 7b | En TEST Bass, **Avoid Claimed** desmarcado: los dos al unísono en los mismos acentos. |
| 8 | Z | Rock · 108 | Block · Attacks · **Fill Entry Hit ✓** · **Fill Close Hit ✓** | En el compás con fill (cada 4 compases): acordes y bajo marcan donde empieza el fill, se callan, y cierran con el último golpe. Bajo como en 7, con las mismas dos casillas. |

El fill de la prueba 8 no es el de la página. Es el que sortee TEST Rhythm (biblioteca o procedural, uno cada 4 compases), así que la entrada y el cierre caen donde caigan sus golpes.

## Qué anotar

Lo mismo que en la página: ✓ ~ ✗ y una nota por prueba. Sobre todo:

- si el juego suena como la página;
- la 7b, que no estaba en la página: la regla para no pisarse entre bajo y acordes.
