# Seis progresiones con IV–iv–I, para importar

Research, no autoridad. Salen de la captura del 2026-12-21 (David Bennett, https://youtu.be/W7vy-T1p_Nc); la entrada está en [`2026-12-capturas.md`](2026-12-capturas.md) y suenan en el [wrapped](2026-12-21_suspiro_plagal_wrapped.html).

Comprobado el 2026-12-21 con una copia en Python de las reglas del importador: sufijos dentro de `AllowedSuffixes`, duraciones que suman y notas dentro del acorde. **Sin importar en Unity ni oír en el motor.** Para usar una: copiar su bloque entero (tarjeta y progresión) e importar en el Chord Progression Editor.

El iv con sexta se escribe `ivm6`: `iv6` se lee como mayor con sexta (`RomanProgressionParser.cs:471`). El bajo tocará fundamentales; la «línea de bajo» de cada ficha hoy no se puede pedir.

## Suspiro plagal (4 compases)

- **Origen:** IV–iv–I del video, con la sexta de Oasis. I inicial y duración, del agente.
- **En do:** C – F – Fm6 – C
- **Línea:** Sol – La – La♭ – Sol
- **Línea de bajo (hoy no disponible):** Do – La – La♭ – Sol

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 4
- Default duration (measures): 1
- Reference tonality: Ionian
- Cadence: Plagal

**Progression (paste into the Roman string field):**

```
Imaj – IVmaj – ivm6 – Imaj
```

## El eje que se rompe (8 compases)

- **Origen:** Original del agente: I–V–vi–IV, y la segunda vuelta se rompe hacia el suspiro.
- **En do:** C – G – Am – F – C – G – F – Fm6 – C
- **Línea:** Sol – Sol – La – La – Sol – Sol – La – La♭ – Sol
- **Línea de bajo (hoy no disponible):** Do – Sol – La – Fa – Do – Sol – La – La♭ – Sol

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Ionian
- Cadence: Plagal

**Progression (paste into the Roman string field):**

```
Imaj – Vmaj – vim – IVmaj – Imaj – Vmaj – IVmaj (0.5) – ivm6 (0.5) – Imaj
```

## Sube y baja por la misma escalera (8 compases)

- **Origen:** Del video: «No. 1 Party Anthem», con un compás más al final.
- **En do:** C – C+ – Am – C7 – F – Fm – C
- **Línea:** Sol – Sol♯ – La – Si♭ – La – La♭ – Sol
- **Línea de bajo (hoy no disponible):** Do – Do – Do – Do – Fa – Fa – Do

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Ionian
- Cadence: Plagal

**Progression (paste into the Roman string field):**

```
Imaj – Iaug – vim – I7 – IVmaj – ivm – Imaj (2)
```

## La escalera larga (8 compases)

- **Origen:** Del video: «Make You Feel My Love». Los compases 7–8, del agente.
- **En do:** C – G – B♭ – F – Fm – C – Dm7 – G7
- **Línea:** Do – Si – Si♭ – La – La♭ – Sol – La – Sol
- **Línea de bajo (hoy no disponible):** Do – Si – Si♭ – La – La♭ – Sol – Re – Sol

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 8
- Default duration (measures): 1
- Reference tonality: Ionian

**Progression (paste into the Roman string field):**

```
Imaj – Vmaj – bVIImaj – IVmaj – ivm – Imaj – iim7 – V7
```

## La séptima que cae (4 compases)

- **Origen:** Del video: «Build Me Up Buttercup», en bucle.
- **En do:** C – C7 – F – Fm
- **Línea:** Do – Si♭ – La – La♭
- **Línea de bajo (hoy no disponible):** Do – Si♭ – La – La♭

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 4
- Default duration (measures): 1
- Reference tonality: Ionian

**Progression (paste into the Roman string field):**

```
Imaj – I7 – IVmaj – ivm
```

## Por la puerta de atrás (4 compases)

- **Origen:** De Music Lab: *Misty* simplificada. No sale en el video.
- **En do:** Cmaj7 – Fmaj7 – Fm7 – B♭7 – Cmaj7
- **Línea:** Sol – La – La♭ – La♭ – Sol

**Setup (Roman mode):**

- Time signature: FourFour
- Measures (total): 4
- Default duration (measures): 1
- Reference tonality: Ionian

**Progression (paste into the Roman string field):**

```
Imaj7 – IVmaj7 – ivm7 (0.5) – bVII7 (0.5) – Imaj7
```
