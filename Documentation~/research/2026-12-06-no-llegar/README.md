# MGP-MEL-OPEN-1 · «No llegar» (2026-12-06)

Material de apoyo, no es autoridad.

**Origen.** Captura del video de David Bennett sobre el Ōdō shinkō (王道進行, IV–V–iii–vi). Claudio: «Me interesa mucho el concepto de conservar el "no llegar". Podrías implementarlo en MidiGenPlay o el taller de armonía para probarlo?». El wrapped de la captura es «El camino del rey»: https://claude.ai/artifact/2KBGvBth3Bjj3GJm9YmHp2.

**El problema.** La progresión no vuelve al I, pero la melodía sí llegaba a casa. Pasaba en dos sitios de `MelodyFigurePlanner.cs`:
- La cadencia de la última frase apuntaba al grado 0.
- `ResolveEnds` (MGP-MEL-RESOLVE-1) ponía la tónica en la última nota cuando el acorde la contiene, y el vi la contiene.

## Qué se hizo (en código, sin commit)

- `MelodyFigurePlanner.Settings.ending`, un enum `Ending` añadido al final: `Home = 0` (por defecto, igual byte a byte), `Open`, `ChordRoot` y `Hanging`.
  - **Open:** una nota del acorde que no sea la tónica, primero la 3.ª o la 5.ª de la tríada de casa.
  - **ChordRoot:** la raíz del acorde que suena. Si el acorde es cromático, su primera nota.
  - **Hanging:** la 2.ª de la escala, sobre cualquier acorde.
- Solo cambia la **última nota**: la cadencia de la última frase (`EndGoal`, sin gastar tiradas del azar) y el grupo de notas que admite `ResolveEnds`. Con clímax, un final abierto puede bajar hasta una 3.ª mayor desde la cumbre; Home sigue con «como mucho un tono».
- Riff: la vuelta a la tónica del último compás solo se hace con Home.
- La carta lo expone sin más cableado: `MelodyCardConfigSO.figureSettings.ending`, en el inspector.

## Comprobado sin Unity (dotnet 10, el `MelodyFigurePlanner.cs` real)

- **Home igual byte a byte** que el código de `HEAD`: 15 de 15 combinaciones (5 cartas del juego × 3 progresiones, riff incluido).
- **Lógica del test nuevo** `Ending_Home_IsTheDefault_AndOthersOnlyMoveTheLastNote`: 1.136 comprobaciones y 0 fallos, en todas las figuras, semillas 1–10 y forma libre o pregunta-respuesta.
- **Página de oído:** en los 16 casos solo cambia la última nota (`check.js`).
- **Sin correr:** la suite EditMode en Unity y el juego.

## Archivos

| Archivo | Qué es |
| --- | --- |
| `volcado/` | Proyecto dotnet: cartas del juego (`cartas.json`, de V7) × {RR, RR7, AXIS} × los 4 finales → `notas.json`. `dotnet run -c Release`. |
| `plantilla.html`, `build.py` | Página de oído; `python build.py` escribe `index.html`. |
| `check.js` | `node check.js`: verifica los casos (solo cambia el final, sin duplicados ni compases mudos). |
| `index.html` | Página publicada: https://claude.ai/artifact/3MdPojBhKiycWPVxtAKivF |

**Siguiente.** El oído de Claudio en la página: el resultado se pega en `resultados-AAAA-MM-DD.md`. Con lo que guste:
1. la suite en Unity;
2. clave `ending=` en la receta `melody` del Banco de cartas;
3. prueba en el juego;
4. los SSoT (Melody §7.x) y `CURRENT_STATE`, con el OK de Claudio.

## Rondas 2 y 3 (2026-12-06)

- **Ronda 2** (`ronda2.html`, `build2.py`, `ronda2/`, `check2.js`). Ocho palancas prototipadas fuera del paquete, con el criterio de Claudio: «las composiciones más raras y sorprendentes». Resultados y lectura en `resultados-2026-12-06.md`. Lo que más gustó fue el combinado.
- **Portado al motor: MGP-MEL-OPEN-2.**
  - Las palancas: `restless`, `avoidTonic`, `questionRise`, `anticipate` y `cutEnd`; el final `Door`; y `endingChance` («mientras también tenga chance de salir A»).
  - Comprobado con dotnet (`ronda3/`): Home sigue igual a `HEAD`, 36 de 40 iguales al prototipo y el test nuevo con 789 comprobaciones y 0 fallos.
- **Ronda 3** (`ronda3.html`, `build3.py`, `check3.js`): el motor real, con **dos vueltas** por caso (la 1.ª no llega, la 2.ª resuelve), como pidió Claudio. https://claude.ai/artifact/1VEtPTb6dCdZ8bFiGVpuby
- **En el juego, Banco de cartas:** `melody card=<carta de Ziggy> fig.ending=Hanging fig.restless=1 fig.questionRise=1 fig.anticipate=1` («todo a la vez»). Con `fig.endingChance=0.5`, la mitad de las canciones llega a casa.
