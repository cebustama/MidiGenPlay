# Idea · Agrupación métrica: los compases con sus grupos y acentos

Planning, no autoridad. Idea de Claudio, 2026-11-15, desde Music Lab: «no es urgente, pero me interesa mucho y creo que haría mucho más interesantes las composiciones».

## Qué es

Un compás irregular no es solo «N corcheas»: es cómo se agrupan. 7/8 puede ser 2+2+3 o 3+2+2, y suenan distinto. 10/8 como 3+3+2+2 cojea de una forma concreta. Alternar 5/8 y 6/8 es, en la práctica, un 11/8 agrupado 3+2+3+3. Los músicos lo sienten por dónde caen los acentos: al empezar cada grupo.

Prototipo de oído: **Metrónomo de compases irregulares** (https://claude.ai/artifact/Fr9f2fTNiz4pakq1zDvuJr; fuente en `Music Lab/Repertorio/metronomo-compases/index.html`). Sintaxis: grupos con `+`, compases con `|` (`3+2 | 3+3`, `3+3+2+2`); clic distinto para el primer pulso del compás, el inicio de grupo y la corchea débil; tempo en negras como Ableton.

## Lo que hay hoy (comprobado en la documentación, 2026-11-15)

- **Compases:** `MusicTheory.TimeSignature` es una lista cerrada: 4/4, 3/4, 2/4, 6/8, 9/8, 12/8, 5/4, 7/8. No hay 5/8, 10/8 ni 11/8. El Taller de batería de ALWTTT usa la misma lista.
- **Una parte, un compás:** no se puede alternar el compás compás a compás dentro de una parte.
- **Sin dato de agrupación:** el 7/8 no dice si es 2+2+3 o 3+2+2. El selector de patrones usa el «natural grouping count» del compás solo para la densidad de bombo (Tier B, D-F1.5 en `runtime/SSoT_Composer_Rhythm_Track.md`).
- **Acentos sí:** `AccentDeriver` publica el peso de cada golpe de batería (MGP-DRUM-ACCENT-1) y el bajo ya los sigue (`accentFollow`, frases). Hoy el grupo solo se insinúa por dónde pone el autor los golpes fuertes.
- **Relacionado:** MGP-METER-1 (primer lote de `planning/Backlog_Pending_Batches.md`): auditoría de cómo cada compositor se adapta al compás, con la melodía en 6/8 como síntoma. La agrupación encaja ahí como pieza del «sistema, no parche».

## Propuesta (✦ IA, por decidir)

1. **Dato:** un campo `grouping` (por ejemplo `int[] {3,3,2,2}`) en el patrón de batería y, más adelante, en la parte. Vacío = la agrupación por defecto del compás (6/8 = 3+3, 4/4 = 2+2+2+2 en corcheas…), así todo es byte-idéntico apagado.
2. **Compases nuevos:** 5/8, 10/8 y 11/8 (o un compás genérico numerador/denominador). Alternancias como 5/8 | 6/8 se expresan como 11/8 con agrupación, sin cambiar el modelo de canción.
3. **Acentos por grupo:** la agrupación genera acentos base al inicio de cada grupo, que se suman a los de `AccentDeriver`. Así bajo, comping y melodía «sienten» el grupo sin trabajo extra.
4. **Generación:** que los patrones procedurales y los fills respeten los grupos (golpes fuertes al inicio, fills que terminan en la frontera de grupo).
5. **Taller primero:** agrupación en el Taller de batería (campo, fila de acentos por grupo, clics del metrónomo), solo JS, para oírlo antes de portar. Luego C# con paridad, como el bajo por frases.

## Precedente: el círculo de ritmo de Oliveros

En *Deep Listening* (2005), el círculo de ritmo practica en grupo esta misma agrupación: hemiola (3+3 y luego 2+2+2, con los pies en el acento), grupos de 5 (3+2), 8 (2+3+3) y 7 (3+2+2), y una improvisación de acentos que se mueven sobre una palmada común. Ficha: `../../research/2026-11-17-oliveros-deep-listening.md`.

## Comprobación barata para cada compás (2026-11-28)

LOOP-COMPASES-1 dejó una regla y una herramienta. La regla: el largo de la parte (`ticksPerMeasure` del compás × compases) corta todo evento (orquestación §6.1). La herramienta: `Tools~/midi_dump_scan.py`, que lee el volcado de un loop y dice cuántas notas tiene cada pista en cada compás y dónde acaba el archivo. En la sesión de métricas, pasarla en cada compás nuevo (3/4, 6/8, 7/4, 12/8 agrupado…): el último evento tiene que caer en el último compás y ninguna pista debe quedarse vacía antes del final. Ojo: 7/4 no está en el enum de hoy.

## Preguntas abiertas

- ¿La agrupación vive en el patrón, en la parte o en los dos (y quién manda)?
- ¿Compás genérico o ampliar el enum? (El enum está en assets serializados: ampliarlo es más seguro.)
- ¿Cómo se lleva la melodía por figura (hoy solo 4/4) a grupos de 3 y 2?
- En ALWTTT: ¿una carta que cambia la agrupación («cojea»), o paletas de compás irregular por local o por público?

## Cuándo

No urgente. Paso del taller (5) en una sesión de MidiGenPlay cuando la semana de ALWTTT esté cumplida; el motor y el juego, después de la demo del 11-dic, junto con MGP-METER-1.
