# Biblioteca inicial de fills y revisión de reglas (Music Lab, 2026-11-12)

Para la sesión «acentos y fills» (`planning/active/ARRANQUE_acentos_y_fills.md`). Propuesta sin oír: todo esto hay que escucharlo.

**Etiquetas.** [C] Confirmado (rejilla, código o fuente citada). [I] Inferido. [S] Sin respaldo.

**Lo que tienen debajo** (leído en `ALWTTT25/Docs/reference/taller-bateria/patrones.json`) [C]:

- Las paletas mezclan resoluciones: `CompoundSwing` tiene grooves con subdivisions 1, 2 y 3; `SyncopatedPocket` 3 y 4; `WaltzLilt` 2, 3 y 4; `OddMeterAngular` 2, 3 y 4.
- Los grooves con subdivisions 3 son swing en tresillos (`SP_Jazz8c`, `WL_JazzWaltz`, `OM_TakeFiveSwing`). Bajo un groove de swing, un fill de semicorcheas rectas choca.
- Los 5/4 de `OddMeterAngular` agrupan 3+2: bombo en los pulsos 1 y 4.

## 1. Biblioteca de fills

Convenciones de toda la biblioteca:

- Un compás. La primera mitad va vacía cuando el fill es de medio compás.
- Sin crash: lo pone el motor en el 1 siguiente.
- Velocidades: `o` = 50, `x` = la del carril, `X` = 120. Pongo la caja a 95 para que `o → x → X` sea un crescendo de tres escalones.
- Bombo `BassDrum1` (GM 36), el mismo de los grooves.
- Toms: `HighTom` (50), `LowMidTom` (47) y `HighFloorTom` (43). Así se oyen tres alturas claras.
- Cada payload se pega solo, desde **Setup** hasta el cierre del bloque.

Resumen:

| Fill | Paleta | Compás / subdiv. | Empieza en | Peso |
| --- | --- | --- | --- | --- |
| `FILL_FourOnTheFloor_SnareRoll2` | FourOnTheFloor | 4/4 · 4 | pulso 3 | 1.0 |
| `FILL_FourOnTheFloor_TomDown2` | FourOnTheFloor | 4/4 · 4 | pulso 3 | 1.0 |
| `FILL_FourOnTheFloor_Beat4Pickup` | FourOnTheFloor, SyncopatedPocket | 4/4 · 4 | pulso 4 | 1.0 |
| `FILL_FourOnTheFloor_EighthsFullBar` | FourOnTheFloor | 4/4 · 2 | pulso 1 | 0.4 |
| `FILL_SyncopatedPocket_GhostLinear` | SyncopatedPocket | 4/4 · 4 | pulso 3 | 1.0 |
| `FILL_SyncopatedPocket_OpenHatPickup` | SyncopatedPocket | 4/4 · 4 | pulso 4 | 1.0 |
| `FILL_SyncopatedPocket_SwingTriplets` | SyncopatedPocket (solo bajo swing) | 4/4 · 3 | pulso 3 | ver nota |
| `FILL_WaltzLilt_Beat3Roll` | WaltzLilt | 3/4 · 4 | pulso 3 | 1.0 |
| `FILL_WaltzLilt_TomsTwoBeats` | WaltzLilt | 3/4 · 2 | pulso 2 | 0.6 |
| `FILL_CompoundSwing_SecondHalfDown` | CompoundSwing | 6/8 · 2 | corchea 4 | 1.0 |
| `FILL_CompoundSwing_EighthTomTriplet` | CompoundSwing | 6/8 · 1 | corchea 4 | 1.0 |
| `FILL_OddMeterAngular_LastTwo` | OddMeterAngular | 5/4 · 4 | pulso 4 | 1.0 |
| `FILL_OddMeterAngular_ThreeThreeHemiola` | OddMeterAngular | 5/4 · 2 | pulso 3 | 0.5 |

### FILL_FourOnTheFloor_SnareRoll2

Paleta: FourOnTheFloor. Peso 1.0.

El redoble de semicorcheas en la caja durante los pulsos 3 y 4, de ghost a acento. [C] Es el fill más básico del rock y el pop, y se oye con cualquier groove recto.

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 1
- Subdivisions: 4
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95

```
........x.......
........ooxxxxXX
```

### FILL_FourOnTheFloor_TomDown2

Paleta: FourOnTheFloor. Peso 1.0.

La bajada por los toms en los pulsos 3 y 4: caja, tom agudo, tom medio y tom de suelo, dos semicorcheas cada uno. Remata con tom de suelo y bombo al unísono. [I] Es la bajada típica del rock. El bombo bajo el tom de suelo le da cuerpo al último golpe.

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 1
- Subdivisions: 4
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. LowMidTom (GM 47) — default velocity 100
  5. HighFloorTom (GM 43) — default velocity 105

```
........x.....x.
........xx......
..........xx....
............xx..
..............xX
```

### FILL_FourOnTheFloor_Beat4Pickup

Paletas: FourOnTheFloor y SyncopatedPocket. Peso 1.0.

Un solo pulso, el 4: caja, caja, tom agudo y tom de suelo. [I] Es el fill corto que se puede tocar cada 4 compases sin cansar. Lo uso como el «fill frecuente».

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 1
- Subdivisions: 4
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
............x...
............xx..
..............x.
...............X
```

### FILL_FourOnTheFloor_EighthsFullBar

Paleta: FourOnTheFloor. Peso 0.4.

Un compás entero en corcheas: cuatro de caja, dos de tom agudo y dos de tom de suelo. El último va acentuado. [I] Es el fill grande de balada o de fin de sección; bajo peso porque tapa todo el compás. [I] A tempo lento suena natural; por encima de unos 140 BPM es más fácil que el de semicorcheas.

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 1
- Subdivisions: 2
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
x.......
xxxx....
....xx..
......xX
```

### FILL_SyncopatedPocket_GhostLinear

Paleta: SyncopatedPocket. Peso 1.0.

Fill lineal, sin dos golpes a la vez, en los pulsos 3 y 4. El bombo va en 3, «a» de 3 y «y» de 4; la caja hace ghosts entre medias y acentos en el 4 y en la «a» del 4. [I] El funk prefiere los fills lineales y con ghosts a las bajadas por los toms: mantienen el bolsillo en vez de romperlo.

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 1
- Subdivisions: 4
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 100
  2. AcousticSnare (GM 38) — default velocity 95

```
........x..x..x.
.........oo.Xo.X
```

### FILL_SyncopatedPocket_OpenHatPickup

Paleta: SyncopatedPocket. Peso 1.0.

Charles abierto acentuado en el 4, caja en la «e», tom agudo en la «y» y tom de suelo en la «a». [I] Es un respiro antes del 1, típico del funk y del hip-hop: el charles abierto avisa y los toms empujan sin llenar.

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 1
- Subdivisions: 4
- Lanes (in this order):
  1. OpenHiHat (GM 46) — default velocity 100
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
............X...
.............x..
..............x.
...............X
```

### FILL_SyncopatedPocket_SwingTriplets

Paleta: SyncopatedPocket, **solo bajo grooves con subdivisions 3** (`SP_Jazz8c`). Peso 1.0 si el motor filtra por resolución; si no filtra, peso 0 (ver dudas).

Tresillos de caja en los pulsos 3 y 4, de ghost a acento. El bombo hace un «feathering» suave en el 3. [I] Un fill de swing se toca en tresillos: con semicorcheas rectas debajo del ride, el swing se rompe.

**Setup (configure in Grid mode):**

- Time signature: FourFour
- Measures: 1
- Subdivisions: 3
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 80
  2. AcousticSnare (GM 38) — default velocity 95

```
......x.....
......ooxxxX
```

### FILL_WaltzLilt_Beat3Roll

Paleta: WaltzLilt. Peso 1.0.

Redoble de semicorcheas en el pulso 3 y crescendo hacia el 1. [I] En vals el fill corto va en el último pulso. Así no se pierde el «UN-dos-tres», que es lo que hace vals al vals.

**Setup (configure in Grid mode):**

- Time signature: ThreeFour
- Measures: 1
- Subdivisions: 4
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95

```
........x...
........oxxX
```

### FILL_WaltzLilt_TomsTwoBeats

Paleta: WaltzLilt. Peso 0.6.

Corcheas en los pulsos 2 y 3: dos de caja, una de tom agudo y otra de tom de suelo, la última acentuada. [I] Es más largo que el anterior pero no pisa el 1, que en vals manda.

**Setup (configure in Grid mode):**

- Time signature: ThreeFour
- Measures: 1
- Subdivisions: 2
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
..x...
..xx..
....x.
.....X
```

### FILL_CompoundSwing_SecondHalfDown

Paleta: CompoundSwing. Peso 1.0.

La segunda negra con puntillo, en semicorcheas: dos de caja, dos de tom agudo y dos de tom de suelo, un tom por corchea. [C] En 6/8 el pulso que se siente es la negra con puntillo (SSoT §Compound meters). El fill ocupa ese medio compás y se agrupa de tres en tres corcheas, no de dos en dos: así no suena a 3/4 (error 2 de la revisión del 2026-11-06).

**Setup (configure in Grid mode):**

- Time signature: SixEight
- Measures: 1
- Subdivisions: 2
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
......x.....
......ox....
........xx..
..........xX
```

### FILL_CompoundSwing_EighthTomTriplet

Paleta: CompoundSwing. Peso 1.0.

Tres corcheas en la segunda mitad: caja, tom agudo y tom de suelo. [I] Es el «ta-ta-ta» de la balada en 6/8, sencillo y a cualquier tempo. Con subdivisions 1 coincide con `CS_RockBallad68` y `CS_CountryLilt68`.

**Setup (configure in Grid mode):**

- Time signature: SixEight
- Measures: 1
- Subdivisions: 1
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
...x..
...x..
....x.
.....X
```

### FILL_OddMeterAngular_LastTwo

Paleta: OddMeterAngular. Peso 1.0.

El grupo «2» del 3+2 (pulsos 4 y 5) en semicorcheas: cuatro de caja con crescendo, dos de tom agudo y dos de tom de suelo. [C] Los grooves de la paleta ponen el bombo en los pulsos 1 y 4, es decir, 3+2. El fill empieza justo en la frontera del grupo, así que la cuenta de 5 se sigue oyendo.

**Setup (configure in Grid mode):**

- Time signature: FiveFour
- Measures: 1
- Subdivisions: 4
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
............x.......
............ooxx....
................xx..
..................xX
```

### FILL_OddMeterAngular_ThreeThreeHemiola

Paleta: OddMeterAngular. Peso 0.5.

Seis corcheas en los pulsos 3 a 5, acentuadas de tres en tres (caja, caja, caja | tom, tom de suelo, tom de suelo). Cruza la rejilla de negras antes de caer en el 1. [I] Es lo «angular» de la paleta: tensión por hemiolia que se resuelve en el 1. [S] Puede despistar en un 5/4 que ya cuesta seguir; por eso lleva peso bajo.

**Setup (configure in Grid mode):**

- Time signature: FiveFour
- Measures: 1
- Subdivisions: 2
- Lanes (in this order):
  1. BassDrum1 (GM 36) — default velocity 105
  2. AcousticSnare (GM 38) — default velocity 95
  3. HighTom (GM 50) — default velocity 100
  4. HighFloorTom (GM 43) — default velocity 105

```
....x..x..
....Xxx...
.......X..
........xX
```

## 2. Revisión de las reglas del fill procedural

**Largo L = max(1, floor(pulsos/2))**

- [C] Vale en 4/4, 3/4, 5/4 (3+2) y 6/8. Coincide con la frontera de un grupo.
- [C] Falla en 9/8: floor(9/2) = 4 corcheas, que parte un grupo de 3+3+3.
- [I] Falla también en 7/8 si se agrupa 3+2+2: el último grupo es de 2, no de 3.
- **Cambio que propongo:** L = el último grupo de la agrupación del compás, o los dos últimos si el primero se queda corto. En compases compuestos (6/8, 9/8, 12/8), en múltiplos de 3 corcheas: 6/8 → 3, 9/8 → 3, 12/8 → 6. En 5/4 y 7/8, según la agrupación (3+2 → 2; 2+2+3 → 3; 3+2+2 → 2). [I] Si el motor no conoce la agrupación, que la infiera de dónde cae el bombo del groove (`patrones.json`: en 5/4 cae en los pulsos 1 y 4).

**Resolución**

- [C] Falta el caso subdivisions 3 (swing). Con la regla actual, un groove de swing de subdivisions 3 recibe corcheas rectas, que chocan con el ride en tresillos.
- **Cambio:** si subdivisions % 3 == 0, fill en tresillos (subdivisions 3). Si no, semicorcheas cuando subdivisions ≥ 4 y corcheas en los demás casos.
- [I] En X/8 propondría semicorcheas (subdivisions 2) aunque el groove vaya en 1: con 3 corcheas sale un fill de solo 3 golpes, muy pobre en una balada lenta.
- [I] Por tempo: por encima de unos 150 BPM (negra), pasar las semicorcheas a corcheas. Si no, el fill suena a máquina.

**Variantes**

- V0, redoble. [C] Es el fill básico, sin nada que cambiar.
- V1, bajada. [I] Repartir **un tambor por pulso** (o por grupo de 3 corcheas en los compuestos), no en cuatro grupos iguales. Con L·subdivisions que no se divide entre 4 (6/8: 6 golpes; 3/4 en corcheas: 2), los grupos iguales salen cojos. Usar 2 o 3 tambores según el largo: con 2 pulsos, caja y luego toms; con 3 grupos, caja, tom agudo y tom de suelo. Opcional: bombo al unísono en el último golpe de tom de suelo.
- V2, unísono. [I] Vale para el rock. En swing o vals suena pesado: quitarla, o darle peso bajo, cuando la paleta es de swing (subdivisions 3) o 3/4.
- **V3 nueva, «corte».** [I] Un golpe de bombo y caja acentuado en el primer pulso del fill y silencio hasta el 1. Es idiomático en funk y en rock, deja hueco a la voz y da variedad a muy bajo coste.

**Crescendo 70 → 115**

- [I] Bien, pero lineal por golpe queda plano. Mejor cuantizar a tres escalones (como `o / x / X`) o hacer una curva que acelere al final.
- [I] Acentuar el primer golpe de cada pulso (+10) ayuda a que el oído no pierda el pulso dentro del fill.

**Bombo en el primer golpe**

- [I] Correcto: ancla el inicio. En V3 ya lo trae.
- [I] En swing, usarlo suave (≈ 70): el bombo de jazz va «plumeado».

**Crash + bombo en el 1 siguiente**

- [I] Correcto en rock y pop. Dos matices:
  - Ese paso tiene que quitar el charles o el ride del groove: la misma mano no toca las dos cosas.
  - Si el groove ya trae crash en el paso 0 (`FF_Rock8c`), no duplicarlo.
- [I] En swing, mejor ride acentuado o un crash suave.
- **Frecuencia** [C]: un fill marca el final de una frase («signals the end of a phrase», [Fill (music), Wikipedia](https://en.wikipedia.org/wiki/Fill_(music))). [I] En una parte de 8 compases: fill grande en el 8 y, como mucho, uno corto en el 4. Si cada compás trae fill, deja de ser fill.

**Reemplazo del groove** [I]

- Desde el pulso del primer golpe, el fill quita también el charles y el ride. Es lo realista: las manos están en el fill.
- Opcional: mantener el charles de pie (PedalHiHat) del groove si lo tiene.

## 3. Revisión de los pesos de acento

| Instrumento | Tu peso | Mi propuesta | Por qué |
| --- | --- | --- | --- |
| Bombo | 1.0 | 1.0 | [I] Bien. |
| Caja | 1.0 | 1.0 | [I] Bien. |
| Clap | 0.8 | 1.0 | [I] En pop, hip-hop y disco el clap es el backbeat, en lugar de la caja. |
| Rimshot / sidestick | 0.6 | 0.6 | [I] Bien; en bossa y en clave organiza, pero es suave. |
| Crash / china | 1.0 / 0.9 | 1.0 / 0.9 | [I] Bien. |
| Splash | 0.8 | 0.6 | [S] Es corto y fino: adorna más que acentuar. |
| Toms | 0.8 | agudo 0.7, medio 0.75, suelo 0.85 | [S] El grave pesa más al oído; diferencia pequeña, opcional. |
| Ride | 0.5 | 0.5 | [I] Bien. |
| Ride bell | 0.6 | 0.6 | [I] Bien. |
| Charles abierto | 0.5 | 0.55 | [I] En disco marca el contratiempo que debe sentirse; casi igual. |
| Charles cerrado | 0.35 | 0.3 | [I] Lo bajaría un poco: con 16 golpes por compás aplana todo. |
| Charles de pie | 0.3 | 0.3 | [I] Bien. En jazz va en 2 y 4, pero quien carga ese pulso es el ride. |
| Latina (conga, timbal, bongo, cencerro, clave) | 0.6 | 0.6 | [I] Bien. Ojo: que el bajo siga la clave no es idiomático; el tumbao sigue el tresillo (revisión del 06-nov, fuente 2). |
| Shaker, pandereta, cabasa | 0.3 | 0.25 | [S] Son relleno de textura. |

- **Velocidad, no lineal.** [I] El volumen percibido crece más rápido que la velocidad MIDI. Con v/127 lineal, un ghost de caja (50) pesa 0,39 y un charles cerrado a 100 pesa 0,28: el ghost queda por encima del charles, cuando se siente más débil. Propongo (v/127)²: el ghost baja a 0,16 y el charles a 0,22. [S] La curva cuadrática la recuerdo de la especificación DLS de la MMA (atenuación de 40·log10(127/v) dB); no la he comprobado hoy, y el SoundFont del juego puede usar otra.
- **Posición métrica fuera del peso.** [I] De acuerdo: así se mantiene la síncopa. Pero el consumidor (bajo y acordes) necesita un umbral. Propongo «acento» = peso ≥ 0,6, que deja fuera los charles, los ghosts y los shakers.
- **Max frente a suma.** [I] Max está bien. Con suma, bombo + charles en el 1 pesaría más que el bombo solo en la «y» del 2, y se borraría justo la síncopa que quieres conservar.

## 4. Dudas para el oído de Claudio

1. **Swing con fills rectos.** ¿El selector filtra los fills por resolución (subdivisions 3 frente a las demás)? Si no, ¿pongo `SwingTriplets` a peso 0, o quitas `SP_Jazz8c` de `SyncopatedPocket`? Escucha `SP_Jazz8c` con `SnareRoll2` y con `SwingTriplets`.
2. **Hemiolia en 5/4.** Con `ThreeThreeHemiola`, ¿sigues contando 5 o te pierdes?
3. **6/8 en semicorcheas o en corcheas.** `SecondHalfDown` frente a `EighthTomTriplet` bajo `CS_RockBallad68`: ¿cuál suena a tu 6/8?
4. **Lineal funk.** ¿`GhostLinear` mantiene el bolsillo de `SP_Funk8c`, o los ghosts se pierden en el kit sintetizado?
5. **Crash tras cada fill.** ¿Te gusta en todas las paletas, o en vals y swing prefieres sin crash o con ride?
6. **Frecuencia.** ¿Un fill por parte (compás 8) o también uno corto en el 4?
7. **V3 «corte».** ¿La quieres? El silencio antes del 1 es lo más dramático de la lista.
8. **Toms.** ¿Se distinguen las tres alturas (50, 47, 43) en el SoundFont del juego, o conviene abrirlas (50, 45, 41)?
