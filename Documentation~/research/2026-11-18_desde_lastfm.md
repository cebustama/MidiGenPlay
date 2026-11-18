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

Datos en `D:\Projects\lastfm\tempo_tono.json` (scripts `acousticbrainz.py` y `tempo_tono.py`). Hay dato para 2.180 temas, que suman 15.488 escuchas (**el 11 %**; muestra sesgada hacia lo que había en AcousticBrainz). Comprobado contra lo conocido, la **tonalidad falla** («Telefonía»: da La en vez de Mi; «Little Wing»: la relativa) y el **BPM sale doble** en algunos casos. Valen los repartos y las medianas, no los temas sueltos.

### 3.1 Rangos de tempo: un dato para la prueba de oído pendiente

La fila «Rangos de tempo con oído» (`planning/active/Sesiones_MidiGenPlay.md`) y `research/2026-11-13_rangos_de_tempo_music_lab.md` dejan la decisión a una prueba de oído. Esto le da un dato: cómo caería lo que Claudio escucha en cada tabla.

| Rango | Hoy (código) | % de sus escuchas | Propuesta Music Lab | % de sus escuchas |
| --- | --- | --- | --- | --- |
| VerySlow | 70–100 | 24,9 | 60–85 | 5,5 |
| Slow | 101–120 | 29,8 | 90–110 | 36,3 |
| Moderate | **121–170** | 41,0 | 115–135 | 33,7 |
| Fast | 171–200 | 4,2 | 140–170 | 22,1 |
| VeryFast | 201–240 | 0,0 | 175–220 | 2,4 |

Para la propuesta de Music Lab, los huecos entre rangos (86–89, 111–114…) se repartieron por el punto medio.

- **La mediana de lo que escucha es 117 BPM** (cuartiles 100 y 137), justo **por debajo** del Moderate de hoy (121–170), que es el rango por defecto de una parte en ALWTTT. Con los rangos de hoy, el juego suena casi siempre más rápido que lo que escucha Claudio.
- Con la propuesta de Music Lab, sus escuchas se reparten en tres rangos casi iguales (Slow, Moderate y Fast, 22–36 % cada uno). Con la tabla de hoy, Fast y VeryFast casi no se usan (4 %).
- Ojo: el error de octava infla los extremos. Plegando todo a 80–160, la mediana es 112.
- Por estilo (mediana en BPM): hip-hop y beats 99, funk 112, rock chileno 112, rock argentino 113, electrónica 113, folk y nueva canción 125 (o 114 plegado), rock clásico 127, metal e industrial 129. Son rangos candidatos para los Estilos (I1).

### 3.2 Mayor o menor por estilo

AcousticBrainz solo distingue mayor y menor, no el modo, así que no dice nada sobre Dórico frente a Eólico (`ARRANQUE_tonalidades_nuevas.md`). Lo que sí dice:

| Estilo | % en menor |
| --- | --- |
| Folk, trova y nueva canción | 33 |
| Hip-hop y beats | 36 |
| Funk y soul | 37 |
| Rock chileno | 38 |
| Rock argentino | 38 |
| Rock clásico y psicodélico | 45 |
| Electrónica y ambient | 49 |
| Jazz y fusión | 49 |
| Bandas sonoras de juegos | 57 |
| Metal e industrial | 76 |

Para un Estilo, esto sería el peso de `RandomMajorish` frente a `RandomMinorish`. Es una propuesta: no hay que copiar el gusto de Claudio, pero es un punto de partida medido.

**Tonalidades:** en el funk y el rock chileno manda Mi mayor (la cuerda grave al aire). Si un Estilo fija la raíz, Mi y La son las naturales para el funk de bajo.

### 3.3 Lo que no sirve

Los clasificadores de alto nivel (feliz, triste, relajado, instrumental) dan cosas poco creíbles (el 59 % «instrumental»). No se usan.

## Para qué no es esto

No es una regla: es una referencia de lo que le gusta oír a quien diseña el juego. La decisión de los rangos sigue siendo de oído, en MUSICA-1 o después de la demo.
