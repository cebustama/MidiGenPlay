# Espejos (sin oír)

Regla 7-x y duraciones 6-6-8: del video. Acordes concretos, melodía, dórico y batería: propuesta del agente.

## Prog_Pop_EspejoCincuentas

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Ionian
- Allowed tonalities: Ionian
- Quality render policy: AsAuthored

**Progression (paste into the Roman string field):**

```
Imaj (1) – vim (1) – IVmaj (1) – Vmaj (1) – im (1) – ♭IIImaj (1) – vm (1) – ivm (1)
```

En Do: Do-Mi-Sol · La-Do-Mi · Fa-La-Do · Sol-Si-Re · Do-Mib-Sol · Mib-Sol-Sib · Sol-Sib-Re · Fa-Lab-Do

Destino: Chord Palette - Pop Ballad, peso 1.

## Prog_Pop_EspejoHeroico

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Ionian
- Allowed tonalities: Ionian
- Quality render policy: AsAuthored

**Progression (paste into the Roman string field):**

```
Imaj (1) – Vmaj (1) – iiim (1) – iim (1) – im (1) – ivm (1) – ♭VImaj (1) – ♭VIImaj (1)
```

En Do: Do-Mi-Sol · Sol-Si-Re · Mi-Sol-Si · Re-Fa-La · Do-Mib-Sol · Fa-Lab-Do · Lab-Do-Mib · Sib-Re-Fa

Destino: Chord Palette - Core Major, peso 1.

## Prog_Modal_EspejoDorico

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Dorian
- Allowed tonalities: Dorian
- Quality render policy: AsAuthored

**Progression (paste into the Roman string field):**

```
im (1) – iim (1) – vm (1) – IVmaj (1) – IVmaj (1) – IIImaj (1) – VIImaj (1) – im (1)
```

En Do: Do-Mib-Sol · Re-Fa-La · Sol-Sib-Re · Fa-La-Do · Fa-La-Do · Mib-Sol-Sib · Sib-Re-Fa · Do-Mib-Sol

Destino: Chord Palette - Modal, peso 1.

## Mel_EspejoDorico_8c (sobre Prog_Modal_EspejoDorico)

(MIDI, inicio, duración), negras:

(60,0,1) (63,1,0.5) (65,1.5,0.5) (67,2,2) (65,4,1.5) (63,5.5,0.5) (62,6,2) (55,8,1) (58,9,0.5) (60,9.5,0.5) (62,10,2) (63,12,0.5) (62,12.5,0.5) (60,13,3) (60,16,1) (57,17,0.5) (55,17.5,0.5) (53,18,2) (55,20,1.5) (57,21.5,0.5) (58,22,2) (65,24,1) (62,25,0.5) (60,25.5,0.5) (58,26,2) (57,28,0.5) (58,28.5,0.5) (60,29,3)

Importador (grado:octava:inicio:duración:velocidad):

```
0:0:0:1:100 2:0:1:0.5:84 3:0:1.5:0.5:84 4:0:2:2:84 3:0:4:1.5:100 2:0:5.5:0.5:84 1:0:6:2:84 4:-1:8:1:100 6:-1:9:0.5:84 0:0:9.5:0.5:84 1:0:10:2:84 2:0:12:0.5:100 1:0:12.5:0.5:84 0:0:13:3:84 0:0:16:1:100 5:-1:17:0.5:84 4:-1:17.5:0.5:84 3:-1:18:2:84 4:-1:20:1.5:100 5:-1:21.5:0.5:84 6:-1:22:2:84 3:0:24:1:100 1:0:25:0.5:84 0:0:25.5:0.5:84 6:-1:26:2:84 5:-1:28:0.5:100 6:-1:28.5:0.5:84 0:0:29:3:84
```

### Pop_TresilloEspejo54_8c

**Setup (configure in Grid mode):**

- Time signature: FiveFour
- Measures: 8
- Subdivisions: 2
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 92
  2. SideStick (GM 37) — default velocity 84
  3. ClosedHiHat (GM 42) — default velocity 60
  4. AcousticSnare (GM 38) — default velocity 84

```
x.x.x.x.x.|x.x.x.x.x.|x.x.x.x.x.|x.x.x.x.x.|x.x.x.x.x.|x.x.x.x.x.|x.x.x.x.x.|x.x.x.x...
x..x..x...|x..x..x...|x..x..x...|x..x..x...|x..x..x...|x..x..x...|x..x..x...|x..x......
xoxoxoxoxo|xoxoxoxoxo|xoxoxoxoxo|xoxoxoxoxo|xoxoxoxoxo|xoxoxoxoxo|xoxoxoxoxo|xoxoxo....
..........|..........|..........|..........|..........|..........|..........|......xxxX
```

Destino: DrumPatternPalette-Pop54, peso 1.
