# BAJO-LINEA-1 · página de oído (2026-12-23)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/Rj3wMjbBt7oie2Scf5yX3m. Siete casos: cuánta línea (A–C), cómo llega a casa (D–E) y qué hace en el juego (F–G). **Sin oír todavía.**

## Prototipo

- `linea.js` · planificador puro, sin azar, para portar a C# (`BassLinePlanner`). `alcance`: `raiz` (hoy), `suspiro` (fundamentales, salvo donde los acordes permiten una bajada de al menos dos semitonos seguidos) o `toda` (nota del acorde más cercana, bajando si puede). Registro 28–50, coste mínimo por programación dinámica.
- **`LinePlanner` (WH-1a) no sirve de base:** planifica voicings de piano con ancla, voz superior y contramelodía. Solo se parece en la idea de recorrer la parte entera con programación dinámica.
- «La más cercana» al pie de la letra no vale: en I–IV–iv–I el bajo se quedaría clavado en la tónica, que es nota de los tres acordes. Por eso repetir nota cuesta más que bajar.

## Decisiones que salen de las notas

D-LINEA-1 alcance (A, B, C) · D-LINEA-2 el último acorde (D) · D-LINEA-3 si la línea sigue al repetir (E) · D-LINEA-4 acordes que añade el nivel (F) · D-LINEA-5 adornos de Ballad Hold (G).

**Propuesta para el motor (✦ IA):** la línea cambia la nota elegida de cada acorde, no el ritmo, así que serviría con cualquier figura. En Phrases, los adornos se callan donde la línea baja pegada. Se siguen gastando los mismos sorteos de `ctx.rng`, y apagada no cambia nada.

Construir: `node check.js && python build.py && node smoke.js`.
