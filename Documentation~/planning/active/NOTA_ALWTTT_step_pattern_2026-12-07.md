# NOTA para ALWTTT (sesión COBERTURA-2) · articulación «patrón de pasos» · 2026-12-07

De la sesión MGP-STEP-PATTERN-1 de MidiGenPlay. Esta sesión **no tocó ALWTTT**: aquí está todo lo que
COBERTURA-2 necesita para usar la figura nueva.

**Estado:** hecha y con commit en MidiGenPlay. Suite en verde y las cuatro plantillas aprobadas de oído en el
Banco de cartas (Claudio, 2026-12-07), con la plantilla escrita a mano en `wormus_modal_Payload_Backing_StyleBundle`.
Autoridad: SSoT de acordes §8.10.

## Nombres exactos

| Qué | Nombre | Dónde |
| --- | --- | --- |
| Valor de enum | `ChordExpressionType.StepPattern` (= **11**) | `Runtime/CoreScripts/Composition/Data/ChordExpressionType.cs` |
| Lista de plantillas | `BackingCardConfigSO.stepPatterns` (`List<ChordStepPatternEntry>`) | `Data/BackingCardConfigSO.cs` |
| Campos de cada entrada | `steps` (string), `weight` (float, 1), `swingPercent` (int, 50), `powerChord` (bool, false) | `Articulation/ChordStepPattern.cs` |
| Lo que el render usó | `ResolvedTrackChoice.stepPattern` (texto sin espacios) y `.stepPatternSwing` | `CompositionReadback.cs` |

## Cómo se escribe una plantilla

Un carácter por **semicorchea**: `X` acento · `x` normal · `g` apagado · `.` silencio. Los espacios y `|` se
ignoran. 16 pasos = un compás de 4/4; 32 = dos compases; 20 = un compás de 5/4; 12 = un compás de 3/4 o de 6/8.

- **Velocidad** (sobre la velocidad del acorde): `X` ×1,15 · `x` ×0,85 · `g` ×0,42. Con base 100 da 115 / 85 / 42,
  lo que Claudio oyó en el prototipo.
- **Duración** (parte del paso): `X` 90 % · `x` 55 % · `g` 20 %.
- **Otros compases:** el ciclo se ancla al compás. Si el compás es más corto, la plantilla se trunca (3/4 toca
  los 12 primeros pasos); si es más largo, vuelve a su paso 0 (5/4 toca 16 y los 4 primeros). Nunca se estira.
- **Varias plantillas en una carta:** se sortea una por render (semilla propia). Si alguna calza exacta con el
  compás de la parte, solo compiten las que calzan: una carta puede llevar una de 16 para 4/4 y otra de 20
  para 5/4.
- **Sin plantilla válida** (lista vacía o texto con un carácter desconocido): aviso en consola y los acordes
  suenan como `Block`.
- **Solo acordes:** en una carta de bajo, `StepPattern` suena como `Block`.

## Un bundle por plantilla

Campos del `BackingCardConfigSO` (el resto del bundle no cambia):

**A · Clavinet tipo Superstition**
```yaml
  chordExpression: 11
  stepPatterns:
  - steps: 'X g x g  x g X g  g x g X  g x x g'
    weight: 1
    swingPercent: 56
    powerChord: 0
```

**B · Guitarra «chicka»**
```yaml
  chordExpression: 11
  stepPatterns:
  - steps: 'X g g x  g g X g  g x g g  X g x g'
    weight: 1
    swingPercent: 52
    powerChord: 0
```

**C · Stabs de Rhodes**
```yaml
  chordExpression: 11
  stepPatterns:
  - steps: 'X . . x  . . X .  . . x .  . X . .'
    weight: 1
    swingPercent: 54
    powerChord: 0
```

**G · Galope de rock**
```yaml
  chordExpression: 11
  stepPatterns:
  - steps: 'X . x x  X . x x  X . x x  X . x x'
    weight: 1
    swingPercent: 50
    powerChord: 1
```

**Una carta paleta** (ejemplo: funk con A y B, y una de 20 pasos para 5/4):
```yaml
  chordExpression: 11
  stepPatterns:
  - steps: 'X g x g  x g X g  g x g X  g x x g'
    weight: 2
    swingPercent: 56
    powerChord: 0
  - steps: 'X g g x  g g X g  g x g g  X g x g'
    weight: 1
    swingPercent: 52
    powerChord: 0
  - steps: 'X g x g  x g X g  g x g X  g x x g  X g x g'
    weight: 1
    swingPercent: 56
    powerChord: 0
```

El swing es el punto medio de los rangos del análisis (A 54–58, B 50–54, C 52–56). El prototipo no guardó el
valor exacto que oyó Claudio: se ajusta de oído.

## Lo que ALWTTT tiene que hacer

1. **Banco de cartas, claves de receta** (`CardBenchWindow.cs`). `expr=StepPattern` ya funciona sin tocar nada,
   porque `expr` se lee por nombre de enum (l. 2223). Falta poder dar la plantilla en la receta:
   - `steps=<texto sin espacios>` (se puede separar con `|`: `steps=Xgxg|xgXg|gxgX|gxxg`),
   - `swing=<50..75>`,
   - `power=on|off`.
   Sitios: un campo nuevo en el slot junto a `chordExpression` (l. 60), la lectura junto a `expr` (l. 2223), y
   la aplicación al clon `bc` junto a `bc.chordExpression` (l. 1599):
   `bc.stepPatterns = new List<ChordStepPatternEntry> { new ChordStepPatternEntry { steps = …, swingPercent = …, powerChord = … } };`
   La receta que escribe el Banco (l. 1885) debería sacar `steps=` cuando la figura es `StepPattern`.
   Texto del Banco en inglés.
2. **Clave del stem:** si la caché de stems de ALWTTT se arma con los campos de la carta, añadir la plantilla
   elegida (texto y swing), o dos cartas con plantillas distintas compartirían stem.
3. **Log de composición:** mostrar `ResolvedTrackChoice.stepPattern` cuando no es null.
4. **Cartas:** decidir cuáles llevan plantilla. Candidatas: Bolsillo Funk o su carta de acordes de funk (A y B),
   la de Rhodes (C) y la de rock (G con `powerChord`).
5. **`Docs/reference/Herramientas_de_prueba.md`:** añadir `steps=`, `swing=` y `power=` a la fila de `chords`.
6. **Hoja de oído** con recetas A/B completas. Receta base, cuando existan las claves:
   ```
   clear
   bench seed=11 bpm=100
   drums card=c2_funk_pocket
   chords card=wormus_modal inst=Clavinet expr=StepPattern steps=Xgxg|xgXg|gxgX|gxxg swing=56
   bass card=conito_slap_groove
   ```

## Aviso sobre un asset de ALWTTT

Para la prueba de oído, Claudio añadió una entrada en `stepPatterns` de
`wormus_modal_Payload_Backing_StyleBundle.asset`. Es inerte (la carta no está en `StepPattern`), pero es un
cambio sin commitear en una carta de acordes: COBERTURA-2 decide si lo conserva o lo descarta.

## Sin oír todavía

- El swing contra la batería, que no swinguea sus semicorcheas: puede oírse un flam con el charles.
- La plantilla con `push` (ritmo armónico): el acento del 1 se adelanta una corchea y queda largo (ligado).
- Con Accent Follow: funciona como en las demás figuras; puede añadir golpes en los silencios de C.
