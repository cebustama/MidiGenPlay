# Capturas de noviembre de 2026

Entradas sueltas que llegan con `/capturar`. Cada una es una semilla, no un plan.

## 2026-11-29 · El registro como parámetro de significado (*Dynamic Frequency In Games*)
- **Tipo y origen:** video, Daryl Talks Games, https://youtu.be/hhcNjRTOzcY. Entrada principal (con contraste) en [ALWTTT](../../../../ALWTTT25/Docs/reference/ideas/2026-11-capturas.md).
- 💡 **Uso posible aquí:** agudo se asocia con pequeño y cercano, grave con grande (✅, Spence 2011). Da un criterio para la tesitura por estilo y el registro `low` (WH-1a): sala pequeña, más agudo; estadio o Gran Final, más grave.
- **Estado:** semilla, después de la demo.

## 2026-11-24 · La evolución del solo de guitarra (Paul Davids): bends, forma de arco y caracteres de solista

- **Tipo y origen:** video, https://www.youtube.com/watch?v=ZBQr7STNnCE (27:54). Por su extensión, nota propia: [`2026-11-24_solo_de_guitarra_caracteres.md`](2026-11-24_solo_de_guitarra_caracteres.md).
- **Lo que dijo Claudio:** «Asegúrate de agregarlo en MidiGenPlay para mejorar la generación de melodías de guitarra (o no)».
- **Veredicto:** sí, acotado: bends y vibrato con `PitchBendWriter`, forma Arc y caracteres de solista. El timbre (tapping, armónicos) no.
- **Estado:** semilla, después de la demo.

## 2026-11-19 · 60 osciladores de sierra encadenados (Max/MSP): un secuenciador por grafo

- **Tipo y origen:** imagen (captura de Instagram), post de iftah.is.my.name: «mmWmm 18 aka music for 60 consequential saw oscillators» (#maxmsp, #soundscape, #computermusic). Solo la captura: no se oyó el audio ni se vio el interior de los subpatches.
- **Lo que dijo Claudio:** «Qué es esto y cómo funciona?»
- **Qué es:** un patch de Max/MSP con 60 copias del subpatch `p saw` (casi seguro un `saw~` con envolvente), cada una con un botón `bang` y un número (107, 120, 135, 200, 480…), cableadas en espiral. Los números son su parámetro, probablemente la duración en ms y quizá la frecuencia en Hz; sin abrir el patch no se sabe. Cada oscilador suena y dispara al siguiente, como fichas de dominó. Hay tramos con el mismo número, es decir, brazos con su propio tempo. Arriba, un nodo reparte el disparo a cinco y desde ahí corren varias «cabezas» a la vez (tres botones encendidos en la captura) que se desfasan. En el centro, un `gate` con interruptor que abre o cierra un paso (¿cierra el bucle?). La forma de la pieza es la forma del grafo.
- 💡 **Uso posible aquí:** **instrumento 11 de «Semillas de Eno»** (`eno-musica-generativa/semillas-de-eno.html`), un **secuenciador por grafo**: nodos con duración y nota, aristas que disparan, ramas que multiplican las voces y brazos a tempos distintos que se desfasan (pariente de los bucles de *Music for Airports* y del desfase de Reich). Se dibuja el grafo y se oye. Determinista con semilla, como el resto del paquete.
- **Matiz:** no es emergencia en sentido fuerte. La complejidad la pone quien dibuja la topología, no reglas locales que se organicen solas (a diferencia de Oliveros o Kuramoto, `_comun/conexiones.md`, 2026-11-17). Lo interesante es el desfase entre brazos.
- **Para profundizar:** Steve Reich, «Music as a Gradual Process» (1968); Pure Data (Miller Puckette, libre, del mismo autor que Max) para abrir patches así; tutorial de subpatchers de Max (`p`, `bpatcher`).
- **Conecta con:** ALWTTT, la nave suena por capas (`ALWTTT25/Docs/reference/ideas/2026-11-17_musica_ambiente_nave.md`): cada sala, un brazo con su tempo. Web Labs (posible lab en Web Audio, junto al metrónomo). Taller de circuitos (el diente de sierra como oscilador sencillo).
- **Estado:** semilla. Después de la demo; no cambia el foco.

## 2026-11-28 · 33 standards de jazz: aprender sus reglas para el motor

- **Tipo y origen:** vídeo (Learn Jazz Standards, «I Ranked EVERY Jazz Standard You Need to Know», https://youtu.be/zu1dTdB2-Ic), con la transcripción entera leída. La lista y el estado de cada tema están en la nota principal de Music Lab: [`Repertorio/2026-11-28-standards-de-jazz-candidatos.md`](../../../../Music%20Lab/Repertorio/2026-11-28-standards-de-jazz-candidatos.md).
- **Lo que dijo Claudio:** «registrar que queremos aprender de ellos para MidiGenPlay y ALWTTT».
- **Qué es:** el vídeo clasifica 33 standards por las lecciones de armonía que sirven para otros temas.
- 💡 **Uso posible aquí (después de la demo):**
  - **Lecciones como reglas de generación.** El generador de progresiones podría tener un «estilo jazz» hecho de piezas combinables, cada una con su respaldo en la Biblioteca:
    - ii–V hacia cualquier acorde de la tonalidad (IV, relativo menor, ii, iii);
    - ii–V que no resuelve;
    - backdoor (`iv7 – ♭VII7 → I`);
    - disminuido de paso en lugar del VI7;
    - ii–V menor que abre a mayor;
    - IV → iv;
    - sustituto de tritono;
    - rhythm changes (`I–vi–ii–V`, `iii–vi–ii–V`);
    - el ciclo de terceras mayores de *Giant Steps* como motor de cambio de centro tonal.
  - **WH-1b, ritmo armónico** (`planning/active/ARRANQUE_ritmo_armonico.md` §5, «un ii–V–I»): cadenas de ii–V a dos acordes por compás (*Autumn Leaves*, *Oleo*) frente a vamps de un acorde por 4–16 compases (*So What*, *Song for My Father*).
  - **Planificador de líneas (WH-1a):** las cadenas de ii–V son la prueba natural de las notas guía (3.ª y 7.ª que bajan por semitono).
  - **Bajo:** pasar el `JazzWalkPlanner` por estos cambios.
  - **Melodía, V7:** en lo modal, la escala por acorde (dórico).
  - **Ritmo:** grooves y compases que salen en la lista: bossa (*Blue Bossa*, *Recorda Me*), latino recto (*Song for My Father*), 6/8 (*All Blues*), 6/4 (*Footprints*) y swing muy rápido (*Cherokee*), con sus rangos de tempo.
- **Ojo:** *Autumn Leaves*, *All the Things You Are*, *Blue Bossa*, *A Train*, *Giant Steps* y *Stella* son examen de `agente-armonia`. Sirven para pruebas de oído aquí, pero no entran en la Biblioteca.
- **Conecta con:** ALWTTT, [`Docs/reference/ideas/2026-11-capturas.md`](../../../../ALWTTT25/Docs/reference/ideas/2026-11-capturas.md) (2026-11-28); agente-armonia (la Biblioteca como fuente, su siguiente paso).
- **Estado:** semilla. Después de la demo; no cambia el foco.
