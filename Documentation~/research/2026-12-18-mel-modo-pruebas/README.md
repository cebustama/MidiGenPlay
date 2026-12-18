# MGP-MEL-MODO-1 · página de oído (2026-12-18)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/BeKns4a82rVpHitfKB8RSR. **Oída el 18-dic: 20 ✓, 2 ~** (`resultados-2026-12-18.md`).

- **Qué se ve antes de oír:** en los casos de solo tónica, la melodía de hoy pone la nota del modo en tiempo fuerte 0 veces en 8 compases (`node check.js`, columna «destacadas»; son las semillas de la página, no una estadística).
- **Regla** (`modo.js`, pensada para portarse a `MelodyFigurePlanner.cs`): `lean` (apoyo), `resolve` (apoyatura), `close` (cierre de frase), `both`. Garantiza una aparición por ventana de `every` compases si hay un sitio a mano; no es un azar. No toca la primera nota (fija la tónica), evita saltos nuevos y calla sobre acordes con los que la nota choca a un semitono, salvo el de tónica.
- **Decisiones que salen de las notas:** MODO-1 qué forma y si cambia por modo · MODO-2 cada cuánto · MODO-3 corta o sostenida · MODO-4 apoyatura y cierre a la vez · MODO-5 si actúa también cuando los acordes ya traen la nota.
- **Al portar:** apagado = byte-idéntico. Faltan por resolver: `Form` (que el motivo repetido repita también la nota del modo) y el orden con `ApplyBlues`, `FitToChords` y `ResolveEnds`. `motor-canto.js` no tiene esas pasadas, así que la página no las prueba. Eólico, jónico y locrio quedan fuera.

Construir: `node check.js && python build.py && node smoke.js`. Necesita `motor-voz.js` y `motor-canto.js` de ALWTTT.
