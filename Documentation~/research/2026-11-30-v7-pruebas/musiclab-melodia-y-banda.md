# La melodía escucha a la banda: consulta a Music Lab (2026-11-30)

Research, no autoridad. Para V7 (la melodía del modo «figura» escucha a la batería, el bajo y los acordes).

Etiquetas: **[C]** confirmado con fuente citada · **[I]** inferido (práctica habitual, razonamiento) · **[S]** sin respaldo.

## 0. Qué hay en Music Lab

- **Pregunta-respuesta + espacio** es un recurso de fraseo del catálogo, con 5 casos: `recursos-armonicos.md` (fila «Pregunta-respuesta + espacio (melódico)»: Thrill §7, SIBLY §7, Algo Contigo §7, Telefonía §7, Georgia §7). Allí se dice que es un rasgo **general** del blues y más, no una firma. **[C, repo]**
- Los casos, con ruta:
  - `Análisis\analysis-the-thrill-is-gone.md`: «la voz dice una frase corta, la guitarra responde», con riffs entre versos. **[C, repo]**
  - `Análisis\analysis-since-ive-been-loving-you.md`: pregunta-respuesta voz-guitarra llevada al extremo dinámico. **[I, repo]**
  - `Análisis\analysis-algo-contigo.md` §7: responde un trombón, no la guitarra. **[I, repo]**
  - `Análisis\analysis-georgia-on-my-mind.md` §7 y `analysis-goodbye-pork-pie-hat.md` §7: frases cortas con silencios largos; **la armonía se mueve en los huecos** de la melodía. **[C, partitura / I]**
  - `Análisis\analysis-creep.md` y `analysis-telefonia.md`: presente, tenue. `analysis-girl-from-ipanema.md`: se descarta a propósito (riff con variación, no diálogo).
- `Análisis\Progresiones\progression-blues-menor.md`, ejercicio 5: improvisar «y deja huecos de dos tiempos». **[C, repo]**
- `Biblioteca\jazz\summertime.md`: solo pregunta-respuesta **armónica** (semicadencia → tónica), no voz-banda.
- **No hay nada** sobre: la voz frente al bombo o la caja, la anticipación de la voz al cambio de acorde, el unísono voz-banda, el registro de la voz frente al bajo o los fills de batería en los huecos de la voz. **[C, repo]** (grep de *unísono, unison, anticipa, fill, call and response, respuesta*).

## 1. Ritmo de la voz frente a la batería

### 1.1 La batería fija el pulso; la voz se desplaza contra él

- **El corpus de rock más usado (Rolling Stone, 80 canciones, 23.032 notas en 4/4) toma el pulso de la batería.** Los transcriptores fijaron el *tactus* con «kick drum on quarter-note beats 1 and 3 and snare drum on beats 2 and 4». La melodía se mide **contra** ese esqueleto. **[C]** Tan, Lustig y Temperley, «Anticipatory Syncopation in Rock: A Corpus Study», *Music Perception* 36(4), 2019, pp. 353–370, p. 366. <https://doi.org/10.1525/mp.2019.36.4.353>
- **La síncopa del rock es casi siempre anticipación.** Una sílaba acentuada cae una corchea **antes** del tiempo fuerte al que «pertenece» y no hay otra nota en ese tiempo. **[C, Tan et al.]** Lo mismo decía Temperley (1999): el oyente entiende que ciertas sílabas «belong on beats other than the ones they fall on». **[C]** Citado en Language Log: <https://languagelog.ldc.upenn.edu/~myl/languagelog/archives/005154.html>
- **Cifras útiles (Tan et al., pp. 361–364):**

| Medida | Valor | Lectura |
|---|---|---|
| Síncopas de corchea / sílabas acentuadas | 0,228 | ~1 de cada 4–5 sílabas fuertes se sincopa |
| Síncopas de semicorchea / sílabas acentuadas | 0,105 | La mitad que en corchea; casi desaparece por encima de ~120 BPM |
| Síncopas en posiciones 4 y 8 de corchea (el «y» del 2 y el «y» del 4) / todas | 0,772 | Las síncopas **anticipan** el 3 y el 1, no el 2 y el 4 |
| Tendencia a sincopar, por destino | 3 → «y» del 2: 0,554 · 1 → «y» del 4: 0,504 · 2 → «y» del 1: 0,439 · 4 → «y» del 3: 0,351 | Se anticipa más el 3 y el 1 (los tiempos del bombo) que el 2 y el 4 (los de la caja) |
| Canción inglesa del siglo XIX (control, 602 sílabas) | 0 síncopas | En la canción culta la sílaba fuerte cae en el tiempo |

- **Consecuencia [I]:** la voz anticipa sobre todo **los tiempos del bombo** (1 y 3) y casi nunca la caja del *backbeat*. Si la banda ya empuja el 1 (anticipación de corchea de los acordes), es coherente que la voz pueda empujar con ella; si la caja marca el 2 y el 4, la voz no necesita desplazarlos.
- **La anticipación tiene sentido armónico.** En «Billie Jean» la última nota sincopada (Do♯) encaja mejor con el Fa♯m que llega que con el Si m que suena: «shifting it to the following downbeat makes harmonic sense». **[C, Tan et al., p. 354]** → la nota anticipada pertenece **al acorde siguiente**. **[I]**
- **Hay canciones de anticipación total.** Ethan Hein, sobre «Don't You Worry 'Bout a Thing» (Stevie Wonder): «after the first chord, everything is anticipated. Everything is on a weak subdivision!». **[C]** <https://www.ethanhein.com/wp/2024/identifying-suspensions/> Es un extremo de estilo, no la norma. **[I]**
- **El empuje al inicio de frase.** Chappell Roan, «Good Luck, Babe!»: «anticipates most of her phrase starts», con la primera sílaba sincopada en nota aguda. **[C]** MusicRadar: <https://www.musicradar.com/news/chappell-roan-good-luck-babe-theory>

### 1.2 ¿Con el bombo o entre medias?

- **No encontré fuente que mida la coincidencia de ataques voz-bombo o voz-caja.** **[S]** El corpus RS solo transcribe la melodía.
- **Práctica habitual [I]:** las sílabas acentuadas no sincopadas caen en 1 y 3 (con el bombo); las del 2 y el 4 coinciden con la caja pero son más débiles; las sílabas débiles rellenan las corcheas intermedias. En la distribución de Tan et al. las posiciones 1 y 5 de corchea (los tiempos 1 y 3) son las más pobladas de sílabas fuertes (Fig. 8B). **[C]**
- **Cuándo la voz se queda en el tiempo y la banda empuja [I]:** en baladas, en jazz cantado con frases largas y en las notas de cadencia. La anticipación es más frecuente a tempos rápidos (síncopa de corchea crece con el tempo, Tabla 2). **[C, Tan et al.]**

## 2. Fills y huecos: pregunta y respuesta

### 2.1 El fill va en el hueco de la voz

- **Definición.** Un fill es un pasaje corto que mantiene la atención «during a break between the phrases of a melody»; en batería «fills in the gaps» y «signals the end of a phrase». **[C]** Wikipedia, «Fill (music)», que cita a Peckman (2007), Schroedl (2001) y Morton (1990): <https://en.wikipedia.org/wiki/Fill_(music)>
- **Guitarra.** «The key element here is the fill, an instrumental phrase played between vocal lines». Hendrix «delivers fills at the end of each measure, usually while taking a breath between vocal phrases». Hay que «get in, play something hot and get out». **[C]** Guitar Player, 9-6-2021: <https://www.guitarplayer.com/lessons/guitar-fills-what-to-play-when-your-singer-shuts-up>
- **Arreglo.** Las partes activas tocan «when the lead vocal is not singing»; una línea puede «pop out for an instant and then disappear again when the vocal is back». **[C]** David Bawiec, iZotope, 22-2-2018: <https://www.izotope.com/en/learn/how-to-write-better-song-arrangements-around-vocals.html>
- **Batería.** Las fills cortas (un cuarto de compás) son lo bastante sutiles para pasar bajo la voz; la batería sobretocada «stepping all over vocals» es un error común de programación. **[C, débil]** Drumeo y ask.audio (resultados de búsqueda, no leídos enteros): <https://ask.audio/articles/5-mistakes-to-avoid-when-programming-drums/page-2>
- **Consecuencia [I]:** el sentido es **doble**. Si la batería ya publica un fill (último compás de la frase), la melodía debe dejar ese tramo libre o terminar una nota larga **antes**. Y a la inversa, si la melodía deja un hueco, es el sitio natural del fill.

### 2.2 Pregunta y respuesta por estilos

| Estilo | Forma | Fuente |
|---|---|---|
| Blues de 12 compases | La voz canta desde el 1 del c. 1 hasta cerca del inicio del c. 3; el instrumento responde el resto de la línea de 4 compases (2 + 2) | **[C]** LibreTexts, *Popular Music* (WWU), «The Blues»: <https://human.libretexts.org/Courses/Western_Washington_University/Popular_Music_(Smith)/01:_Readings/1.03:_The_Blues> |
| Blues / rock and roll | En «Mannish Boy» responden armónica y riffs; en «School Day» (Chuck Berry), la guitarra | **[C]** Wikipedia, «Call and response (music)»: <https://en.wikipedia.org/wiki/Call_and_response_(music)> |
| Góspel, soul, R&B, funk | Llevan la pregunta-respuesta heredada de la música afroamericana; las frases «can be vocal, instrumental, or both» | **[C, general]** misma página. Sin fuente concreta para Motown ni James Brown **[S]** |
| Jazz | *Trading fours*: los solistas se alternan de 4 en 4 compases; a menudo con el batería, que toca solo sus 4 | **[C]** Columbia Jazz Glossary: <https://ccnmtl.columbia.edu/projects/jazzglossary/t/trading_eights.html> |

- **La regla 2 + 2 es un modelo de enseñanza**, no una ley: el blues son tres líneas de 4 compases, y la respuesta suele ser igual o algo más corta que la pregunta. **[C, débil]** guías escolares (Fiveable, Folkways); **[I]** sobre la longitud.
- **Encaje con la frase de 4 compases de MidiGenPlay [I]:** el molde natural es voz en c. 1–2 (hasta el 1 del c. 3), hueco en c. 3 (fill o respuesta) y voz de nuevo en c. 4 con la cadencia; o voz en c. 1–3 y respiro en la segunda mitad del c. 4 (donde va el fill de la batería antes de la frase siguiente).

## 3. Espacio y registro

- **La voz es zona protegida.** «Think of the lead vocal as a no-fly zone»; en el ejemplo analizado «not a single instrument takes up the same frequency spectrum range as the vocal»; piano y guitarra deben evitar «the same register». **[C, Bawiec/iZotope]**
- **El bajo.** Fuentes de arreglo de bajo: una línea que «blends» sirve para «stay out of the way of the vocals»; las líneas cargadas de fills se comen la pista sin respetar la voz. **[C, débil]** Dummies (*Bass Guitar For Dummies*): <https://www.dummies.com/article/how-to-blend-a-bass-guitar-line-154709> · Yamaha, «The art of bass fills»: <https://hub.yamaha.com/guitars/bass/the-art-of-bass-fills>
- **Densidad complementaria [I]:** cuando la voz es ocupada, el bajo se simplifica (raíz, notas largas), y cuando la voz calla, el bajo puede moverse. No encontré cifra.
- **Movimiento contrario voz-bajo [I]:** es la regla de contrapunto entre voces extremas (soprano-bajo) de la armonía tonal; en pop es una preferencia, no una norma. Sin fuente pop consultada. **[S]** para pop.
- **Para MidiGenPlay [I]:** el modo figura no controla el registro de los demás, pero sí puede (a) evitar que la melodía baje al registro de los acordes y (b) leer la densidad de golpes nuevos de bajo y acordes para decidir su propia densidad.

## 4. Unísono y hits

- **Stop-time:** la banda se para en golpes al unísono y la voz o el solista sigue: «suspended in a rhythmic unison», mientras «an improvising instrumentalist or singer continues solo». Común en R&B y soul; antecedente del *break* del hip hop. **[C]** Wikipedia, «Stop-time», que cita a Samuel A. Floyd Jr.: <https://en.wikipedia.org/wiki/Stop-time> → aquí la voz **no** dobla los hits: los **rellena**.
- **Melodía con hits de la banda:** un arreglo típico presenta la melodía y, en otra sección, la melodía entera «accompanied by a series of hits by the rest of the band». **[C, débil]** Guitar Tricks (lección 24155, sin leer entera).
- **Riff que une la voz con la banda:** el riff memorable de guitarra rítmica es lo que «connects the vocal to the rest of the band». **[C, débil]** Paste Magazine: <https://www.pastemagazine.com/article/the-curmudgeon-the-unsung-heroes-behind-every-grea>
- **Voz al unísono con el riff (rock/metal, Tower of Power, Vulfpeck):** no encontré fuente que lo describa ni que mida su frecuencia. **[S]**
- **Práctica habitual [I]:** el unísono voz-banda es un **momento especial** (el gancho del estribillo, un final, un *break*), de 1–2 compases como mucho. Doblar todos los hits borra la diferencia entre melodía y acompañamiento y suena a ejercicio.

## 5. Notas largas y respiros

- **Nota larga en el acento fuerte [I]:** la práctica de banda de §1 de `musiclab-sincopa-bateria.md` (nota larga de la banda = bombo + crash) sugiere que la nota larga de la melodía encaja con el crash o el acento fuerte, y la nota corta con un golpe sin plato. No encontré fuente específica para la voz. **[S]** como regla de voz.
- **La sílaba larga es acento.** Tan et al. recuerdan que la duración confiere acento «agogic or durational» (p. 353). **[C]** → poner la nota larga donde la batería acentúa hace que los dos acentos coincidan. **[I]**
- **Respirar antes del cambio [I]:** la voz respira donde la guitarra mete el fill (Hendrix, §2.1) **[C]**, es decir, al final del compás y antes del siguiente acorde. Coincide con el «respiro» que ya publica el plan de ritmo armónico.

## 6. Para el generador

### 6.1 Reglas, ordenadas por cuánto se usan

Unidad: beat = negra en 4/4; posiciones `1 & 2 & 3 & 4 &`.

| # | Regla | Medida | Estilos | Etiqueta |
|---|---|---|---|---|
| 1 | Hueco al final de frase | Última negra o última blanca del c. 4 sin ataques nuevos si la batería publica fill ahí | Todos | **[C]** fill entre frases · **[I]** medida |
| 2 | Las síncopas son anticipaciones | Si una sílaba fuerte cae en el «y», el tiempo siguiente queda sin ataque | Pop, rock, funk | **[C, Tan et al.]** |
| 3 | Anticipar 1 y 3, no 2 y 4 | Preferir síncopas en el «y» del 4 y el «y» del 2 (pesos ~0,50–0,55 frente a ~0,35–0,44) | Rock, pop | **[C, Tan et al., Tabla 1]** |
| 4 | Dosis de síncopa | ~20–25 % de las notas fuertes sincopadas en corchea; semicorchea ~10 % y casi nula por encima de 120 BPM | Rock, pop | **[C, Tan et al.]** |
| 5 | La nota anticipada es del acorde siguiente | Si el plan anticipa el cambio en el «y» del 4, la nota en ese «y» elige altura del acorde nuevo | Pop, rock, funk | **[C, ej. Billie Jean]** · **[I]** regla |
| 6 | Pregunta y respuesta | Voz c. 1–2 (hasta el 1 del c. 3), hueco ≥ 2 beats en c. 3; o hueco en la 2.ª mitad del c. 4 | Blues, soul, funk | **[C, blues]** · **[I]** resto |
| 7 | Nota larga sobre acento fuerte | Nota ≥ 2 beats que empieza donde la batería tiene peso alto (crash, ≥ 0,8) | Pop, rock | **[I]** |
| 8 | Densidad complementaria | Si bajo + acordes publican muchos golpes nuevos en el compás, bajar la densidad de la melodía | Todos | **[C, débil]** · **[I]** |
| 9 | Unísono con los hits | Solo en 1 compás marcado (gancho, final); nunca por defecto | Funk, rock | **[I]** · frecuencia **[S]** |
| 10 | Stop-time | Si la banda calla tras un hit, la melodía sigue en el hueco | R&B, soul, jazz | **[C, Floyd]** |

En jazz: la voz anticipa en corchea de swing o tresillo, no en semicorchea recta, y el *trading* es de 4 u 8 compases. **[C, trading]** · **[I]** anticipación.

### 6.2 Lo que haría mal un generador ingenuo

- **Sincopar contra todo:** síncopas en posiciones al azar (también ante 2 y 4) en lugar de anticipaciones. Suena a desplazamiento, no a empuje. **[C, Tan et al.: el rock concentra las síncopas en 4 y 8]**
- **Sincopar y además tocar el tiempo:** el «y» del 4 seguido de otra nota en el 1 anula la anticipación. **[C, definición de Tan et al.]**
- **Anticipar con la nota del acorde viejo:** la nota empujada suena a error cuando llega el acorde nuevo. **[I]**
- **Doblar siempre los hits:** la melodía pierde independencia; el unísono deja de ser un acontecimiento. **[I]**
- **No dejar nunca hueco:** el fill de batería cae encima de la voz y nadie responde a nadie. **[C, fuentes de §2.1]**
- **Semicorcheas a tempo rápido:** por encima de ~120 BPM casi no hay síncopas de semicorchea en el rock. **[C, Tan et al.]**

### 6.3 Papers de generación

- No encontré un generador simbólico de **melodía condicionada a la batería**. Lo publicado va al revés: batería condicionada a la melodía o al acompañamiento (Makris et al. 2022, <https://arxiv.org/pdf/2202.04464>; Dahale et al., ISMIR 2021, <https://archives.ismir.net/ismir2021/latebreaking/000015.pdf>). El más cercano genera primero la batería y luego una melodía sobre ella: «Artificial Neural Networks Jamming on the Beat», <https://arxiv.org/abs/2007.06284> (no lo leí). **[C, existencia]** · **[S]** sobre sus reglas.

## Fuentes

- Ivan Tan, Ethan Lustig y David Temperley, «Anticipatory Syncopation in Rock: A Corpus Study», *Music Perception* 36(4), 2019, pp. 353–370. <https://doi.org/10.1525/mp.2019.36.4.353> (leídas pp. 353–366)
- David Temperley, «Syncopation in Rock: A Perceptual Perspective», *Popular Music* 18(1), 1999, pp. 19–40, vía Language Log (2007). <https://languagelog.ldc.upenn.edu/~myl/languagelog/archives/005154.html> (no leí el artículo)
- Ethan Hein, «Identifying suspensions», 2024. <https://www.ethanhein.com/wp/2024/identifying-suspensions/>
- MusicRadar, análisis de «Good Luck, Babe!». <https://www.musicradar.com/news/chappell-roan-good-luck-babe-theory>
- Guitar Player, «Guitar Fills: What to Play When Your Singer Shuts Up», 9-6-2021. <https://www.guitarplayer.com/lessons/guitar-fills-what-to-play-when-your-singer-shuts-up>
- David Bawiec, «How to Write Better Song Arrangements around Vocals», iZotope, 22-2-2018. <https://www.izotope.com/en/learn/how-to-write-better-song-arrangements-around-vocals.html>
- Wikipedia, «Fill (music)», «Call and response (music)», «Stop-time». <https://en.wikipedia.org/wiki/Fill_(music)> · <https://en.wikipedia.org/wiki/Call_and_response_(music)> · <https://en.wikipedia.org/wiki/Stop-time>
- LibreTexts, *Popular Music* (Western Washington University), «The Blues». <https://human.libretexts.org/Courses/Western_Washington_University/Popular_Music_(Smith)/01:_Readings/1.03:_The_Blues>
- Columbia, Jazz Glossary, «trading eights». <https://ccnmtl.columbia.edu/projects/jazzglossary/t/trading_eights.html>
- Fuentes débiles (vistas en resultados de búsqueda, no leídas enteras): ask.audio, Dummies, Yamaha (bass fills), Paste Magazine, Guitar Tricks.

No consulté manuales de arreglo de referencia (Pease y Pullig, *Modern Jazz Voicings*; Felts, *Popular Music Arranging*), que serían la fuente natural para §3 y §4. **[S]**
