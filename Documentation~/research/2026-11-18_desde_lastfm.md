# Desde Last.fm: lo que escucha Claudio, como datos para MidiGenPlay (2026-11-18)

Research, no autoridad. Sale del análisis de las 138.731 escuchas de Claudio en Last.fm (sep 2010 – feb 2026), en `D:\Projects\lastfm`. Informe en `informe.md` y wrapped privado (https://claude.ai/artifact/GshrxG27CcJu5BhvuGtJjd). Claudio pidió aprovecharlo sobre todo para Music Lab, MidiGenPlay y ALWTTT. Los datos viven en el proyecto lastfm; aquí van las conclusiones y para qué sirven.

Respaldo: las escuchas y los tags son **Confirmado**. El tempo y la tonalidad salen del análisis automático de AcousticBrainz (Essentia, 2015–2022), que es **Inferido**: el BPM falla a menudo por un factor 2 y la tonalidad se confunde con la relativa o la quinta. Además, solo da mayor o menor, nunca el modo. Sirven para calibrar rangos y repartos, no para fijar una canción.

## 1. Estilos con identidad (I1, sesión 6 de la cola)

El asset Estilo agrupa ritmo, acordes, bajo, melodía, instrumentos y tempo. Para los primeros estilos, en vez de inventar categorías, se pueden sacar de grupos reales de lo que Claudio escucha. Cada grupo trae un tempo y un reparto mayor/menor medidos (sección 3):

| Estilo candidato | Artistas de referencia (en su escucha) | Qué pediría al motor |
| --- | --- | --- |
| Funk-rock | Chancho en Piedra (n.º 1 en 16 de 17 años), Los Tetas, RHCP, Primus | Bajo por frases en Slap, batería de funk con ghosts (V5), acordes de 7.ª y 9.ª |
| Funk espacial / jazz-funk | Jamiroquai, Herbie Hancock, Stevie Wonder, Weather Report | Comping que escucha los acentos (V4), ii–V, nivel armónico 2–3 |
| Rock argentino | Spinetta, Charly García (Serú Girán), Cerati | Progresiones con préstamos modales, melodía por figura |
| Nueva canción / andino | Violeta Parra, Víctor Jara, Inti-Illimani, Los Jaivas, Nano Stern | Compás 6/8 con 3/4 (sesquiáltera): pide la agrupación métrica (`IDEA_agrupacion_metrica.md`) |
| Lo-fi / beats | Nujabes, ChillHoop, Lofii, Mac Miller | Tempo lento, swing en el charles, acordes de 7.ª y 9.ª en bucle |
| Ambient generativo | Brian Eno, Aphex Twin (*SAW 85–92*), NIN *Ghosts I–IV* | La línea «Semillas de Eno» (`research/eno-musica-generativa/`) |
| Industrial | Nine Inch Nails (n.º 1 de 2025 y 2026) | Kits industriales, distorsión, modo menor |
| Banda sonora de juego | Darren Korb, Disasterpeace, Lena Raine, Yasunori Mitsuda | Vamp con melodía por figura; la nave de ALWTTT |

Es una propuesta ✦ IA. Cuáles entran y con qué nombre lo decide Claudio en la sesión de I1.

## 2. Ritmos que faltan

La nueva canción y Los Jaivas piden **cueca y chacarera**: alternan 6/8 y 3/4 (la sesquiáltera, el mismo linaje que el árbol evolutivo de Music Lab). Es justo lo que pide la agrupación métrica (MGP-METER-1). El generador de ritmos de batería tiene tumbao, son y samba, pero ningún ritmo del Cono Sur. Candidato para el Taller de batería cuando entre la agrupación métrica.

## 3. Tempo y tonalidad de lo que escucha

Datos en `D:\Projects\lastfm\tempo_tono.json` (scripts `acousticbrainz.py` y `tempo_tono.py`). Hay dato para 2.810 temas, que suman 27.463 escuchas (**el 20 %**). La muestra está sesgada hacia lo que había en AcousticBrainz. Comprobado contra lo conocido, la **tonalidad falla** («Telefonía»: da La en vez de Mi; «Little Wing»: da la relativa) y el **BPM sale doble** en algunos casos. Valen los repartos y las medianas, no los temas sueltos.

### 3.1 Rangos de tempo: un dato para la prueba de oído pendiente

La fila «Rangos de tempo con oído» (`planning/active/Sesiones_MidiGenPlay.md`) y `research/2026-11-13_rangos_de_tempo_music_lab.md` dejan la decisión a una prueba de oído. Esto le da un dato: cómo caería lo que Claudio escucha en cada tabla.

| Rango | Hoy (código) | % de sus escuchas | Propuesta Music Lab | % de sus escuchas |
| --- | --- | --- | --- | --- |
| VerySlow | 70–100 | 24,9 | 60–85 | 5,7 |
| Slow | 101–120 | 28,2 | 90–110 | 35,0 |
| Moderate | **121–170** | 42,3 | 115–135 | 33,8 |
| Fast | 171–200 | 4,5 | 140–170 | 22,9 |
| VeryFast | 201–240 | 0,0 | 175–220 | 2,5 |

Los huecos de la propuesta (86–89, 111–114…) se repartieron por el punto medio.

- **La mediana de lo que escucha es 119 BPM** (cuartiles 100 y 139), justo por debajo del Moderate de hoy (121–170), que es el rango por defecto de una parte en ALWTTT. Con los rangos de hoy, el juego suena casi siempre más rápido que lo que escucha Claudio.
- Con la propuesta de Music Lab, sus escuchas se reparten en tres rangos casi iguales (Slow, Moderate y Fast, entre el 23 y el 35 %). Con la tabla de hoy, Fast y VeryFast casi no se usan (4,5 %).
- Ojo: el error de octava infla los extremos. Plegando todo a 80–160, la mediana es 113.
- **Mediana por estilo (BPM):** hip-hop y beats 100, funk 112, rock chileno 112, rock argentino 115, electrónica 118, folk y nueva canción 121, metal e industrial 125, rock clásico 126. Son rangos candidatos para los Estilos (I1).
- En 2022, los años del lo-fi, la mediana baja a 104.

### 3.2 Mayor o menor por estilo (audio)

AcousticBrainz solo distingue mayor y menor, no el modo, así que no dice nada sobre Dórico frente a Eólico (`ARRANQUE_tonalidades_nuevas.md`). En total, el 44 % en menor; del 53 % de 2010 baja a cerca del 40 % (2018–2024) y vuelve al 46 % en 2025.

| Estilo | % en menor |
| --- | --- |
| Folk, trova y nueva canción | 34 |
| Rock argentino | 35 |
| Rock chileno | 35 |
| Hip-hop y beats | 38 |
| Funk y soul | 38 |
| Rock clásico y psicodélico | 41 |
| Jazz y fusión | 47 |
| Electrónica y ambient | 51 |
| Bandas sonoras de juegos | 56 |
| Metal e industrial | 75 |

Para un Estilo, esto sería el peso de `RandomMajorish` frente a `RandomMinorish`: un punto de partida medido, no una regla. Ojo: los cifrados (§4) dan más menor que el audio, porque el método que estima la tonalidad del cifrado lee como menores muchas canciones en la relativa. Para el reparto, mejor el audio.

Los clasificadores de alto nivel de AcousticBrainz (feliz, triste, relajado, instrumental) dan cosas poco creíbles (el 59 % «instrumental»). No se usan.

## 4. Armonía: los acordes de sus artistas (Chordonomicon)

Fuente: **Chordonomicon** (Kantarelis et al. 2024, https://doi.org/10.48550/arXiv.2410.22046): cifrados de Ultimate Guitar de 679.807 canciones, con secciones y el ID de Spotify. Licencia **CC BY-NC 4.0**: se usa para medir y diseñar; no se copia nada del dataset al paquete. Script `D:\Projects\lastfm\scripts\armonia.py`, datos en `armonia.json`.

**Cruce por artista**, porque el dataset no trae títulos. Primero, el ID de Spotify de cada artista (Wikidata y MusicBrainz). Luego, todas sus canciones del dataset; cada artista pesa por las escuchas de Claudio, y uno con menos de 5 canciones solo por la parte que cubre. Resultado: 823 artistas y 28.102 canciones, que cubren el **75 %** de las escuchas de sus 1.300 artistas principales. Faltan Chancho en Piedra, Los Tetas, Inti-Illimani, Víctor Jara y La Máquina de Hacer Pájaros (sin ID o sin cifrados). La línea base es el dataset entero, una canción = un voto. Los cifrados son de aficionados y la tonalidad se estima: todo es **Inferido**, pero el método es el mismo en las dos columnas, así que la comparación vale.

### 4.1 Su vocabulario frente al promedio

| Medida | Su escucha | Dataset |
| --- | --- | --- |
| Acordes de 7.ª de dominante | 6,4 % | 4,0 % |
| m7 | 4,1 % | 2,4 % |
| maj7 | 2,3 % | 1,4 % |
| Quintas (power chords) | 3,8 % | 1,3 % |
| Acordes fuera de la tonalidad | **15,4 %** | 8,3 % |
| Acordes distintos por canción | 6,8 | 5,9 |
| Canciones con ♭VII (en mayor) | 12,6 % | 8,7 % |
| Canciones con ♭III (en mayor) | 7,5 % | 4,0 % |
| Canciones con ♭VI (en mayor) | 7,5 % | 5,6 % |

Lo que escucha Claudio tiene casi **el doble de acordes fuera de la tonalidad** y entre 1,6 y 3 veces más séptimas y quintas que el promedio de Ultimate Guitar. Los préstamos que más le gustan son ♭VII, ♭III y ♭VI. Es la paleta que el taller armónico ya tiene en perillas (`bVI7Menor` y otras); es un dato para el peso de cada adorno en V3.

### 4.2 Vocabulario por estilo (para los Estilos, I1)

| Estilo | Fuera de tono | 7 | m7 | maj7 | Quinta | Acordes por canción |
| --- | --- | --- | --- | --- | --- | --- |
| Jazz y fusión | 19 % | 15 % | 11 % | 5 % | 0,5 % | 8,6 |
| Rock argentino | 19 % | 5 % | 6 % | 3 % | 3 % | 7,5 |
| Metal e industrial | 18 % | 2 % | 1,5 % | 1 % | **11 %** | 6,8 |
| Rock clásico y psicodélico | 16 % | 8 % | 3 % | 2 % | 3 % | 7,2 |
| Funk y soul | 16 % | 9 % | 7 % | 3 % | 2,5 % | 7,3 |
| Rock chileno | 15 % | 6 % | 2,5 % | 1 % | 1,6 % | 6,6 |
| Bandas sonoras de juegos | 14 % | 4 % | 3 % | 2 % | 1,4 % | 7,2 |
| Electrónica y ambient | 13 % | 3 % | 4 % | 2 % | 1,4 % | 5,9 |
| Hip-hop y beats | 12 % | 4 % | **10 %** | **6 %** | 0,8 % | 5,2 |
| Folk, trova y nueva canción | 11 % | 9 % | 4 % | 2 % | 0,4 % | 6,0 |

Cada fila es una receta de vocabulario para un Estilo: el hip-hop vive de m7 y maj7 con pocos acordes; el metal, de quintas en menor; el jazz, de todo.

### 4.3 Progresiones que son más suyas que del promedio

Progresiones de cuatro acordes que aparecen en al menos cinco de sus artistas y son entre 3 y 7 veces más frecuentes en su escucha que en el dataset. Los grados en menor van relativos a la tónica menor (♭III, ♭VI y ♭VII son los del menor natural; V mayor es el de la menor armónica).

| Familia | Ejemplo (en La menor) | Veces más que el promedio | Artistas |
| --- | --- | --- | --- |
| **El giro latino en menor:** i – I7 – iv, con V7 | Am – A7 – Dm – E7 | 3–7× | Macha y el Bloque Depresivo, Chico Trujillo, Violeta Parra, Natalia Lafourcade, Jorge Drexler, Pedro Aznar |
| **Descenso cromático a la dominante:** ♭VII – VI – ♭VI – V | G – F# – F – E | 5,6× | Jimi Hendrix, Pink Floyd, Led Zeppelin, The Who |
| **El ♭II frigio:** ♭III – ♭II – ♭VII – ♭VI | C – B♭ – G – F | 5× | Red Hot Chili Peppers, Led Zeppelin, Nine Inch Nails, Soda Stereo, Cerati |
| **Modal con v menor:** ♭VI – v – ♭III – ♭VII | F – Em – C – G | 5,5× | Pink Floyd, Cerati, Radiohead, Sigur Rós |
| **Riff de V y ♭VII** | E – G – E – G | 3× | Hendrix, Zeppelin, Faith No More, Radiohead |

El **giro latino** es el hallazgo más útil: es la armonía del bolero, la cumbia y la nueva canción, y lo comparten justo sus artistas latinoamericanos. Es candidato a paleta de un Estilo latino (falta comprobar si ya existe en el catálogo de progresiones). El ♭II y el descenso cromático son la paleta oscura del rock que escucha (NIN, Zeppelin, Hendrix).

## Para qué no es esto

No es una regla: es una referencia de lo que le gusta oír a quien diseña el juego. La decisión de los rangos sigue siendo de oído, en MUSICA-1 o después de la demo.
