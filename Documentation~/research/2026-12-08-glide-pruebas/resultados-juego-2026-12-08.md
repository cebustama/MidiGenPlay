# Resultados · GLIDE-JUEGO · 2026-12-08

Batería `juego.json` (9 pruebas) en el Banco de cartas de ALWTTT, oída por Claudio con ▶ normal (Maestro), salvo la 9.

```
GLIDE-JUEGO
1 ✓ Connected · notas pegadas — muy bien
2 ✓ All · todas las notas — Muy bien. Habría que aprovechar esto para los solos de Sibi
3 ✓ Slurred · solo las ligadas
4 ✓ Largo: 0,3 beats — Ambos funcionan. Se podrían escoger según el largo de la nota o la distancia entre ellas, etc
5 ~ Corto: 0,06 beats — es muy corto
6 ✓ Saltos grandes: scoop o nada
7 ✓ Tempo rápido (150) — Nada raro, suena bien
8 ✗ Otro timbre: Violin — No funciona en violín, por qué? En qué instrumentos funciona y en cuáles no?
9 ~ Balada con ▶ with voice — Suenan iguales. Qué habría que hacer para que el glide también funcione con la voz de Zig?
```

## Lectura (del agente)

- **El glide queda validado de oído** en los tres modos, con saltos y a tempo rápido (1, 2, 3, 6, 7).
- **Duración:** 0,15 se queda de fábrica; 0,3 también vale; 0,06 es demasiado corto (4, 5).
- **Antes de oír nada hubo que arreglar el Banco:** su reproductor nacía con `MPTK_ApplyRealTimeModulator` apagado y
  Maestro descartaba todo el pitch bend (también los bends del bajo). Arreglado en `CardBenchWindow.cs`.
- **Violín (8):** sin explicar todavía. Hipótesis sin comprobar: el ataque lento del violín tapa un resbalón de
  94 ms (0,15 beats a 96 BPM). Se comprueba con `gli.timeBeats=0.4`.
- **Voz de Zig (9):** suena igual, como se esperaba: `SingerVoice.cs` solo lee notas y CC68, no el pitch bend.

## Ideas nuevas (de Claudio)

1. Usar el glide en los solos de Sibi.
2. Elegir la duración según el largo de la nota o la distancia entre notas (hoy es fija, con tope de media nota).
3. Que el glide funcione también con la voz de Zig.
