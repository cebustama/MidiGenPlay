# Sintetizadores en el motor (2026-11-09)

Captura de Claudio (`/capturar`). Nota de referencia: **no toca el paquete** ni define comportamiento. Estado: semilla, para después de la demo de ALWTTT.

- **Tipo y origen:** video, David Hilowitz, «FM-1: Amazing things are happening with this little synth» (YouTube, 2026-11-07, 11 min): https://www.youtube.com/watch?v=hmYPh5CYtWw. Transcripción leída entera.
- **Lo que dijo Claudio:** «Cómo podemos incorporar los sintetizadores al motor?»

## Qué cuenta el video

- El M-Vave FM-1, un sintetizador FM de menos de 100 $, tiene ya unas 154 firmwares de la comunidad, hechas en dos meses (2:37).
- Bod Girl arregla el motor FM original y añade un motor propio con una interfaz en color (0:32). Groove OS (Peter Gmbos, 29 $) lo convierte en groovebox (1:04). Feluca es gratis y abierta, trae motores de **Mutable Instruments**, y otros desarrolladores construyen sobre ella (1:34).
- Hay tres familias: sintetizadores y cajas de ritmos, grooveboxes y «lo demás». Grim hace sonidos inquietantes (3:07). **AM1** es un sinte generativo inspirado en *Music for Airports* de Eno: tú solo eliges qué notas están permitidas y el modo de la escala (3:37). Coral Flower se inspira en el Orchid (4:07). Obervave imita a los Oberheim de finales de los 70 (8:45).
- Por qué el FM-1: es barato, tiene procesador de sobra, batería, USB para MIDI y audio, entrada MIDI y una pantalla a color (4:39).
- La comunidad usó herramientas de IA para hacer ingeniería inversa del aparato antes de que existiera un SDK. Después, M-Vave publicó un SDK abierto (8:14). Behringer y Akai anuncian hardware abierto (10:20).
- La idea central (9:49): un sintetizador digital es un ordenador pequeño, así que puede correr cualquier software.

## Cómo meter sintetizadores en MidiGenPlay

Contexto comprobado: MidiGenPlay compone MIDI y lo hace sonar MPTK con SoundFonts (`Soundfonts/ALWTTT.sf2`, `8MBGMSFX.SF2`). `IPlayMidi` separa la composición de la reproducción.

1. **Grabar los sintes en un SoundFont** (la más barata). Grabar parches de sintetizador (FM-1, Vital u otro plugin), muestrearlos por notas y meterlos en `ALWTTT.sf2` con Polyphone. No cambia código ni renders y no gasta CPU de más. Se pierde la evolución del timbre: el filtro no se mueve con el juego. **Es la prueba que hay que hacer primero.**
2. **Una voz de síntesis en C# para un canal.** Repetiría la arquitectura del POC de Pink Trombone ([`PinkTrombone_Rendering_POC_Verdict.md`](PinkTrombone_Rendering_POC_Verdict.md)): la pista se localiza por la etiqueta `mus:`, se convierte a segundos con el mapa de tempo, la toca la voz propia y MPTK toca el resto. Pink Trombone costaba unas 5 veces todo el sintetizador de MPTK. Un FM de 2 operadores o un sustractivo (oscilador, filtro y envolvente) debería costar mucho menos ⚠ por medir. A cambio, la cohesión o las cartas podrían mover el filtro o el índice de FM (ver [`MGP-ALWTTT-CARDEXPR-1_report.md`](MGP-ALWTTT-CARDEXPR-1_report.md)).
3. **Portar motores abiertos** (Mutable Instruments: Plaits y Braids, repo `pichenettes/eurorack`) a C# o como plugin nativo de audio. ⚠ La licencia está por comprobar.

**Objeción:** ALWTTT no ha pedido sintes. Sus asks abiertos son el compás 6/8, la articulación y los kits de percusión. La vía 1 dice si hace falta la 2.

## Conecta con

- **ALWTTT:** el Taller de batería ya sintetiza 22 sonidos con WebAudio (`ALWTTT25/Docs/reference/taller-bateria/`), un prototipo web de la vía 2.
- **AM1 como concepto:** un sinte que solo pide «notas permitidas y modo» es MidiGenPlay en miniatura; sirve de referencia para una interfaz mínima.
- **Taller de circuitos** (`D:\Projects\electronica`, pedal visual): un FM-1 abierto (audio, MIDI y SDK) como plataforma barata para el primer firmware propio.
- **Para profundizar:** el FM de 2 operadores de Chowning (1973); thefirmwarehub.com.
