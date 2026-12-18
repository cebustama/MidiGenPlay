# MEL-MODO-1 · batería en el Banco con la voz de Ziggy (2026-12-18)

6 ✓, 1 ~ y una sin marca (la 4, «Same» después de un ✓). Suite de Unity en verde. Bloque de Claudio, tal cual:

```
MEL-MODO-1
1 ✓ Phrygian — B es muchísimo mejor
2 ✓ Dorian — Mucho mejor y bien logrado en B
3 ✓ Lydian — Same
4 · Mixolydian — Same
5 ~ Order of the pair · resolve or approach — No noté la diferencia, honestamente
6 ✓ The mode's note, short or sustained
7 ✓ Swing card, question and answer — Mejor, pero no es mucha la diferencia
8 ✓ With the real dorian progression — Ambas valen y están muy bien!
```

## Lectura (✦ IA)

- **5:** A y B sí son distintas (comprobado nota a nota), pero la nota del modo cae en casi los mismos sitios. El orden no se percibe: `modePair` se queda en Either y no hace falta tocarlo en las cartas.
- **7:** en la carta Swing solo salen 2 parejas en 8 compases (motivo de 2, y la regla respeta la pregunta y la respuesta). Para más efecto: `modeEvery=1`. Sin probar.
- **8:** confirma `modeChance` 0,5 cuando los acordes ya cuentan el modo.

**Aviso sobre los acordes:** por el orden de las líneas de la receta, sonó la carta «TEST Chords» en vez de Wormus Modal. A y B llevaban lo mismo, con el mismo modo y la misma progresión, así que la comparación vale. Corregido en `build_juego.py`: `bench progression=` va al final.
