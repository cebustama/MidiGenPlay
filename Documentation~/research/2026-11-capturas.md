# Capturas de noviembre de 2026

Entradas sueltas que llegan con `/capturar`. Cada una es una semilla, no un plan.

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
