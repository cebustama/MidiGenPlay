# Rangos de tempo: consulta a Music Lab (2026-11-13)

Research, no autoridad. Salió de la sesión de pruebas repetibles (MGP-REPRO-1, D5). Ese día solo se cerró el hueco: Moderate pasó a 121–170. Lo de abajo queda como propuesta para una sesión con prueba de oído (fila «Rangos de tempo con oído» en `planning/active/Sesiones_MidiGenPlay.md`).

## Lo que había

En múltiplos de 10:

| Rango | Antes | Valores que salían |
| --- | --- | --- |
| VerySlow | 70–100 | 70, 80, 90, 100 |
| Slow | 101–120 | 110, 120 |
| Moderate | 131–170 | 140, 150, 160, 170 (el 130 no salía nunca) |
| Fast | 171–200 | 180, 190, 200 |
| VeryFast | 201–240 | 210, 220, 230, 240 |

El rango por defecto de una parte en ALWTTT es Moderate (`SongCompositionUI.cs:137`). Por eso, sin carta de tempo, el juego suena entre 120 y 170.

## Propuesta de Music Lab

| Rango | min–max | Valores (múltiplos de 5) | Etiqueta |
| --- | --- | --- | --- |
| VerySlow | 60–85 | 6 | Largo / Adagio |
| Slow | 90–110 | 5 | Andante |
| Moderate | 115–135 | 5 | Moderato / Allegretto |
| Fast | 140–170 | 7 | Allegro |
| VeryFast | 175–220 | 10 | Vivace / Presto |

**Alternativa mínima, la que se aplicó:** Moderate 121–170.

## Por qué

1. **La música popular se concentra en torno a 120 BPM.** Tres corpus dan una media de unos 120 ([de Clercq 2016](https://www.midside.com/presentations/declercq_2016_cogmir_poster.pdf)). En el top 10.000 de Spotify, lo más común está entre 120 y 130 ([Spotify](https://medium.com/@Spotify/groove-is-in-the-heart-matching-beats-per-minute-to-heart-rate-271a79b7f96a)). *Confirmado.*
2. **Hay varios picos, cerca de 100, 130 y 170**, en una colección de 10.054 MP3 ([R-bloggers 2021](https://www.r-bloggers.com/2021/03/how-do-you-order-songs-on-an-album-album-sequencing-song-tempo-across-musical-genres/)). *Confirmado, pero es una sola colección.*
3. **Las etiquetas italianas no cuadran con las cifras del código.** Las tablas dan Andante 76–108, Allegro 120–156 y Presto 168–200 ([Dolmetsch](https://www.dolmetsch.com/musictheory5.htm)). Además, en el metrónomo solo vale el orden de los términos, no las cifras ([Niedt](https://douglasniedt.com/Tech_Tip_Metronome_Tempo_Markings.html)). *Confirmado.*
4. **Medio tiempo y doble tiempo.** El drum'n'bass va a 170–175 BPM, pero se siente a medio tiempo. El punk y el thrash sí pasan de 200 en negras. *Inferido.* Por eso Music Lab sugiere, en vez de subir los rangos, un atributo de sensación del tempo en la carta: normal, medio tiempo o doble tiempo.
5. **Baladas a 60–80 BPM.** Con un VerySlow que empieza en 70, el tramo 60–69 se queda fuera. *Sin respaldo de corpus.*
6. **Variedad.** Con múltiplos de 10, Slow solo tiene 2 valores. Con múltiplos de 5, cada rango tiene entre 5 y 10. *Inferido.*

## Lo que hay que decidir de oído

- Moderate 115–135 bajaría el tempo de todo el juego. ¿Se quiere eso o es mejor 120–145?
- Pasar a múltiplos de 5 cambia el BPM que sale con cada semilla. No rompe nada, pero no se puede comparar con las partidas de antes.
- Si los rangos cambian, hay que re-anclar `SongOrchestratorSeedTests` (el test de la banda de Moderate).
