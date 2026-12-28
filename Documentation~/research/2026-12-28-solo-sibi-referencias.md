# Solos de sinte: referencias para Sibi (2026-12-28)

Material de apoyo, no autoridad. Claudio: «¿Cómo mejoramos aún más los solos de Sibi? ¿Qué referencias de sinte podríamos analizar? Se me ocurre Pink Floyd». Sigue a `2026-12-27-solo-sibi/` y a `2026-11-24_solo_de_guitarra_caracteres.md`. **Nada analizado de oído ni programado.** Ideas ✦ IA, sin decidir.

## Referencias

Escuchas de su Last.fm hasta el 18-nov-2026, sumando partes y remasterizaciones. «Por confirmar» = de memoria del agente, sin fuente leída.

| Canción | Escuchas | Con fuente | Qué copiar |
| --- | --- | --- | --- |
| Pink Floyd, Shine On You Crazy Diamond | 98 | Minimoog «brass-like», monofónico, con glide, vibrato con la rueda y delay en la recreación de [MusicRadar](https://www.musicradar.com/news/pink-floyd-best-synth-sound); solo en la parte III ([Sound on Sound](https://www.soundonsound.com/techniques/classic-tracks-pink-floyd-shine-you-crazy-diamond)) | Pocas notas, ataque lento, vibrato tardío |
| Pink Floyd, Any Colour You Like | 60 | Sinte por un bucle largo de cinta; secuencia de Breathe, en re menor ([Wikipedia](https://en.wikipedia.org/wiki/Any_Colour_You_Like)). VCS 3 o [Synthi AKS](https://www.gearnews.com/synths-of-pink-floyd-synth/): las fuentes discrepan | El eco como segunda voz |
| Herbie Hancock, Chameleon | 31 | Dos acordes, si♭ dórico; un solo de ARP Odyssey ([Wikipedia](https://en.wikipedia.org/wiki/Chameleon_(composition))); otra fuente dice Soloist | Solo rítmico sobre dos acordes |
| Edgar Winter, Frankenstein | 20 | ARP 2600; el pitch bend es esencial ([Synthtopia](https://synthtopia.com/content/2023/10/29/recreating-edgar-winters-frankenstein-synth-solo)) | Bend, riff que vuelve |
| ELP, Lucky Man | 8 | Moog con glide en todo el solo; dron en re grave y salto de dos octavas ([Wikipedia](https://en.wikipedia.org/wiki/Lucky_Man_(Emerson,_Lake_%26_Palmer_song))) | Un gesto grande, no muchas notas |
| Daft Punk, Something About Us | 217 | Melodía de sierra tipo metal, sube y baja, a dos voces y con delay de tresillo; recreación de [Reverb Machine](https://reverbmachine.com/blog/how-daft-punk-created-something-about-us/) | Melodía cantable a dos voces |
| Weather Report, Black Market | 32 | Dos ARP 2600 y Oberheim ([Wikipedia](https://en.wikipedia.org/wiki/Black_Market_(Weather_Report_album))) | Tema que vuelve |
| Los Jaivas, La poderosa muerte | 25 | Claudio y Eduardo Parra, minimoog en el disco ([Wikipedia](https://en.wikipedia.org/wiki/Alturas_de_Macchu_Picchu)); si suena un solo en esta canción, por confirmar | Sinte con melodía andina |
| Jarre, Oxygène 4 | 12 | Por confirmar | Gancho corto |
| Genesis, Firth of Fifth | 12 | Instrumento por confirmar | Solo compuesto, con arco |
| Rush, Tom Sawyer | 27 | Sinte y compás, por confirmar | Solo en ostinato |
| La Máquina de Hacer Pájaros, Cómo mata el viento norte | 99 | Sin fuente sobre el sinte | Por oír |

## Cómo mejorar el solo, después de SOLO-1

1. **Arco** (Shine On): grave y con aire, repite, sube, nota larga arriba al final. `Form` no lo tiene; ya propuesto el 24-nov.
2. **Expresión de sinte:** vibrato que entra tarde y bend hacia la nota larga. Con `PitchBendWriter`.
3. **Eco escrito en notas** (Any Colour You Like): repeticiones más flojas a tempo. Las repeticiones chocan al cambiar de acorde: se filtran o se limitan a dos acordes.
4. **Segunda voz** en terceras o sextas (Something About Us), solo en el clímax.
5. **Citar la melodía** de la canción al empezar.
6. **Caracteres** como presets: Flotante (Shine On), Eco (Any Colour), Funk (Chameleon), Monstruo (Frankenstein), Gesto (Lucky Man).

Para el timbre, el motor no escribe rampas de CC (TIMBRE-RAMPAS-1).

## Pruebas de escucha propuestas

- **SOLO-2, caracteres:** los cinco, sobre la misma banda. La siguiente, tras contestar SOLO-1.
- **SOLO-3, expresión:** vibrato tardío, bend, eco y segunda voz, cada uno con y sin.
- **SOLO-4, forma y banda:** arco, cita de la melodía y cuánto baja la banda.
- **Fuera del solo:** DISTANCIA-0 (hecha, sin oír), ronda 3 de «No llegar» (hecha, sin oír), microtiming de la batería (MICROTIMING-1), pedal (DRON-1) y transiciones entre pistas (cola, 2 bis).

Las frases se escriben originales con los rasgos, sin copiar melodías (`2026-12-24-derechos-progresiones-y-melodias.md`).
