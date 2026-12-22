# Escalas etíopes: melodías, progresiones y ritmo

Research, no autoridad. Sale de la captura del 2026-12-22 ([`2026-12-capturas.md`](../2026-12-capturas.md)); suena en el [wrapped](../2026-12-22_cinco_de_doce_wrapped.html). Melodías y ritmo son del agente (✦ IA): no copian ninguna canción.

**Comprobado con un script:** notas dentro de la escala, duraciones, acordes dentro del modo, longitud y glifos del ritmo. **Sin importar en Unity ni oír en el motor.**

## Las escalas y dónde caben

Notas en do, de las transcripciones de Kebede (1971) y Abate (2009) en [SB Musicology](https://sbmusicology.com/rhythms.html). La afinación tradicional no es la temperada. Grados desde 0, como en `allowedScaleDegrees`.

| Escala | Notas | Modos donde cabe |
| --- | --- | --- |
| Tizita mayor | Do Re Mi Sol La | Ionian (0 1 2 4 5), Lydian (0 1 2 4 5), Mixolydian (0 1 2 4 5) |
| Tizita menor | Do Re Mi♭ Sol La♭ | Aeolian (0 1 2 4 5) |
| Bati mayor | Do Mi Fa Sol Si | Ionian (0 2 3 4 6) |
| Bati menor | Do Mi♭ Fa Sol Si♭ | Aeolian (0 2 3 4 6), Phrygian (0 2 3 4 6), Dorian (0 2 3 4 6) |
| Ambassel | Do Re♭ Fa Sol La♭ | Phrygian (0 1 3 4 5) |
| Anchihoye (Kebede) | Do Re♭ Fa Sol♭ Si♭ | Locrian (0 1 3 4 6) |
| Anchihoye (Abate y el video) | Do Re♭ Fa Sol♭ La | ninguno |

**Cómo importar una melodía:** archivo `.mid` por el importador de melodías, con tónica do, el modo que indica la ficha, 4/4 y subdivisión 2. Si se elige otro modo, corrige notas y rompe la escala.

## Tizita menor

- **Melodía:** [`tizita_menor.mid`](tizita_menor.mid), modo Aeolian, 8 compases.
- **Acordes en do:** Cm9 – A♭maj7 – Cm9 – A♭maj7

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Aeolian

**Progression (paste into the Roman string field):**

```
im9 (2) – VImaj7 (2) – im9 (2) – VImaj7 (2)
```

## Ambassel

- **Melodía:** [`ambassel.mid`](ambassel.mid), modo Phrygian, 8 compases.
- **Acordes en do:** Cm – D♭maj7 – Cm – D♭maj7 – Cm

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Phrygian

**Progression (paste into the Roman string field):**

```
im (2) – IImaj7 (2) – im (2) – IImaj7 – im
```

## Bati mayor

- **Melodía:** [`bati_mayor.mid`](bati_mayor.mid), modo Ionian, 8 compases.
- **Acordes en do:** Cmaj7 – Fmaj7 – Cmaj7 – G7 – Cmaj7

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Ionian

**Progression (paste into the Roman string field):**

```
Imaj7 (2) – IVmaj7 (2) – Imaj7 (2) – V7 – Imaj7
```

## Tizita mayor

- **Melodía:** [`tizita_mayor.mid`](tizita_mayor.mid), modo Ionian, 8 compases.
- **Acordes en do:** C – Am7 – Dm7 – G7sus4 – C

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Ionian

**Progression (paste into the Roman string field):**

```
Imaj (2) – vim7 (2) – iim7 – V7sus4 – Imaj (2)
```

## Ritmo latino con clave

Alternativa a `Bossa_Perc_2m` de ALWTTT, que probaría antes. Necesita un kit con congas (Bossa Percussion Kit).

### Latin_EthioClave_2c

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 2
- Subdivisions: 2
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 84
  2. MuteHiConga (GM 62) — default velocity 92
  3. OpenHiConga (GM 63) — default velocity 88
  4. Claves (GM 75) — default velocity 78
  5. Maracas (GM 70) — default velocity 60

```
x.....x.|x.....x.
..x.....|..x.....
......xx|......xx
x..x..x.|..x.x...
xoxoxoxo|xoxoxoxo
```
