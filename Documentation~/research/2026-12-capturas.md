# Capturas — diciembre de 2026

Research, no autoridad. Entradas de `/capturar` cuyo destino principal es MidiGenPlay.

## 2026-12-22 · Polígonos que giran en el círculo de quintas
- **Tipo y origen:** video, AlgoMotion, «Rotating Polygons on the Circle of Fifths | Surprising Results!» (https://youtu.be/V0YH8M6C-VM, 9:47, 27-mar-2024; subtítulos automáticos leídos enteros). Wrapped: https://claude.ai/artifact/ULnufMkhJk3vLJMako6MUS (fuente `2026-12-22_vertice_que_suena_wrapped.html`).
- **Qué es:** un polígono regular gira dentro del círculo de quintas y suena la nota que cruza cada vértice.
- **En sencillo:** triángulo, aumentados (0:00) · cuadrado, disminuidos con séptima (1:17) · pentágono, cromática (2:10) · hexágono, tonos enteros (3:14) · heptágono, cromática al revés (4:06) · octógono y eneágono, como cuadrado y triángulo, al revés y más rápidos (5:04, 6:08) · decágono, dos cromáticas a tritono (7:13) · endecágono, el círculo en sentido contrario (8:09) · dodecágono, las doce a la vez (9:11).
- **Contraste (estado a 2026-12-22):** ✅ los diez resultados, comprobados con un script. Notas a la vez = mcd(lados, 12); golpes por vuelta = mcm(lados, 12). ✅ Ritmos euclidianos: Toussaint, 2005 (https://cgm.cs.mcgill.ca/~godfried/publications/banff.pdf); la clave de bossa 3-3-4-3-3 es un giro de E(5,16).
- **Hallazgo (código leído, sin jugar):** «Key Lift» de Sibi sube al grado 3 de la tonalidad actual. En mayor, tres jugadas vuelven a casa (triángulo); en menor, cuatro (cuadrado). `ALWTTT25/Assets/Scripts/UI/Song Composition/SongCompositionUI.cs:1787`.
- **Consulta cruzada:** Music Lab tiene el disminuido de paso con tres casos (`recursos-armonicos.md:62`) y ninguna casilla para el aumentado; el video no suma caso. MidiGenPlay lee `aug`, `°7` y `ø7`, no tiene escalas simétricas ni gira patrones, y admite 3 contra 4 con tres subdivisiones. Ninguna de las 49 progresiones de ALWTTT usa un aumentado.
- 💡 **Propuestas (aceptadas 1 a 3):**
  1. El giro, junto a los espejos de Sibi y C2 (`ALWTTT25/Docs/reference/ideas/2026-12-22_espejos_sibi_y_c2.md`): figura visible que avanza con Key Lift y rutina giratoria de C2.
  2. Cinco borradores para ALWTTT en `2026-12-22-poligonos/patrones.md`: Triángulo, Cuadrado, Vuelta de quintas, «el pentágono gira» y «tres contra cuatro». Validados por script, sin oír en Unity.
  3. Ejercicio de guitarra «Triángulo y cuadrado» para Music Lab: cuerdas Re-Sol-Si-Mi. La+ 3-2-2-1, 7-6-6-5, 11-10-10-9 y Do♯dim7 2-3-2-3, 5-6-5-6, 8-9-8-9, 11-12-11-12, resolviendo en Rem 3-2-3-1, 7-7-6-5, 12-10-10-10; bucle Rem, La+, Rem, Do♯dim7. Digitación sin probar.
  4. Idea para la web, después de la demo: la rueda como lab junto al metrónomo.
- **Riesgos:** en nivel 3 el motor puede convertir el Vaug en V7 (`ProgressionLevelArranger.cs:252`); la melodía puede cantar Re natural contra el Re♯.
- **Conecta con:** `Bookmarks_Findings_Emotion_Progressions_Rhythm_2026-10-27.md` §2 (euclidianos); la captura «Media vuelta» del mismo día.
- **Fotogramas:** 11 en `_bandeja/capturas/2026-12-22-poligonos/`; propuestos para General · Music theory: 0:40, 3:30 y 9:28.
- **Respuestas de Claudio (22-dic):** acepta las tres propuestas; los cinco patrones, «me gusta» («incluir en alguna paleta existente que tenga sentido»; las baterías, «se imprime»). Sobre el tres contra cuatro: «creo que hay que aprovechar el sistema que creamos con MidiGenPlay, que posibilita composición "matemática"». Sobre el aumentado: «Hay que incluir el aumentado, me parece un bloque básico que no estamos cubriendo.»
- **Hecho:** borradores y pruebas en ALWTTT (`Docs/planning/active/borradores/`), giro y melodía matemática en el plan de espejos, cartas colaborativas y sala del cerebro en `ALWTTT25/Docs/reference/ideas/2026-12-22_cerebro_y_cartas_colaborativas.md`, ejercicio en Music Lab, idea de lab en la web y fila *Pedido GIRO* en la cola.
- **Fotogramas:** tres en las referencias generales, `Music theory`, i 3567–3569 (lote `referencias-visuales/lotes/2026-12-22-c.md`); los otros ocho se quedan en `_bandeja`.
- **Estado:** cerrada. Nada oído en Unity.

## 2026-12-22 · Música y banda de Möbius: frase y espejo

- **Tipo y origen:** video de Levi McClain, «mobius music theory is pretty chill ngl» (17:02, 17-dic-2026, https://youtu.be/TarhJNHfjig). Capturado con `/capturar -full`. Transcripción automática en inglés, leída entera.
- **Wrapped:** «Media vuelta», https://claude.ai/artifact/JXYYBQH459aB6oGHNu2R5w (fuente: [`2026-12-22_media_vuelta_wrapped.html`](2026-12-22_media_vuelta_wrapped.html)).
- **Patrones listos:** [`2026-12-22-espejo/`](2026-12-22-espejo/patrones.md): tres progresiones, una melodía y una batería en 5/4. ✦ IA, comprobados con script; sin importar ni oír en el motor.
- **En sencillo:**
  - Una frase en una cinta con media vuelta sale boca abajo al dar la vuelta (0:14–0:37).
  - Invertir necesita un eje: línea central del pentagrama, círculo de quintas o entre notas (1:17, 5:18–5:58).
  - El canon cangrejo de Bach es retrogradación, no inversión: no es una banda de Möbius (3:42–5:12).
  - Armonía negativa: eje entre tónica y dominante; en do, x → 7−x (6:18–8:18).
  - Ritmo: reflejar la escalera de figuras; 3-3-2 pasa a 6-6-8 o 4-4-6 (8:18–10:07). Compás: 7+6+4+6+5 pasa a 4+5+7+5+6 (14:53).
  - Las parejas de notas sin repetir (78 de 144) forman una banda de Möbius (11:01–14:09).
- **Contraste con el campo (estado a 2026-12-22):**

| Afirmación | Estado | Qué dice el campo | Fuente |
| --- | --- | --- | --- |
| El canon cangrejo no es una banda de Möbius (3:42) | ✅ | Partitura por los dos lados = cilindro. Sí caben los canones 3 y 5 de BWV 1087 | Tony Phillips, Stony Brook (oct. 2016), https://www.math.stonybrook.edu/~tony/whatsnew/oct16/canons/canons.html |
| «Todos los artículos» se equivocan (3:47) | ⚖️ | El error es común, pero Phillips y otros ya lo habían corregido | La misma |
| Las díadas viven en una banda de Möbius (13:54) | ✅ | Es el espacio T²/S²; los unísonos son el borde | Tymoczko, *Science*, 2006, https://dmitri.mycpanel.princeton.edu/voiceleading.pdf |
| «La armonía diatónica es una banda de Möbius» (2:15) | ⚖️ | Solo pares de notas, en cualquier escala; con n notas, un prisma de n dimensiones con la base girada | La misma |
| Armonía negativa: eje tónica–dominante (6:18) | ✅ como técnica | Levy (polaridad), Coleman (nombre), Collier (difusión). Su alcance teórico se discute | Resúmenes de búsqueda; no se leyó a Levy |
| Invertir duraciones y compases (8:18) | 🔸 | Juego propio del autor; la cuenta es coherente, pero cambia la duración (8 → 20 o 14 semicorcheas; 28 → 27 pulsos) | Cálculo del agente |

- **Consulta cruzada (código y notas leídos; nada ejecutado en Unity ni oído):**
  - No hay inversión, retrogradación ni espejo de motivos. `ApplyForm` copia la pregunta y cambia las dos últimas notas (`MelodyFigurePlanner.cs:1277-1343`).
  - El parser lee todos los acordes del espejo con referencia Ionian; `iv6` es mayor, se escribe `ivm6`.
  - `VoiceLeading.cs` mide distancia, no dirección; `LinePlanner.cs` (apagado) evita que la voz superior siga a las fundamentales.
  - Un compás por parte (`SongOrchestrator.cs:182-185`); hay 5/4 y 7/8.
  - 💡 El dórico es simétrico respecto a su tónica: i↔IV, ii↔♭III, v↔♭VII. Su espejo no pide alteraciones.
  - 💡 Con x → 7−x, el V9 se refleja en el ♭VII9: la *backdoor* de Music Lab (`recursos-armonicos.md:59`) es ese espejo. El V7 da iiø7, las notas de ivm6.
  - Ya apuntado: «un eje (el ancla) y voces que se reflejan alrededor de él» ([wormhole](2026-11-26-wormhole-y-neorriemanniana.md)).
- **Propuestas** (✦ IA, en orden; ninguna va antes de SCAT-1, BAJO-LINEA-1 ni INSPIRACION-NOVEDAD-1; se contestan en el wrapped):
  1. **MidiGenPlay, código corto, dentro de FIG-VAR. Empezaría por esta.** `answerShape { Repeat = 0, Invert = 1 }`, al final de `Settings`: en los bloques de respuesta de QuestionAnswer, invertir por grados alrededor de la primera nota, antes del ajuste al acorde. Mismo ritmo y cadencia, sin sorteos nuevos. Pruebas: apagado idéntico; mismo ritmo; intervalos opuestos salvo cadencia (`chordOnStrong=false`); misma semilla, mismo resultado; cierre en la tónica. A/B con ZigZag, Sequence y Leaps, con y sin `climax`. Riesgos: motivos de cuatro notas o menos casi no lo muestran; la respuesta baja de registro.
  2. **ALWTTT, solo contenido.** `Prog_Pop_EspejoHeroico` a `Chord Palette - Core Major`, peso 1.
  3. **ALWTTT, solo contenido.** `Prog_Modal_EspejoDorico` a `Chord Palette - Modal`, peso 1; `Mel_EspejoDorico_8c`, a la biblioteca (literal, solo con esa progresión).
  4. **ALWTTT, solo contenido.** `Prog_Pop_EspejoCincuentas` a `Chord Palette - Pop Ballad`, peso 1 (paleta en borrador; depende de «Suspiro»).
  5. **ALWTTT, solo contenido.** `Pop_TresilloEspejo54_8c` a `DrumPatternPalette-Pop54`, peso 1. El bombo de `Pop_FiveBackbeat54` ya es 6-6-8.
  6. **Music Lab.** Ejercicio de 15 minutos con *Creep*: G–B–C–Cm y su espejo Gm–E♭m–Dm–D; al final, elegir de oído un acorde.
  - **No haría:** carta nueva (repetiría «Suspiro»); generador automático de espejos; 4-4-6 en 7/8 (sin carta); compases cambiantes dentro de una parte.
- **Te cuestiono:** el espejo conserva distancias, no función, y en mayor casi siempre equivale al menor paralelo. Nadie lo oye como espejo. Lo nuevo es la melodía.
- **Fotogramas:** 20 en `_bandeja/capturas/2026-12-22-mobius/`. Propuestos a generales: 4:24, 5:33, 6:34, 6:57, 9:01, 11:27 y 14:08 (Music theory) y 0:35 (Sky).
- **Lo que contestó Claudio (22-dic, en el wrapped):** las tres propuestas, aceptadas; todo lo que suena, «Me gusta».
  - *Creep*: «Interesante, aunque me cuesta el salto entre notas reflejadas y acordes reflejados. Cada nota de cada acorde se reemplaza por su reflejo?» → Sí. Do-Mi-Sol da Sol-Mi♭-Do = Do menor.
  - Cincuentas: «Me encanta y me gustaría incorporarlo a ALWTTT. Puede ser un tipo de carta específico en que el measure 1 sea el basal y el 2 su reflejo. Esta carta necesitaría progresiones de 1 measure y automáticamente calcularía la progresión reflejada en el segundo measure»
  - Melodía: «Mismo concepto, la melodía tendría que ajustarse al reflejo»
  - Batería: «Suena un poco a Bossa Nova»
  - Respuesta: «Suena más interesante, me gusta. Sobretodo, me gustaría conversando entre instrumentos (ej Ziggy la primera, Conito la segunda en bajo)»
  - Sibi: «Creo que este tipo de transformaciones "matemáticas" podrían ser parte de la identidad de Sibi […] me gustaría dejarlo planificado.» C2: «una especie de rutina/protocolo reversa».
  - Corrección: la carta nueva y el espejo automático, que estaban en «No haría», dejan de estarlo: Claudio las quiere, y están planificadas.
- **Hecho (22-dic):** los cinco patrones, como borradores en ALWTTT (`Docs/planning/active/borradores/2026-12-22-espejo.json`), sin crear ni oír en Unity; la respuesta en espejo, en FIG-VAR ([diseño](2026-12-22-espejo/respuesta-en-espejo.md)); el ejercicio de *Creep*, en Music Lab (`Composición/2026-12-22-creep-en-espejo.md`); el plan de Sibi y C2, en `ALWTTT25/Docs/reference/ideas/2026-12-22_espejos_sibi_y_c2.md`.
- **Estado:** en cola, sin fecha. Los ocho fotogramas propuestos, en las referencias generales (i 3559–3566, OK de Claudio el 22-dic).

## 2026-12-22 · Escalas etíopes: tizita, bati, ambassel, anchihoye

- **Contestado por Claudio el 2026-12-26, todo aceptado:** [`2026-12-26-respuestas-suspiro-y-cinco-de-doce.md`](2026-12-26-respuestas-suspiro-y-cinco-de-doce.md).
- **Tipo y origen:** video de Project Nkali, «Why Ethiopian Music Sounds Like Nowhere Else» (6:25, 4-dic-2026, https://youtu.be/Xk1WyAkrqNE). Capturado con `/capturar -full`. Transcripción automática en inglés, leída entera.
- **Wrapped:** «Cinco de doce», https://claude.ai/artifact/E9mLkQRdaoAfTtejapBYus (fuente: [`2026-12-22_cinco_de_doce_wrapped.html`](2026-12-22_cinco_de_doce_wrapped.html)).
- **Patrones listos:** [`2026-12-22-escalas-etiopes/`](2026-12-22-escalas-etiopes/README.md): cuatro melodías `.mid` con su progresión y un ritmo latino. ✦ IA, sin importar ni oír en el motor.
- **Borradores (2026-12-22):** las cuatro melodías y sus progresiones, preparadas en `ALWTTT25/Docs/planning/active/borradores/`. «Cinco Lunas», bati en Psychic Waves y las escalas en las cartas de voz se deciden en el wrapped.
- **En sencillo:**
  - Escalas de cinco notas, los *qeñet*; cambiar una nota cambia el ánimo (0:46–1:28).
  - El sonido está en los huecos: notas pegadas y luego un salto (1:39).
  - *Tizita* es «memoria»: palabra, escala y tipo de canción, agridulce (1:58).
  - Los azmaris, poetas cantores, halagan y se burlan con un violín de una cuerda (2:47).
  - Ethio-jazz de Mulatu Astatke: melodía etíope, acordes de jazz, ritmo latino y vibráfono (3:01–4:03).
  - El Derg (1974) apaga la escena; vuelve por *Éthiopiques*, el cine y el hip hop (4:03–5:28).
- **Contraste (estado a 2026-12-22):**

| Afirmación | Estado | Qué dice el campo | Fuente |
| --- | --- | --- | --- |
| Son cuatro escalas | ⚖️ | Es la cuenta habitual, discutida como sistema cerrado; hay variantes. El video usa bati y anchihoye según Abate, sin decirlo | Weisser y Falceto 2013 (solo introducción), https://www.persee.fr/doc/ethio_0066-2127_2013_num_28_1_1539; Kebede 1971 y Abate 2009 en https://sbmusicology.com/rhythms.html |
| El hueco explica el sonido | ⚖️ | Tizita mayor y bati menor son las pentatónicas comunes; la afinación tradicional no es la del piano | SB Musicology; deducción del agente |
| «Los discos callaron 20 años» | ⚖️ | Censura, toque de queda y exilio, sí; pero siguió en casete (Ali Kaifa, hasta 1990) | https://www.musicinafrica.net/node/15910 (leída en parte), https://worldmusiccentral.org/?p=52712 |
| Mulatu, primer estudiante africano de Berklee | ✅ con una duda | Muy repetido; el año suele ser 1963, alguna fuente 1958 | National Geographic |

- **Propuestas** (✦ IA, en orden; nada va antes de INSPIRACION-NOVEDAD-1 ni de SCAT-1):
  1. **ALWTTT, solo datos. Empezaría por esta.** Copia de `MelodicLeading-Hipnosis` con `restrictToScaleDegrees: 1` y grados 0 2 3 4 6 (bati), para Psychic Waves sobre `Prog_Modal_Dorico_Vamp`, y el vibráfono (idea 37). Banco de cartas, ESTILOS-1, tarea 4.
  2. **MidiGenPlay, código pequeño, dentro de ESCALAS-1.** Que Figura acepte una escala propia: hoy pasa siempre las 7 notas del modo (`MelodyTrackComposer.cs:286-291`), y faltaría ver el ajuste al acorde, que cuenta en 7 grados. Sumar tizita, bati, ambassel y anchihoye a la tabla. Tres ya están en el taller con otro nombre (`Editor/MelodyWorkshopImport.cs:49-50`): pentatónica mayor, pentatónica menor, Hirajoshi = tizita menor.
  3. **ALWTTT, solo datos, después de oírlo.** Carta **«Cinco Lunas»**: Sibi, Jazz, acordes, recompensa, coste 0, +1★, «Cada loop: 1 de Flow a un músico al azar». Vibráfono, en bloque, paleta nueva: vamp de tizita menor ×2, `Prog_Modal_Dorico_Vamp` ×1, `Prog_Jazz_Cantaloupe` ×1. Con ESTILOS-5. Responde al pedido de Claudio del 1-dic (carta de composición «que sube el Flow»). Suma con Tentáculos, Cool Dude, Fantasma y Pino; resta con Kid y El Megáfono.
  4. **Music Lab.** Nodo propio en el árbol de la música: raíz local más jazz que vuelve de EE. UU. No es antepasado del blues.
  5. **Cuaderno de injusticia.** Censura del Derg y casete, junto a la nota de Etiopía 1935–37; con más fuentes.
  6. **Videojuego.** El cantor que se burla en verso y al que los afuerinos no entienden.
  - **No haría:** estilo «Ethio» propio (sería variante de Jazz); ambassel en carta (el frigio está propuesto para Flamenco y Metal); pasar las voces a procedural, que perderían la figura.
- **Te cuestiono:** la escala temperada es solo el esqueleto; faltan afinación, adorno y voz. Usar los nombres pide crédito y escuchar antes el repertorio.
- **Fotogramas:** 17 en `_bandeja/capturas/2026-12-22-musica-etiope/`. Propuestos a generales: 1:10, 1:16, 1:20, 1:50, 4:44 (Music theory) y 2:47 (Instruments).
- **Estado:** semilla.

## 2026-12-21 · Qué hace mala a una canción (enlace)

- **Entrada principal:** ALWTTT, `Docs/reference/ideas/2026-12-capturas.md` (12tone, «What Is Bad Music?», https://youtu.be/vWdcRYJZDec); wrapped https://claude.ai/artifact/UZHRgLvFJ2K3bDv9g5GYmi.
- **Por qué aquí:** la auditoría de tonalidad mide si una nota encaja, no si la música es buena. Toca OPEN-1/2 («no llegar») y el microtiempo (MICROTIMING-1).
- **Estado:** semilla. No cambia la cola.

## 2026-12-21 · IV–iv–I, el suspiro plagal

- **Contestado por Claudio el 2026-12-26, todo aceptado:** [`2026-12-26-respuestas-suspiro-y-cinco-de-doce.md`](2026-12-26-respuestas-suspiro-y-cinco-de-doce.md).
- **Tipo y origen:** video de David Bennett, «Songs that use the Heartbreak Cadence» (12:34, 10-dic-2026, https://youtu.be/W7vy-T1p_Nc; patrocinado por Hooktheory). Capturado con `/capturar -full`. Subtítulos manuales en español, leídos enteros.
- **Lo que dijo Claudio:** «Especial énfasis en aplicaciones para MidiGenPlat y progresiones/técnicas/patrones propuestos».
- **Wrapped:** «El suspiro plagal», con las seis progresiones sonando, https://claude.ai/artifact/EFqKtXj4uG1V6wrmXu4JK1 (fuente: [`2026-12-21_suspiro_plagal_wrapped.html`](2026-12-21_suspiro_plagal_wrapped.html)).
- **Progresiones para importar:** [`2026-12-21_progresiones_plagal_menor.md`](2026-12-21_progresiones_plagal_menor.md).
- **Qué es:** el IV se vuelve menor antes de volver al I. El iv viene prestado del menor paralelo, y una voz baja 6–♭6–5.
- **En sencillo:**
  - Cierra frases (0:14) o va en medio de una vuelta (1:50).
  - La melodía puede tomar notas del menor: ♭6 en «In My Life», ♭3 en «You Won't See Me» (3:37).
  - Con sexta añadida: Oasis, Frankie Valli (4:34).
  - Retrasada con I/5: Muse, «Citizen Erased» (7:16).
  - Terceras en el bajo: 6–♭6–5; con un acorde antes, 1–♭7–6–♭6 (7:52–9:10).
  - Ida y vuelta 5–♯5–6–♭7–6–♭6–5: «No. 1 Party Anthem» (9:10); «Creep», más corta (10:00).
- **Contraste con el campo (estado a 2026-12-21):**
  - ✅ Préstamo modal y línea la–le–sol: práctica descrita en manuales.
  - ⚖️ «No tiene nombre estándar» (11:08): Open Music Theory la llama *plagal sigh* ([esquemas modales](https://viva.pressbooks.pub/openmusictheory/chapter/modal-schemas/), leído en resumen de búsqueda).
  - ⚖️ «Rompe el corazón»: lectura cultural; el video no separa el acorde de la letra.
  - ❓ Cifrado de «No. 1 Party Anthem»: las webs discrepan entre sí; se sigue el del video.
  - Music Lab: IV→iv validado (`recursos-armonicos.md:57`); la línea en el bajo y el aumentado, sin respaldo. Este video no suma caso.
- **Consulta cruzada (código, 2026-12-21; nada ejecutado ni oído):**
  - El iv con sexta se escribe `ivm6`; `iv6` se lee como mayor con sexta (`RomanProgressionParser.cs:471`).
  - El nivel 3 ya mete un iv6 tras el IV, sin mirar si después viene I (`ProgressionLevelArranger.cs:492-504`).
  - La melodía por figuras lleva el tiempo 1 a la ♭6 si está a 4 semitonos o menos (`MelodyFigurePlanner.cs:1028`).
  - La auditoría marca esa ♭6 en rojo porque recibe `null` en lugar del acorde (`MelodyTrackComposer.cs:349`).
  - Los acordes con barra pierden el bajo con un aviso (`RomanProgressionParser.cs:508-513`). Las barras se descartaron en CQ-A1-OBJ2; el pin de inversión existe y no se encontró uso en ALWTTT.
- **Propuestas** (✦ IA, 2026-12-22, en orden; pedidas por Claudio: «cómo utilizar el contenido capturado en cada uno de los proyectos»). Análisis de diseño de ALWTTT leído en docs, datos y código; nada importado ni oído:
  - **Respuesta de Claudio (2026-12-22):** «Me encantó la versión del bajo con línea, y creo que habría que integrarlo.» Pide crear ya la carta y las progresiones como borradores: preparados en `ALWTTT25/Docs/planning/active/borradores/`. El modo de bajo «Línea», **aceptado el 22-dic**: BAJO-LINEA-1 en la cola, justo después de SCAT-1. El final plagal se decide en el wrapped, que ahora se contesta en la propia página.
  1. **ALWTTT, solo contenido. Empezaría por esta.** Importar cuatro (Suspiro, El eje que se rompe, Sube y baja, La escalera larga) y oírlas contra *Creep*, a niveles 1–3, en el Banco. Encaja en ESTILOS-1, tarea 4. «La séptima que cae» y «Por la puerta de atrás» no las metería: repiten *Creep* y *Misty*.
  2. **ALWTTT, solo contenido.** «El eje que se rompe» a `Chord Palette - Core Major`, peso 1 (el iv pasa de 1/13 a 2/14), y la batería `Pop_BaladaSuspiro_8c` a `DrumPatternPalette-Pop44`, tempo máximo 120.
  3. **MidiGenPlay, código pequeño y taller JS.** Respetar el final plagal en la última vuelta. **Hallazgo:** con intensidad 2 o 3, el arreglador parte el I final y mete V7 o ii–V, porque solo mira la cadencia entre el último acorde y el primero (`ProgressionLevelArranger.cs:297`, `:447-470`). Probado con el código real fuera de Unity (semillas 7, 8 y 11). Va antes de la carta. Además, preferir el iv6 del nivel 3 cuando después viene I.
  4. **MidiGenPlay, código pequeño.** Pasar el acorde a la auditoría de la melodía por figuras.
  5. **ALWTTT, solo contenido.** Paleta nueva «Pop Ballad» (El eje ×2; Suspiro, Sube y baja, La escalera y *Creep* ×1) y carta **«Suspiro»**: Sibi, Pop, acordes, recompensa, coste 0, +1★, «Cada loop: 2 de Vibe a un espectador al azar». No toca el tempo (D-TEMPO-1). Cobra el Cautivado que pone la Balada de Ziggy. A favor, Pulpito; en contra, Cool Dude. Encaja en ESTILOS-2, después de medir Cautivar en ESTILOS-0. El 2 está por medir.
  6. **MidiGenPlay, código, sin prisa.** Modo de bajo «línea»: terceras en IV–iv. Aparte de BAJO-NIVELES-1, que evita la ♭6.
  7. **Music Lab, escuchar.** Buscar un caso real de la línea 6–♭6–5 en el bajo.
  - **Patrones de batería, bajo y melodía:** en el mismo archivo de las progresiones.
  - **Límite:** el público puntúa género y papel, no acordes (`SSoT_Audience_and_Reactions.md:206-215`): es sonido, no mecánica (D-MODO-1). Alternativa ya en cola: «Resolver», donde esta cadencia encajaría.
- **Te cuestiono:** el efecto se gasta si sale a menudo; mejor como remate. La sexta, el *backdoor* y el nivel 3 cubren buena parte: lo nuevo es el bajo, y es lo más caro.
- **Conecta con:** JAZZ-1, reglas R4 y R6 ([`ARRANQUE_reglas_de_jazz.md`](../planning/active/ARRANQUE_reglas_de_jazz.md)); ALWTTT, `Prog_Maj_Creep_IVpiv` y `Prog_Balada_Misty`; Music Lab, *All of Me*, *Misty* y *Creep*.
- **Fotogramas:** 16 en `_bandeja/capturas/2026-12-21-cadencia-heartbreak/`. En generales, `Music theory/`: 8:06 (i 3556) y 9:56 (i 3557); el resto, fuera.
- **Estado:** semilla. No cambia la cola (siguiente: SCAT-1).

## 2026-12-20 · El círculo de quintas entero y las notas guía (enlace)

- **Entrada principal:** Music Lab, `Composición/2026-12-capturas.md` (Simon Petermann, https://youtu.be/azVjAf4L29k, sin subtítulos); one-pager https://claude.ai/artifact/VhGXBdZYdEYewoBQ9Bj4hp.
- 💡 agente · **Círculo completo:** no se encontró una regla que genere la vuelta vi–ii–V–I–IV–viiø–V/vi. El *backdoor* y el IV → iv ya están como R4 y R6 en [`ARRANQUE_reglas_de_jazz.md`](../planning/active/ARRANQUE_reglas_de_jazz.md); el círculo, no.
- 💡 agente · **Terceras y séptimas en tiempos fuertes:** `chordOnStrong` (`MelodyFigurePlanner.cs:413`) busca la nota más cercana de la tríada, sin la séptima. Opción nueva, apagada por defecto, para probar a oído.
- **Aviso:** el parser no lee «V/vi»; se escribe III7 o se marca el destino en el editor. Comprobado leyendo el código, sin ejecutar.
- **Estado:** semilla. No cambia la cola.

## 2026-12-20 · Rearmonizar cambiando pocas notas: sus, cromáticos y séptimas

- **Tipo y origen:** video de Tabletop Composer, «Why Your Chords Sound Boring (And How to Fix It)» (22:25, 11-dic-2026, https://youtu.be/n4VQK4qatLU). Capturado con `/capturar -full`. Transcripción automática leída entera, en inglés; las notas se leyeron de los fotogramas.
- **Wrapped:** «Cuatro notas bastan», con las cuatro versiones sonando, https://claude.ai/artifact/AFMHcsMveVduSRmEK4Vpd7 (fuente: [`2026-12-20_acordes_aburridos_wrapped.html`](2026-12-20_acordes_aburridos_wrapped.html)).
- **Qué es:** una misma progresión (C – F – Am – G – C) con el mismo bajo y tres disfraces.
- **En sencillo:**
  - Suspendidos (2:38): cambiar la tercera por la cuarta o la segunda une acordes sin notas comunes (Am – Asus4 – G). En el tiempo 1 tensa; a mitad de compás enlaza (7:16).
  - Cromáticos (9:26): C – C+ – F (sol, sol♯, la), Am – A° – G (mi, mi♭, re), F – F° – Am. La nota ajena resuelve por grado.
  - Séptimas (14:26): sin raíz arriba, séptima en todos y sexta en el último; con novena, fuera la quinta.
  - Voz central una octava arriba para abrir el acorde (20:10).
- **Contraste con el campo (estado a 2026-12-20):**
  - ⚖️ Séptimas nostálgicas: con apoyo experimental (séptima mayor con cuerdas, N = 269, [Lahdelma y Eerola, 2016](https://jyx.jyu.fi/jyx/Record/jyx_123456789_48313)); los autores dicen que la idea es polémica. Leído en resumen de búsqueda, no el artículo entero.
  - ❌ «La séptima sale de la escala que nombra al acorde»: sobre G daría fa♯; él pone fa (18:40). Es la escala de la canción.
  - ✅ con un desliz: en 4:00 el primer F lleva si, cuarta aumentada, no un sus4.
  - ✅ Aumentado de paso I – I+ – IV: práctica conocida ([ejemplos](https://en.wikipedia.org/wiki/Augmented_triad)).
  - Music Lab: disminuido de paso con 3 casos (`recursos-armonicos.md:62`) y final en I6 en cuatro fichas. Sin casilla: sus de paso, aumentado de paso, voicing abierto y ritmo armónico. Este video no suma caso.
- **Consulta cruzada (código, 2026-12-20; nada ejecutado ni oído):**
  - El parser lee sus2, sus4, aug, dim, 6, maj7 y 9 (`RomanProgressionParser.cs:354-515`), y medio compás con `(0.5)`.
  - Ninguna progresión de `Patterns/Chords` de ALWTTT usa sus2, sus4, aumentado ni tríada disminuida.
  - El motor no inserta acordes solo. El taller web sí: `arrange()` hace V7sus4 – V7 y séptimas (`taller_core.js:119-158`); su port es la fila V3.
  - **Riesgo:** en los tiempos 1 y 3 la melodía de figura busca la tríada de la escala (`MelodyFigurePlanner.cs:406-413`) y `FitToChords` se salta los acordes diatónicos (`:957-958`): puede tocar la 3.ª sobre un sus4.
  - **Riesgo:** el bajo Phrases toca siempre la quinta justa (`BassPhrasePlanner.PitchOf`): choca con aum y dim.
  - El «drop 2» intercambia dos notas, no baja una voz (`VoiceLeading.cs:93-114`).
- 💡 **Uso posible aquí (✦ IA), sin probar:** tres A/B de solo datos contra la base:
  - Base: `I (1) – IV (1) – vi (1) – V (1)`
  - Sus: `I (0.5) – Isus4 (0.5) – IV (1) – vi (0.5) – visus4 (0.5) – V (1)`
  - Cromática: `I (0.75) – Iaug (0.25) – IV (0.75) – ivdim (0.25) – vi (0.5) – vidim (0.5) – V (1)`
  - Séptimas: `Imaj7 (1) – IVmaj9 (1) – vim7 (1) – V7 (1)`
  - Para V3: elegir el sitio del acorde nuevo según su función (tiempo 1 tensa, tiempo 3 enlaza) y añadir el sus entre acordes sin notas comunes.
- **Te cuestiono (✦ IA):** el video prueba con piano solo; en un gig, un sus de medio compás puede no oírse.
- **Conecta con:** ALWTTT (taller armónico, niveles), Music Lab (`recursos-armonicos.md`).
- **Fotogramas:** 20 en `_bandeja/capturas/2026-12-20-acordes-aburridos/`; cuatro guardados en las referencias generales, carpeta `Music theory` (6:32 → i 3550, 14:22 → i 3551, 18:40 → i 3552, 20:50 → i 3553; lote `referencias-visuales/lotes/2026-12-20.md`). Los otros 16 se quedan fuera. El wrapped no lleva imágenes, por permiso de carpeta.
- **Para profundizar:** Mark Levine, *The Jazz Piano Book*.
- **Estado:** semilla.

## 2026-12-17 · Modos relativos: siete notas, otra casa

- **Tipo y origen:** video de David Bennett, «Songs that use Relative Modes» (18:14, 6-dic-2026, https://youtu.be/HlpLNrYevwg). Capturado con `/capturar -full`. Subtítulos en español leídos enteros.
- **Wrapped:** «Siete notas, otra casa», con teclado que suena, https://claude.ai/artifact/RWumE4h7DWKeaXXB4EDGkg (fuente: [`2026-12-17_modos_relativos_wrapped.html`](2026-12-17_modos_relativos_wrapped.html)).
- **Qué es:** las canciones pueden cambiar de tónica entre secciones sin cambiar de notas, y no solo entre mayor y su relativa menor.
- **En sencillo:**
  - La relativa menor es una de seis opciones (1:34). La mixolidia es la otra más usada: Elton John, Enya, Duran Duran, Guns N' Roses (2:02–5:17).
  - «Let It Go»: fa menor → mi♭ mixolidio → la♭ mayor, tres colores de oscuro a brillante (5:24).
  - Dórica: «Let's Dance», con dudas por un sol♭ ajeno (7:00).
  - Lo que fija la casa nueva, según él: su dominante mayor (10:21) y cambiar en la frontera entre secciones (12:43).
  - Relativo (mismas notas, otra tónica) no es paralelo (misma tónica, otras notas) (15:55).
- **Contraste con el campo (estado a 2026-12-17):**
  - ✅ con matiz: mayor ↔ relativa menor, el más común ([Doll, 2011](https://www.mtosmt.org/issues/mto.11.17.3/mto.11.17.3.doll.html), solo para el coro que «se abre»). Sin recuento de todos los pares.
  - ⚖️ «No hallé relativas lidias, frigias ni locrias»: candidato lidio, «Man on the Moon» ([Hooktheory](https://www.hooktheory.com/theorytab/view/rem/man-on-the-moon), colaborativo).
  - ⚖️ La dominante «siempre mayor» es consejo, no regla: el IV precede al I más que el V (39,6 % frente a 26,9 %, [de Clercq y Temperley, 2011](https://rockcorpus.midside.com/2011_paper/declercq_temperley_2011.pdf)); en cierres de sección gana V–I ([Temperley, 2011](https://www.mtosmt.org/issues/mto.11.17.1/mto.11.17.1.temperley.php)).
  - ✅ como hábito: el cambio en la frontera ([Hanenberg, 2016](https://mtosmt.org/issues/mto.16.22.2/mto.16.22.2.hanenberg.html)).
  - Ejemplos: siete de ocho coinciden con Hooktheory; «Little by Little» no se confirma.
  - **Lo nuevo:** [S-KEY (2025)](https://arxiv.org/abs/2501.12907) corrige un detector que confundía tonalidades relativas.
  - **Veredicto:** buen mapa práctico; no repetir el «siempre».
- **Consulta cruzada (código, 2026-12-17):**
  - Tónica y modo, por parte (`Data/SongConfig.cs:35-36`); siete modos en orden de rotación (`MusicTheory.Tonality.cs:10-20`).
  - ALWTTT cambia el modo sin mover la tónica (`TonalityEffect`, paralelo) o la tónica sin cambiar el modo (`ModulationEffect`, transposición): `SongCompositionUI.cs:1752-1836`. **El relativo, que mueve los dos, no existe.**
  - `ModulationPlanner.cs:115-188` calcula la dominante del destino y los pivotes; solo lo llaman sus tests.
  - Ninguna de 253 canciones medidas tiene más de una parte (`ALWTTT25/Docs/reference/musica-wrapped/informe.md:154`).
  - **Music Lab:** ningún caso relativo fuera de mayor/menor. El mejor propio es *My Funny Valentine* (do menor → mi♭ mayor, con si♭ 7 en la frontera). Corrige al video: fuera del modo mayor, la dominante mete notas ajenas.
- 💡 **Uso posible aquí (✦ IA):**
  1. Oírlo sin código, en el panel de desarrollo: do jónico → sol mixolidio, la eólico, re dórico, con la progresión fijada.
  2. `RelativeMode` en `ModulationEffect`: tónica = nota del grado; modo = `(modo + grado) % 7`. No combinar con fondos que adoptan modo.
  3. La dominante de aviso, dentro de «Transiciones entre pistas» (`Sesiones_MidiGenPlay.md:101`).
- **Te cuestiono (✦ IA):** el recurso vive en la frontera entre secciones y las canciones tienen una sola. Es además el cambio más sutil: puede no notarse en un gig. Primero el oído.
- **Conecta con:** ALWTTT (`Docs/reference/ideas/2026-11-12_narrador_musical.md:27`, puente); Music Lab (`recursos-armonicos.md`, «Cierre en el relativo mayor»).
- **Fotogramas:** 19 en `_bandeja/capturas/2026-12-17-modos-relativos/`; dos guardados: 9:24 en referencias generales (i 3549) y 9:42 en las de ALWTTT (i 385). Faltan en el wrapped, por permiso de carpeta.
- **Diseño para ALWTTT (✦ IA):** carta «Puente», en `ALWTTT25/Docs/reference/ideas/2026-12-17_modos_relativos.md`. Corrige la objeción de arriba: el loop extra de los Finisher ya es la sección que faltaba, y mejor que `RelativeMode` es cambiar la config solo en ese loop.
- **Playlist:** «Modos relativos», privada, 50 canciones (https://music.youtube.com/playlist?list=PLW0stQdlZDJI); tonalidades y fuentes en [`2026-12-17_modos_relativos_canciones.md`](2026-12-17_modos_relativos_canciones.md).
- **Para profundizar:** Capuzzo, «Sectional Tonality and Sectional Centricity in Rock Music» (2009, solo visto citado); [de Clercq (2021)](https://mtosmt.org/ojs/index.php/mto/article/view/759/173).
- **Estado:** semilla.

## 2026-12-06 · Batería MIDI que suena real: velocidad por vuelta y energía por timbres

- **Tipo y origen:** video de You Suck at Producing, «Writing MIDI Drums that sound REAL (Jazz, Rock, Funk) | You Suck at Drums #6» (10:56, 29-jul-2021, https://youtu.be/ZdYDlzXym7Q). Capturado con `/capturar` (sin wrapped). Es una parodia (un falso profesor de jazz) con una receta de principiante debajo.
- **En sencillo:** kit con varias muestras por velocidad (3:36); velocidad al azar con un rango, distinta en cada vuelta (4:30, 7:30); cuatro clips por energía: intro con aro, A con caja y charles abierto, B con ride, crash, pandereta y fill de toms, salida con menos bombo (5:37–9:19); el bombo donde quieras mientras no choque con la caja (6:15).
- **Consulta cruzada (código, 2026-12-06):**
  - **Velocidad de la batería:** se copia del patrón (`RhythmTrackComposer.cs:715, 766, 870`); el jitter con semilla existe en acordes (`ChordArticulator.cs:32, 666`) y bajo (`BassTrackComposer.cs:278`), no en la batería. `accentContrast` (`RhythmCardConfigSO.cs:52-55`) es fijo.
  - **Energía por sección:** nada cambia aro/caja, charles/ride ni añade percusión; solo tablas de respaldo (`PercussionFallbackTable.cs`). El crash va tras un fill o en el empuje (`DrumPushPlanner.cs:9-15`).
  - **Capas de velocidad del SoundFont:** sin pruebas en ALWTTT (MPTK, `MidiToolkitAdapter.cs:11, 47`); F-METAL-1 ya vio el crash embarrado.
- **Planes de mejora:** `VEL-BATERIA-1` y `ENERGIA-BATERIA-1` en la cola, dentro del frente «batería con vida».
- **Te cuestiono (✦ IA):** el azar puro choca con «previsto = real»: variación con semilla, no ruido. Lo valioso del video es cambiar timbres por sección.
- **Conecta con:** Music Lab, plantilla de Ableton (`ARRANQUE_plantilla_ableton.md`, receta para demos sin Javi); ALWTTT, la energía del público (`Docs/reference/ideas/2026-12-capturas.md`).
- **Estado:** semilla.

## 2026-12-06 · Dennis Chambers: el groove que no se escribe

- **Tipo y origen:** video de Drumeo, «Funk Drumming Masterclass | Dennis Chambers», con Brandon Toews (41:12, 22-jul-2022, https://youtu.be/0I6AbzdyLds). Capturado con `/capturar -full`. **Sin subtítulos:** todo sale de la descripción, los capítulos y la imagen.
- **Wrapped:** «El groove que no se escribe», https://claude.ai/artifact/4AdSnf7yEjH85qGnrfwsyc (fuente: [`2026-12-06_dennis_chambers_wrapped.html`](2026-12-06_dennis_chambers_wrapped.html)).
- **Qué es:** Chambers toca cinco temas (Funkadelic, Scofield, James Brown) y explica el groove de cencerro de «So You Say» (12:22), el fatback (17:35), lo que aprendió con P-Funk (26:50) y qué es el funk (30:00: «una forma de vivir»).
- **Contraste con el campo (estado a 2026-12-06):**
  - ⚖️ «Trabajó con James Brown» (descripción): no; Brown lo invitó a los 13 y su madre dijo que no ([MusicRadar, 2019](https://www.musicradar.com/news/dennis-chambers-sugar-hill-and-parliament-funkadelic-drum-legend-james-brown-would-probably-have-ruined-my-life)).
  - ✅ P-Funk en 1978, con 18 años; Scofield (*Blue Matter*, *Pick Hits Live*), Brecker, Steely Dan, Santana, Wooten. The Jacksons: ❓.
  - ⚖️ «Knee Deep» y «One Nation» son versiones: en el original tocan Bootsy Collins (según el sencillo) y Jerome Brailey.
  - ❓ Trasplante e incendio: solo consta la hospitalización de 2014 por el hígado.
  - ⚖️ Etimología de «fatback»: sin fuente firme (Brown o un ritmo de Nueva Orleans).
  - **Lo nuevo:** sigue en activo; toca con la Mike Stern Band en Baltimore el 11-dic-2026.
- **Consulta cruzada (código, 2026-12-06):**
  - **Notas fantasma:** solo escritas (`o` = 50, `Editor/DrumPatternTextParser.cs:16-18`); `snareGhostNoteChance` oculto y en 0 (`RhythmCardConfigSO.cs:70`), fila V5.
  - **Pocket:** no hay microtiming en batería.
  - **Acento en el uno:** por posición solo en acordes (`ChordArticulator.cs:95-97`).
  - **Cencerro:** alias `CB` (`Editor/LaneShortNames.cs:69`); solo lo usa `FF_LatinSon32_8c` en ALWTTT.
  - **Patrones funk:** 5 en ALWTTT; su paleta no la usa ninguna carta (informe de música, 77,5 % en «Default Mode»).
  - **Bajo con el bombo:** ✅ `BandConnectionTable.cs:78, 92, 108`.
  - **Music Lab:** nada de funk de batería; el único análisis cercano es *Departamento* (ghost notes de guitarra).
- **Planes de mejora:** `MICROTIMING-1` en la cola, dentro del frente «batería con vida»; la paleta funk sin cartas, como idea en ALWTTT.
- **Te cuestiono (✦ IA):** antes del pocket, que suene el funk que ya está escrito. Un desplazamiento al azar suena torpe: por estilo y con semilla.
- **Conecta con:** ALWTTT (`Docs/reference/ideas/2026-12-capturas.md`, fotogramas i 363–364); Music Lab (③ «bajo y bombo encajados» en `recursos-de-arreglo.md`, nodo funk del árbol de la música); referencias visuales i 3287–3288.
- **Para profundizar:** Scofield, *Blue Matter* (1986) y *Pick Hits Live* (1987); Funkadelic, *Uncle Jam Wants You* (1979); Anne Danielsen, *Presence and Pleasure: The Funk Grooves of James Brown and Parliament* (2006).
- **Estado:** semilla.

## 2026-12-06 · Keith Moon: el batería que no llevaba el tiempo

- **Tipo y origen:** video de Drumeo, «The Genius Of Keith Moon», presentado por Brandon Toews (28:16, de hace unos 3 años, https://youtu.be/UAQQX_SrLq0). Capturado con `/capturar -full`.
- **Wrapped:** «El batería que no llevaba el tiempo», https://claude.ai/artifact/Xc1EnJkzMB5ZRehMxGBPD4 (fuente: [`2026-12-06_keith_moon_wrapped.html`](2026-12-06_keith_moon_wrapped.html)).
- **Qué es:** por qué Moon era único. Sus fills duran un compás y a veces **abren** una sección en vez de cerrarla (1:15); durante una etapa tocó sin hi-hat, con bombo, caja y un golpe de china por compás (9:17); decoraba mientras Entwistle, el bajista, llevaba el pulso (13:56); sus fills responden a la voz (15:40); y tocaba para que lo vieran, con Gene Krupa como modelo (19:47).
- **Contraste con el campo (estado a 2026-12-06):**
  - ⚖️ Doble bombo desde 1966, como Ginger Baker; en el jazz lo usaban antes Louie Bellson y Eric Delaney.
  - ✅ Hall of Fame (1990, con The Who) y n.º 2 en la lista de Rolling Stone de 2016.
  - ⚖️ Tocó sin hi-hat, pero no hay fecha exacta ni la cita de Kenney Jones.
  - ❓ La cita de Carl Palmer («completamente original») no aparece.
  - ⚖️ «I Need You» es de Moon, pero el club era el Scotch of St James, no el Ad Lib.
  - ✅ La explosión en los Smothers Brothers (1967).
  - Error de fechas en el video: *New Song* y *Sister Disco* son de 1978, no del directo de 1970 (Music Lab).
  - **Lo nuevo:** murió en 1978, a los 32 años, de una sobredosis de clometiazol, el fármaco para dejar el alcohol.
- **Consulta cruzada (código, 2026-12-06):**
  - **Cascada de Moon:** ya existe como variante del solo (`DrumFillPlanner.cs:518, 678`), solo dentro de BATERÍA-SOLO-1 (`ChainedFills`).
  - **Fills normales:** caen al final del compás y duran medio compás (`DrumFillPlanner.cs:178-186, 455`); no hay fill de entrada de sección.
  - **Groove sin platos:** `kickDensity` y `hatSubdivisionBias` (`RhythmCardConfigSO.cs:69-71`) están ocultos y solo salen en un log; `IsTimeKeeper` existe. Encaja en V5.
  - **Bajo en el fill:** hace hueco, lo sigue o mantiene una nota (`BassAnswerPlanner.cs:31`); nunca lleva el pulso.
  - **Fills que siguen a la voz:** la batería compone primero y no escucha a nadie; es la rebanada 4 de CONEXION-1, con R4-2 abierta.
  - **Tresillos:** una sola subdivisión por patrón en el DSL (`DrumPatternData.cs:22`), sin glifo de tresillo.
  - **ALWTTT:** el batería es Robot C2, con una animación por carta (`MusicianBase.cs:342-370`); sin gestos de fill ni reacción del público. Tuvo 2 de los 82 solos del informe de música.
- **Planes de mejora** (filas de la cola en `planning/active/Sesiones_MidiGenPlay.md`, todas después del 18-dic):
  1. `FILL-ENTRADA-1` — fill de compás entero que abre la sección siguiente y mando de densidad que saque la cascada del solo.
  2. `BATERIA-REDUCIDA-1` — modo sin marcadores de tiempo (bombo, caja, un plato por compás), dentro de V5.
  3. `BAJO-PULSO-1` — modo «Pulse» del bajo mientras la batería decora; va primero que el modo reducido.
  4. `DSL-TRESILLOS-1` (semilla) — tresillos dentro de un patrón.
- **Te cuestiono (✦ IA):** Moon no es un ajuste de la batería, es un reparto de toda la banda. Un batería «Moon» sin nadie que lleve el pulso sonará a caos: `BAJO-PULSO-1` antes que `BATERIA-REDUCIDA-1`. Además, el video es promoción de Drumeo y cita frases que no se encuentran.
- **Conecta con:**
  - ALWTTT: idea del batería como espectáculo (`ALWTTT25/Docs/reference/ideas/2026-12-capturas.md`, 2026-12-06); fotogramas i 354–360 de sus referencias.
  - Music Lab: `recursos-de-arreglo.md` (nuevo, en la raíz) y la prueba sin hi-hat con Javi.
  - Fotogramas generales: referencias visuales i 3283–3286, lote `referencias-visuales/lotes/2026-12-06-b.md`.
- **Para profundizar:** Tony Fletcher, *Dear Boy* (1998); *Live at Leeds* (1970), para oír el reparto entre bajo y batería; la entrevista de Jerry Hopkins en *Rolling Stone* (1972).
- **Estado:** semilla.

## 2026-12-05 · La música de Minecraft: azar, silencio y forma por timbre

- **Tipo y origen:** video de Jaime Altozano, «La idea brillante detrás de la música de Minecraft» (12:32, de hacia 2019, https://youtu.be/9rLc_brC8DY). Capturado con `/capturar -full`.
- **Wrapped:** «El azar que suena a destino», https://claude.ai/artifact/HgD9LB1BNLA4W7FSvdj7Hp (fuente: [`2026-12-05_musica_minecraft_wrapped.html`](2026-12-05_musica_minecraft_wrapped.html)).
- **Qué es:** en un mundo de bloques el juego no sabe si estás en una casa o en una cueva (1:41–3:26), así que la música no puede ir por zonas. C418 la hace sonar **al azar**, con minutos de silencio entre piezas (3:43); cuando coincide con un amanecer parece destino, y los foros ven patrones que no existen (apofenia, 5:27). Eno y la música ignorable (6:36). La pieza «Minecraft» no cambia de armonía: su forma sale del **timbre** (piano con filtro paso bajo que se abre, entran cuerdas, crece y se apaga; 8:49).
- **Contraste con el campo (estado a 2026-12-05):**
  - ✅ La razón del azar: C418 casi lo dice así ([RBMA 2015](https://daily.redbullmusicacademy.com/2015/08/c418-interview)). La wiki da 10–20 min entre pistas, sin verificar en el código.
  - ✅ El sonido no se atenúa tras las paredes (solo con mods).
  - ⚖️ Perlin: cierto hasta la 1.18 (2021); desde entonces, ruido 3D con varios parámetros.
  - ⚖️ Eno: *Ambient 1* (1978) es el primero con la etiqueta, no el primero del género (*Discreet Music*, 1975; Satie, 1917).
  - ❌ «Un solo acorde»: [Hooktheory](https://www.hooktheory.com/theorytab/view/c418/minecraft) da fa♯ mayor con `I – vi6` sobre el mismo bajo: es un **pedal de tónica**, no un acorde.
  - ✅ C418 no partió de Eno: su influencia fue Aphex Twin ([Bandcamp Daily](https://daily.bandcamp.com/features/c418-minecraft-excursions-interview)).
  - **Lo nuevo:** temas por bioma desde 2022; ajuste de frecuencia de la música desde la 1.21.6 (2025); compositores nuevos (Lena Raine, Kumi Tanioka, Aaron Cherof, Amos Roddy).
- **Consulta cruzada (código, 2026-12-05):**
  - **Pedal o dron:** el bajo solo sostiene en el fill (`BassAnswerPlanner.cs:31` `FillMode { Play, Rest, Pedal }`, uso en `:242`); la melodía tiene figura `Pedal` (`MelodyFigurePlanner.cs`); `VampRuntime` (`ChordTrackComposer.cs:40`) solo actúa cuando la parte no tiene progresión. No hay pedal en acordes ni bajo-dron como papel.
  - **Forma por timbre:** MidiGenPlay no escribe CC11, CC74 ni CC1; solo pitch bend (`Composition/Articulation/PitchBendWriter.cs:60`). En ALWTTT, `composeUseLayeredEntrances` (`ShipInteriorManager.cs:59`) se pasa a un interruptor, pero nada del motor lo lee.
  - **Melodía que vuelve entre canciones:** solo dentro de una canción (`ConstrainedMelodyStrategy`, `MelodicStyleSO`). La «firma sonora por jefe» de ALWTTT es idea.
  - **Música al azar con silencios:** la nave de ALWTTT no tiene música (solo grabada en el menú); idea del 17-nov en `ALWTTT25/Docs/reference/ideas/2026-11-17_musica_ambiente_nave.md`.
  - **Base ya escrita:** [`2026-11-17-eno-chilvers-scape.md`](2026-11-17-eno-chilvers-scape.md) (Eno y *Scape*).
- **Planes de mejora** (filas de la cola en `planning/active/Sesiones_MidiGenPlay.md`, todas después del 18-dic):
  1. `TIMBRE-RAMPAS-1` — escritor de rampas de CC (CC11 expresión, CC74 brillo, CC1) con la forma de `PitchBendWriter`: curva por sección (abrir el filtro a lo largo de la parte, fundidos de entrada y salida). Pequeño a mediano. Antes: comprobar qué CC respeta el sintetizador de ALWTTT (MPTK y su SoundFont).
  2. `DRON-1` — pedal como papel: bajo-dron toda la sección (ampliar `FillMode.Pedal` de `BassAnswerPlanner`) y pedal en acordes (la parte superior cambia, el bajo no), que también pide `CONTRASTE-1`. Prueba de oído: la intro de «Minecraft», `I – vi6` sobre fa♯.
  3. `CAPAS-1` — entradas por capas: que un parámetro de la composición (el `composeUseLayeredEntrances` de ALWTTT) decida qué instrumentos entran en cada vuelta. Hoy el interruptor existe y nadie lo lee.
  4. `AMBIENTE-1` — modo ambiente para la nave de ALWTTT: piezas cortas que aparecen al azar con la semilla de la partida y silencios largos entre ellas; a diferencia de Minecraft, el juego sí sabe en qué sala estás. Partir de la investigación de Eno y *Scape*. Tarea compartida con ALWTTT.
  5. `LEITMOTIV-1` (semilla) — un motivo que vuelve entre canciones (firma por jefe o por banda), sobre `ConstrainedMelodyStrategy`.
- **Te cuestiono (✦ IA):** el azar sirve para un sandbox de cien horas, no para un gig: en ALWTTT la música es la mecánica, y el azar solo encaja en la nave. Minecraft además se fue alejando de su solución (biomas, ajuste de frecuencia).
- **Conecta con:**
  - ALWTTT: idea de música de la nave (enlace añadido el 2026-12-06).
  - Music Lab: casilla propuesta ③ «armonía estática» y receta de Auto Filter (`Music Lab/Composición/2026-12-capturas.md`).
  - Islands: la misma receta de ruido por capas (`MapTunables2D.cs`).
  - mundo-islas: el jugador como cribador frente al cribador de Ryan (`ideas/2026-12-04-ryan-curar-mundos-simulados.md`).
  - Fotogramas: referencias visuales i 3273–3282 (`PCG`, `Game Ideas`, `Music theory`), lote `referencias-visuales/lotes/2026-12-06.md`.
- **Para profundizar:** entrevista a C418 en RBMA (2015); notas de Eno en *Ambient 1*; Karen Collins, *Game Sound* (MIT Press, 2008).
- **Estado:** semilla.
