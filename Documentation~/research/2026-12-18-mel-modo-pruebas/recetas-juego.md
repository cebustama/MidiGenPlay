# Recetas MEL-MODO-1

Banco de cartas ▸ Test battery ▸ `juego.json` (esta carpeta). O pegar a mano:

## 1 · Phrygian

Solo el acorde de tónica, Ziggy en escalera. ¿Se oye el **♭2 pegado a la tónica** y el modo se reconoce sin el acorde ♭II?

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6
bench progression=MR3_Frigio_Tonica
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6 fig.modeColor=1 fig.modeChance=1
bench progression=MR3_Frigio_Tonica
```

## 2 · Dorian

Igual, en dórico: la **6.ª mayor junto a la 5.ª**. ¿Deja de sonar a menor normal?

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6
bench progression=MR3_Dorico_Tonica
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6 fig.modeColor=1 fig.modeChance=1
bench progression=MR3_Dorico_Tonica
```

## 3 · Lydian

Igual, en lidio: la **♯4 junto a la 5.ª**. ¿Flota, o suena a nota falsa?

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6
bench progression=MR3_Lidio_Tonica
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6 fig.modeColor=1 fig.modeChance=1
bench progression=MR3_Lidio_Tonica
```

## 4 · Mixolydian

Igual, en mixolidio: la **♭7 junto a la tónica**.

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6
bench progression=MR3_Mixolidio_Tonica
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=7 figvary=0 fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6 fig.modeColor=1 fig.modeChance=1
bench progression=MR3_Mixolidio_Tonica
```

## 5 · Order of the pair · resolve or approach

Nuevo. A: cae en el ♭2 y **resuelve** en la tónica. B: sale de la tónica y **se queda** en el ♭2. ¿Valen las dos? ✓ = las dos. ~ = solo una (di cuál). ✗ = ninguna.

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=11 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.density=0.55 fig.syncopation=0.15 fig.modeColor=1 fig.modeChance=1 fig.modeHold=0 fig.modePair=Resolve
bench progression=MR3_Frigio_Tonica
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=11 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.density=0.55 fig.syncopation=0.15 fig.modeColor=1 fig.modeChance=1 fig.modeHold=0 fig.modePair=Approach
bench progression=MR3_Frigio_Tonica
```

## 6 · The mode's note, short or sustained

Nuevo en la pareja: la ♯4 se **sostiene** antes de resolver. ¿Mejor sostenida?

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=11 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.density=0.55 fig.syncopation=0.15 fig.modeColor=1 fig.modeChance=1 fig.modeHold=0 fig.modePair=Resolve
bench progression=MR3_Lidio_Tonica
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=11 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.density=0.55 fig.syncopation=0.15 fig.modeColor=1 fig.modeChance=1 fig.modeHold=1 fig.modePair=Resolve
bench progression=MR3_Lidio_Tonica
```

## 7 · Swing card, question and answer

Los ajustes de la carta Swing de Ziggy, en dórico y con una sola armonía. El motivo se repite **con su intervalo**. ¿Sigue sonando a pregunta y respuesta?

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=71 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.range=1.5 fig.density=0.55 fig.syncopation=0.5 fig.rests=0.25 fig.swing=1 fig.form=QuestionAnswer fig.motifBars=2
bench progression=MR3_Dorico_Tonica
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=71 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.range=1.5 fig.density=0.55 fig.syncopation=0.5 fig.rests=0.25 fig.swing=1 fig.form=QuestionAnswer fig.motifBars=2 fig.modeColor=1 fig.modeChance=1
bench progression=MR3_Dorico_Tonica
```

## 8 · With the real dorian progression

Con im7 – IV9 – im7 – iim7 – IV7, que ya cuenta el modo. En el juego saldrá una u otra según la semilla: ¿**valen las dos**?

Columna A

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=71 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.range=1.5 fig.density=0.55 fig.syncopation=0.5 fig.rests=0.25 fig.swing=1 fig.form=QuestionAnswer fig.motifBars=2 fig.modeColor=1 fig.modeChance=0
bench progression=Prog_Modal_Dorico_Vamp
```

Columna B

```
clear
bench seed=11 bpm=116 voice=VoiceProfile_Pop
drums card=c2_swing_routine fills=4
chords card=wormus_modal push=swing
bass card=starter_finger_bass
melody card=starter_rise_up figbase=defaults figseed=71 figvary=0 fig.figure=ZigZag fig.up=2 fig.down=1 fig.range=1.5 fig.density=0.55 fig.syncopation=0.5 fig.rests=0.25 fig.swing=1 fig.form=QuestionAnswer fig.motifBars=2 fig.modeColor=1 fig.modeChance=1
bench progression=Prog_Modal_Dorico_Vamp
```
