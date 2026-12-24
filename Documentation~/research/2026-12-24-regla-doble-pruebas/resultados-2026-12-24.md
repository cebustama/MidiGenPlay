# REGLA-VOZ-1 · resultados (Claudio, 2026-12-24)

Tal cual:

```
REGLA-VOZ-1-PRUEBAS
A ~ Terceras, al doble — Suena raro, quizás intercalando frecuencias por runs
B ✓ Las cuartas que respiran, al doble — Mejor, interesante
C ✓ El límite — Ambas deberían queda como opción. Tal vez podría ser una carta en particular que permita explícitamente que cada vez que se juega de nuevo sobre la pista anterior, sube la frecuencia y densidad de nota. Así, que sea una decisión conciente del jugador llegar a algo así
D ✓ Un canon que respira — Pff increíble, incluso mejor con pausas
E ✓ El canon, al doble — Genial, aunque taladrea un poco
F ✓ Ziggy sube de nivel — Ppfffff maravilloso, me encanta, qué bien está quedando esti
G ✓ Ziggy ensaya al fondo del pasillo — Perfect

Me encanta, estoy entusiasmado, dónde más podemos llevar esto?
```

**Balance:** 6 ✓ y 1 ~.

## Qué enseña

- **Correr sin parar taladra** (A y E); correr con pausas, no (B, D). La pausa pasa a ser obligatoria en todas las velocidades.
- **Velocidad por ráfagas, no por pista** (idea de Claudio en A): la frase va normal y una parte corre. El motor ya tiene ráfagas que llegan al final de frase (`MGP-MEL-RUNS-1`).

## Cartas (✦ IA, salvo lo citado)

Jugar encima de una pista ya sube el nivel del músico en ALWTTT (NIVELES-1: empieza en 1, tope 3, dura el gig). El nivel es del músico, no de la pista. Si moviera a la vez la segunda voz y la velocidad, no se sabría qué se ha elegido. Por eso, dos escaleras separadas:

| Carta | Qué la hace crecer | Escalones |
| --- | --- | --- |
| **Doble Armonía** sobre un canto con regla | El nivel de Ziggy (1 a 3) | paralelo → canon que respira → cada voz con su cuenta. El espejo queda para la carta de Sibi |
| **Carta de velocidad** (idea de Claudio en C, sin nombre) | Volver a jugarla sobre la misma pista | normal → ráfagas al doble → al triple → al cuádruple |

El cuádruple necesita entrar directo a la nota (`scoop` 0, `pitchLead` 0,03).

## Adónde puede ir (✦ IA, sin decidir)

1. **Toda la banda en la misma regla.** C2 decide cuándo cae cada nota, Ziggy la canta, Conito la repite más tarde y Sibi le da la vuelta. Cada uno con su cuenta, y un punto en el que **todos coinciden**. Ese encuentro se puede calcular: 7 notas sobre un ritmo de 5 vuelven a empezar juntas cada 7 compases. En juego: verlo venir y soltar ahí el Finisher.
2. **El público completa la voz que falta.** Con el público muy convencido, canta él la segunda voz del canon.
3. **Un alienígena que habla en reglas.** Canta una figura con un hueco y hay que contestar la nota que sigue.
4. **La nave.** Calentamientos por músico: `ALWTTT25/Docs/reference/ideas/2026-12-24_ensayo_en_la_nave.md`.
5. **Fuera del juego:** un juguete para la web, con salto, velocidad y voces a elegir. Antes, comprobar la licencia del motor de voz.

**Precedentes para estudiar** (de memoria, sin cotejar): las fases de Steve Reich, los tintinnabuli de Arvo Pärt (la segunda voz sale de la primera por una regla), los cánones de Bach y el toque de campanas inglés por permutaciones.

**Pregunta técnica del punto 1:** la regla tendría que seguir donde iba al pasar de un loop al siguiente. Sin comprobar.

**Orden propuesto:** página de oído de la banda con ráfagas (BANDA-REGLA-0) y después programar «canto matemático» (CANTO-1), antes que los giros: es lo que más ha gustado.
