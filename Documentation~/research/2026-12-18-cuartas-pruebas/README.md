# CUARTAS-1 · página de oído (2026-12-18)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/VcAxfmK5ufVadv6YS6pvFm. **Oída el 18-dic: 13 ✓, 1 ~** (`resultados-2026-12-18.md`). En el motor, apagado: `QuartalPlanner.cs` (SSoT de Backing §7.7).

- **A = hoy:** `hoy()` en `cuartas.js` reescribe `BasicVoiceLeadingVoicer.cs` con los pesos de `MGP_VoiceLeadingConfig`. La octava de salida es fija; en el juego la sortea la semilla. Sin test de paridad con el C#.
- **B = propuesta:** `cuartas()`: una pila por calidad de acorde, sin fundamental cuando hace falta, y el movimiento mínimo de voces en todo el bucle, sin azar. Las dominantes llevan 13 y 9, o ♭13 y ♭9 si el modo no tiene la 13.
- **Decisiones que salen de las notas:** CUARTAS-1 cuántas notas · CUARTAS-2 si valen fuera de los vamps · CUARTAS-3 todo o solo los m7 · CUARTAS-4 si se deslizan · BOSSA-1 las dos progresiones.

Bossa propuesta, en romanos del importador: «Bossa luminosa» (jónico) `Imaj7 (1) – ♭vidim7 (1) – vm7 (1) – I7 (1) – IVmaj7 (1) – ivm6 (1) – iiim7 (0.5) – VI7 (0.5) – iim7 (0.5) – V7 (0.5)` · «Bossa del medio tono» (eólico) `im7 (2) – ♭IImaj7 (2) – im7 (2) – iiø7 (1) – V7 (1)`.

Construir: `node check.js && python build.py && node smoke.js`.

Paridad con el C#: `cd paridad && node casos.js && dotnet test` (6.000 casos y los tests puros).
