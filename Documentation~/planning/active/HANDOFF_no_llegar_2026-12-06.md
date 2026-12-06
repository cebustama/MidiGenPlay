# HANDOFF · «No llegar» en el motor (MGP-MEL-OPEN-1/2) · 2026-12-06

Mode: ANALYSIS + IMPLEMENTATION (cierre). Lote: MGP-MEL-OPEN-1/2, «no llegar».

**Contexto.** Una captura del Ōdō shinkō (王道進行, IV–V–iii–vi; video de David Bennett) llevó a Claudio a pedir que se conservara el «no llegar». La progresión no vuelve al I, pero la melodía aterrizaba en la tónica sobre el vi (`ResolveEnds`, MGP-MEL-RESOLVE-1). Se hizo en una sesión desde la raíz `D:\Projects`. Commits `1d30c34` (código, tests, documentos, investigación) y `a2d58bb` (arreglo de un test para el NUnit de Unity).

**Qué hay en el motor** (`MelodyFigurePlanner.Settings`; todo apagado por defecto e igual byte a byte):
- `ending` (enum, añadido al final): `Home = 0` (lo de siempre), `Open` (una nota del acorde que no es la tónica: la 3.ª o 5.ª de la tríada de casa primero), `ChordRoot` (la raíz del acorde que suena), `Hanging` (la 2.ª de la escala) y `Door = 4` (la 7.ª, a la que se llega bajando desde dos grados arriba). Solo cambia la última nota y el objetivo de la última cadencia (`EndGoal`).
- Palancas combinables (MGP-MEL-OPEN-2, en `ApplyLevers`, figuras y Riff):
  - `restless`: los demás finales de frase en una nota de la escala fuera de su acorde;
  - `avoidTonic`: la tónica no suena en toda la parte;
  - `questionRise`: las tres últimas notas suben por grados hacia el final;
  - `anticipate`: la última nota en el «y» del 4, sobre la raíz del acorde del compás 0, el regreso del bucle;
  - `cutEnd`: silencio desde el tiempo 3 del último compás.
- `endingChance` (0–1, por defecto 1, sal "end"): la probabilidad de que el final y las palancas se apliquen en un render. Si no se aplican, la melodía es exactamente Home.

**Verificado:**
- **Con dotnet y el planificador real:**
  - Home igual a `HEAD` en 15 de 15 combinaciones (5 cartas de Ziggy × 3 progresiones).
  - El motor coincide con los prototipos de la ronda 2 en 36 de 40 casos.
  - La lógica de los dos tests pasa: 1.136 y 789 comprobaciones, 0 fallos.
- **Suite:** en verde con OPEN-1 (Claudio). **Con OPEN-2, sin correr:** el último commit arregla un error de compilación del test.

**Oído:**
- Ronda 1: «la diferencia es demasiado pequeña; ambos deberían ser opción».
- Ronda 2: lo que más gustó fue «todo a la vez» («hace que las melodías sean más impredecibles»).
- Ronda 3: el motor real con dos vueltas por caso (https://claude.ai/artifact/1VEtPTb6dCdZ8bFiGVpuby). **Pendiente.**
- Resultados: `research/2026-12-06-no-llegar/resultados-2026-12-06.md`.

**Documentos ya actualizados:** SSoT Melody (viñetas de Resolve ends), `CURRENT_STATE` (Just completed), `changelog-ssot`, `Sesiones_MidiGenPlay.md` (filas OPEN-1/2, BASS-PUSH-1, el Blues sobre el Ōdō y «Sin casa» compensado) y `reference/receta-pruebas-de-oido.md` (las pruebas de finales van en dos vueltas; Grito, en el Banco).

**Abierto:**
- D1: qué cartas de Ziggy llevan qué palancas y con qué `endingChance`. Se decide en ALWTTT tras oírlo con su voz.
- D2: BASS-PUSH-1, el bajo empuja (La–Sol–Mi → Fa) en el último compás. Opción de la carta de bajo en `BassTrackComposer`; hay que decidir en qué modos de bajo entra.
- D3: el Blues sobre progresiones que no son de blues: ¿se apaga o se suaviza `blueNotes`?

**Tareas:**
1. Lee el README de `research/2026-12-06-no-llegar/` y los resultados.
2. Pide a Claudio la suite con OPEN-2 y los resultados de la ronda 3. Guárdalos en `resultados-*.md` y ajusta `CURRENT_STATE`.
3. Con lo que diga la ronda 3, decide si alguna palanca cambia sus valores o su orden.
4. Prepara BASS-PUSH-1: un arranque con decisiones en formato D y una página de oído en dos vueltas.

**Restricciones:** Home igual byte a byte; añadido al final; salas propias para el azar; no se cambia el comportamiento por defecto de las cartas existentes.

**Cierre:** la suite en verde con OPEN-2; los resultados de la ronda 3 guardados; BASS-PUSH-1 con su arranque o descartado.
