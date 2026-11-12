# Idea: el bajo toca frases que empiezan en los acentos

Nota de Claudio del 2026-11-12, tras oír el A/B del Taller de bajo (sesión 2a, MGP-BASS-ACCENT-1). Es planificación, no autoridad. Candidata a sesión **2a bis**, antes o después de la 2b (el comping).

## Lo que dijo Claudio

- **A (el bajo de hoy) es aburrida, pero sirve para una pista de nivel 1.** La idea de niveles de carta va en ALWTTT: `ALWTTT25/Docs/reference/ideas/2026-11-12_niveles_de_pista.md`.
- **B le gusta bastante, pero suena monótona:** la velocidad es casi constante y sigue todos los acentos.
- **No seguir todos los acentos.** Prioridad: bombo, luego crash, luego caja, luego el resto. «Yo toco bajo en banda y casi siempre sigo sobre todo al bombo, al menos para la nota inicial de las frases.»
- **El acento como inicio de frase.** El acento fija dónde empieza una frase, y se genera o se elige una frase que llene el espacio hasta el acento siguiente, **o menos**.
- **Dejar espacios.** No todas las notas ni frases duran hasta el final.
- **Notas muteadas en la caja.** Tocar una nota muteada (dead note) cuando suena la caja.

## Qué hay hoy y qué falta (comprobado en el código el 2026-11-12)

- `AccentPoint` solo lleva `beat`, `weight` e `isFill`. El peso es el máximo de `InstrumentWeight × (vel/127)²` (`AccentDeriver.FromOnsets`): bombo, caja y crash pesan igual, así que **el bajo no puede distinguir el bombo**. Falta publicar qué instrumentos suenan en cada acento (por ejemplo, una máscara `kick | snare | crash | tom | other`). Es un cambio aditivo del canal.
- `BassAccentFollow` decide ataques solo por peso. Con la máscara, la prioridad sería un orden de clases (bombo > crash > caja > resto), con un tope por compás.
- Los ataques salen con la velocidad del átomo más el refuerzo: de ahí la monotonía. Opciones: velocidad según la clase y el peso del acento, primera nota de la frase más fuerte, y la curva de `PlanHits` dentro de la frase.
- **Frases:** hoy el bajo no tiene frases, solo figuras (`Block`, el pulso, walk, pocket). Una frase anclada en el acento sería una figura nueva: elegir de una biblioteca de frases (como los fills de batería) o generarla (raíz, quinta, octava, notas de paso hacia el acento siguiente), con duración menor o igual al hueco y silencios.
- **Dead notes:** General MIDI no tiene un bajo muteado. Se puede imitar con una nota muy corta y suave (la misma altura o un golpe percusivo), o con un programa de slap del `.sf2`. Preguntar a Music Lab cómo suena mejor y en qué estilos.

## Decisiones para la sesión (formato D, por presentar)

1. Máscara de instrumentos en `AccentPoint`: ¿clases fijas o la lista de instrumentos?
2. Prioridad: ¿orden fijo bombo > crash > caja > resto, o configurable en la carta?
3. Frases: ¿biblioteca (Music Lab, como los 13 fills) o generadas? ¿O las dos, como los fills?
4. Silencios: ¿porcentaje de la frase, o figura con silencios escritos?
5. Dead notes en la caja: ¿siempre, por carta, o por estilo?
6. Taller: probar todo primero en el Taller de bajo con A/B/C, con la paridad al día.
