# Receta de bossa

Aprobada por Claudio el 2026-12-20 (CUARTAS-1, pruebas 5 y 6 del Banco): «B suena MUY bossa, está increíblemente logrado y creo que encontramos una receta». Punto de partida para toda bossa nueva. Lo medido sale de los assets y de `cuartas.js`; el porqué es lectura ✦ IA.

## La receta

| Pieza | Qué | Dónde está |
|---|---|---|
| Acordes: figura | `Bossa`: nota grave en 1 y 3; notas de arriba en 1, 2 y el «y» de 3, que se sostiene hasta el compás siguiente | `ChordArticulator.BossaTemplate` |
| Acordes: voces | Cuartas de 4 notas, sin deslizar | `quartal size=4, slide=Off` |
| Bajo | Contrabajo en negras: fundamental, quinta, octava, quinta, con aproximación al acorde siguiente | `BassCard_BossaRoot` |
| Batería | Kit de percusión; bombo en 1, «y» de 2, 3 y «y» de 4; aro con clave de dos compases; shaker en semicorcheas | `Bossa_Perc_2m` |
| Voz | Notas largas y pocas (densidad 0,25; notas tenidas 0,4; ligadas 0,35), timbre «Tierno y calmado» | `MelodyCardConfig_Balada` con `form=Free` |
| Progresión | Un movimiento de medio tono como gancho, y la cadencia solo al final | `Prog_Bossa_Luminosa`, `Prog_Bossa_MedioTono` |
| Tempo | 126 | receta del Banco |

## Por qué funciona

1. **Cada uno tiene su sitio.** En cuartas, ningún acorde de las dos progresiones lleva la fundamental; en terceras la llevan todos. Con cuartas solo la toca el contrabajo.
2. **El color va siempre puesto.** Los mayores quedan 3-6-9-5 y los menores 11-♭7-♭3-5: sextas, novenas y oncenas sin escribirlas en la progresión.
3. **El medio tono se oye en el bajo, no en bloque.** En Medio Tono, al ir de im7 a ♭IImaj7 tres notas se quedan quietas y la cuarta sube un semitono. En toda la progresión las voces recorren 14 semitonos, frente a 27 en terceras.
4. **La síncopa tiene un solo dueño arriba.** El acorde del «y» de 3 queda sonando sobre un bajo en negras muy regular, y en el segundo compás coincide con el aro.
5. **La voz no compite.** Canta poco y largo, y deja oír la figura de los acordes.

**Lo que no es la causa:** que las cuartas se muevan menos. En Luminosa recorren más (57 semitonos frente a 41) y es la que más gustó. Ahí pesan más los puntos 1 y 2.

## Al hacer una bossa nueva

- Empezar por la tabla entera y cambiar **solo la progresión**.
- Mantener la fundamental fuera del acorde: si el bajo no está sonando, se pierde la armonía.
- Las terceras siguen valiendo como variante (las dos pruebas fueron ✓).
- Sin probar: otros tempos, las cuartas deslizándose en bossa y qué pieza pesa más. Para saberlo, quitar una cada vez.
