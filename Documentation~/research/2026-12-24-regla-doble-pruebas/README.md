# REGLA-VOZ-1 · ¿Ziggy se la puede? (página de oído)

Sale de los resultados de REGLA-VOZ-0 (`../2026-12-24-regla-pruebas/resultados-2026-12-24.md`). Siete casos: terceras y cuartas al doble (A, B), triple y cuádruple (C), canon con pausas (D) y al doble (E), niveles de la segunda voz (F) y ensayo lejano (G). Página: https://claude.ai/artifact/ByTheFJpa5rZEqMRdk2eQQ

**Medido con `medir.js`** (60 notas por velocidad, a 105 BPM, afinación en el centro de cada nota, margen de 50 cents):

| Velocidad | Nota media | Perfil de Scat Cat | Sin resbalón (`scoop` 0, `pitchLead` 0,03) |
| --- | --- | --- | --- |
| ×1 | 411 ms | 60 de 60 | 60 de 60 |
| ×2 | 205 ms | 60 de 60 | 60 de 60 |
| ×3 | 137 ms | 60 de 60 | 60 de 60 |
| ×4 | 102 ms | 46 de 60 | 60 de 60 |

La ventana importa: medida al final de la nota, la voz ya va hacia la siguiente y parece desafinar. La columna del perfil usa C = 0,35; la otra, 0,45. Es el motor web del Taller, no la garganta nueva ni el C# del juego: **sin comprobar en Unity**.

`node check.js && python build.py`, y luego `for c in AB C D E F G; do node smoke.js $c & done; wait`.
