# El solo de Sibi (Psychic Waves): por qué suena mal

2026-12-27. Claudio: «el principal problema musical notorio actualmente en el juego es el solo de Sibi. Pareciera que las notas no son del todo correctas y que el timing es extraño, no calza del todo. Tampoco me convence el sonido del font». Investigado leyendo el código y midiendo con un port. **Nada cambiado y nada oído.**

El solo no lleva carta de melodía: `CompositionSession.TryInjectBonusSoloTrack` pide una Melody procedural con `ScaleFlow` y `MelodicLeading-Hipnosis`. No pasa por `MelodyFigurePlanner`, donde están las mejoras de las melodías de Ziggy.

## Ritmo

- `MelodicLeading-Hipnosis` usa `PhrasePalette_SingingField`, con `meterFitSlots` apagado en sus cinco frases. `Phrase_Hook_FlowDense` reparte 7, 8 o 9 notas iguales por acorde; `FlowSparse`, 3 o 4. En 4 tiempos, 7, 9 y 3 no caen en la rejilla.
- Otra frase, `SustainPickup`, ataca una fusa después del tiempo.
- El resbalón está en `All`, 0,15 tiempos: cada nota que cambia de altura entra desafinada hasta 2 semitonos y llega tarde a la suya.

## Notas

- `noteSource: ScaleOnly` no mira el acorde, ni en notas largas ni en finales de frase.
- Tras un silencio, `MelodyTrackComposer` pone `lastMelody = null`. `ScaleFlow` elige entonces la «primera nota», que sin acorde es siempre la misma: la característica del modo (♭6 en eólico, 6 en dórico, ♭7 en mixolidio, ♯4 en lidio; tónica en jónico).
- Cada acorde sortea una frase nueva: no hay motivo, dirección ni final. `ScaleFlow` no lee `desiredContourDir`.

## Medido (`medir.py`, 400 solos por caso, 16 tiempos, cinco modos, acordes de 4 y de 2 tiempos)

| | Hoy | Con rejilla | Con rejilla, notas del acorde preferidas y sin olvidar la anterior |
| --- | --- | --- | --- |
| Ataques fuera de la semicorchea | 25 % | 4 % | 3 % |
| Tiempo sonando fuera del acorde | 53–60 % | 53–61 % | 52–55 % |
| Notas de un tiempo o más fuera del acorde | 50–63 % | 52–65 % | 52–58 % |

Al azar, con tríadas en una escala de siete, saldría un 57 %: hoy las notas acompañan al acorde como si no lo conocieran. **Ajustar la configuración arregla el ritmo, no las notas.**

Límites: port en Python, con otro azar que el motor; progresiones diatónicas de ejemplo; el resbalón no entra en la medida. No había ningún solo en el registro de Unity para contrastar.

## Sonido

- `Psychic Waves` elige por semilla entre Saw Wave (81), Square Wave (80) y Bass & Lead (87).
- El banco `ALWTTT` es, según su cabecera, «8MBGSFX E-mu Rev B», de 1997. Saw y Square son un ciclo de onda en bucle, sin vibrato propio. Corregido al leer el banco entero: el filtro de Saw no es fijo, una de sus dos capas se cierra a lo largo de unos cinco segundos, tan despacio que en una nota corta apenas se nota. La afinación de las muestras es correcta (unos pocos cents): no es la causa de las notas raras.
- El instrumento permite de Do3 a Do8, y el solo deriva hacia arriba: entre un 5 y un 36 % de las notas, según el modo, están en Do6 o más.

## «Ondas de cinco notas» no lo arregla

Usa la misma paleta de frases, así que conserva el ritmo; cambia siete notas por cinco y sigue sin mirar el acorde.

## Propuesta (✦ IA, sin decidir)

**SOLO-1**, ya en la cola: el solo lleva una `MelodyCardConfigSO` por figura. Hereda rejilla, notas del acorde en tiempos fuertes, motivo, clímax y final. Resbalón solo en notas ligadas. Los solos de Conito (Overload) y de Ziggy (Gran Final) van por el mismo camino, cada uno con la configuración de su perfil, no con la de Sibi: olvidan la nota anterior igual, pero su ritmo y sus notas no se han medido.

Sonido: probar otros parches del mismo banco, y Garganta o un sinte propio si ninguno convence.

Página de oído: `../2026-12-27-solo-sibi-pruebas/`.
