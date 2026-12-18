# MGP-MEL-MODO-1 · página de oído (2026-12-18)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/BeKns4a82rVpHitfKB8RSR. **Oída el 18-dic: 20 ✓, 2 ~** (`resultados-2026-12-18.md`).

- **Qué se ve antes de oír:** en los casos de solo tónica, la melodía de hoy pone la nota del modo en tiempo fuerte 0 veces en 8 compases (`node check.js`, columna «destacadas»; son las semillas de la página, no una estadística).
- **Regla** (`modo.js`, pensada para portarse a `MelodyFigurePlanner.cs`): `lean` (apoyo), `resolve` (apoyatura), `close` (cierre de frase), `both`. Garantiza una aparición por ventana de `every` compases si hay un sitio a mano; no es un azar. No toca la primera nota (fija la tónica), evita saltos nuevos y calla sobre acordes con los que la nota choca a un semitono, salvo el de tónica.
- **Decisiones que salen de las notas:** MODO-1 qué forma y si cambia por modo · MODO-2 cada cuánto · MODO-3 corta o sostenida · MODO-4 apoyatura y cierre a la vez · MODO-5 si actúa también cuando los acordes ya traen la nota.
- **Al portar:** apagado = byte-idéntico. Faltan por resolver: `Form` (que el motivo repetido repita también la nota del modo) y el orden con `ApplyBlues`, `FitToChords` y `ResolveEnds`. `motor-canto.js` no tiene esas pasadas, así que la página no las prueba. Eólico, jónico y locrio quedan fuera.

Construir: `node check.js && python build.py && node smoke.js`. Necesita `motor-voz.js` y `motor-canto.js` de ALWTTT.

## En el motor (2026-12-18)

`MelodyFigurePlanner.ApplyMode`, campos `modeColor`, `modeEvery`, `modePair`, `modeHold`, `modeClose`, `modeChance`. Apagado por defecto; ninguna carta lo usa.

- **Comprobado fuera de Unity** (`paridad/`, 12 de 12): apagado = versión anterior (6.000 casos), `Resolve` sin nota sostenida = `modo.js` (5.600 casos) y los tests de `MelodyModeColorTests`. Paridad del Taller intacta (5.088). Suite de Unity en verde (Claudio, 18-dic).
- **Repetirlo:** en `paridad/`, `git show 104a119:Runtime/CoreScripts/Composition/MelodyFigurePlanner.cs | sed 's/namespace MidiGenPlay.Composition/namespace MidiGenPlay.Anterior/' > Anterior.cs`, `node casos.js`, `dotnet test -c Release`.
- **Batería con la voz de Ziggy:** `juego.json` (8 pruebas, de `build_juego.py`); recetas sueltas en `recetas-juego.md`. **Oída el 18-dic** (`resultados-juego-2026-12-18.md`).
- **Documentación:** aplicada el 18-dic (SSoT de melodía §7.3, changelog, `CURRENT_STATE`).
- Wormus Modal adopta el modo de la progresión antes de que componga la melodía (`ChordTrackComposer`, paso 2a*), así que Ziggy canta en ese modo.
