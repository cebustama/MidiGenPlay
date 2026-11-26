# Arranque — WH-1a: el planificador de líneas (acordes como voces)

Prompt de arranque de la fase **WH-1a** de `Sesiones_MidiGenPlay.md`. Escrito el 2026-11-26, al cerrar la sesión de capturas de Jaron Lopez («wormhole»). Es planificación, no autoridad: manda el SSoT y el código.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_planificador_de_lineas.md`. Modo IMPLEMENTATION. Objetivo: un **planificador de líneas** que trace, para toda la progresión de una parte, la voz de arriba (en movimiento contrario a las fundamentales), una nota ancla común y una contramelodía interior por pasos, y que después rellene cada acorde dentro de una franja de registro que admite segundas. Es un modo nuevo del voicing de la carta de acordes, opt-in y byte-idéntico apagado. Solo alturas: el ritmo sigue siendo el de la articulación actual. Antes de escribir código: `/buscar-referencias --all` (voicings con nota común, movimiento contrario, contramelodía, voces interiores), las decisiones en formato D y **una página de oído A–Z antes de programar** (receta en `Documentation~/reference/receta-pruebas-de-oido.md`).

## Antes de empezar: ¿toca?

- **Decisión de Claudio (2026-11-26):** la siguiente sesión de MidiGenPlay empieza la implementación del planificador. **WH-1a pasa por delante de V7** (la melodía escucha a la banda), que sigue en la cola. Va en paralelo a la demo («eso va en paralelo y va todo bien»).
- **La regla de la semana** (`Sesiones_MidiGenPlay.md`, «La regla») sigue valiendo: comprobar que se cumplieron las sesiones de ALWTTT.

## Qué es, en una frase

Hoy el voicer elige **un bloque por acorde** mirando solo el acorde anterior; WH-1a traza **primero las líneas de toda la progresión** (arriba, ancla, contramelodía) y **después** rellena cada acorde, como un arreglista. La máxima de Claudio: «que la banda suene como músicos escuchándose y tocando entre ellos, no como una canción generada por un robot».

## Lo que hay (comprobado el 2026-11-26; releer antes de afirmar)

- **Diseño completo:** `Documentation~/research/2026-11-26-wormhole-y-neorriemanniana.md`. Leer §1 (palabras de Claudio), §3 (tabla de notas comunes), §6 (las cuatro reglas), §7 (prioridad según quién suena), §11 (la brújula de seis direcciones) y **§12 (estado del motor y «acordes como voces»)**. Fases en §13.
- **El voicer:** `Runtime/CoreScripts/Composition/Strategies/VoiceLeading.cs` (`BasicVoiceLeadingVoicer`), con la interfaz `Interfaces/IChordVoicer.cs`: `VoiceChord(pitchClasses, instrument, lastVoicing, cfg, forcedInversion, rng)`. **Es por acorde y codicioso**: solo ve el voicing anterior. Candidatos: inversiones y drop 2 (`GeneratePcCandidates`). Puntuación (`Score`): movimiento total, notas que no se mueven (`weightCommonTone = 0.25`), espaciado y deriva de registro. **No mira la dirección de cada voz** y **`minTopInterval = 3` castiga las segundas** (los clusters).
- **Configuración:** `Data/VoiceLeadingConfig.cs` (ScriptableObject).
- **El compositor de acordes:** `Composers/ChordTrackComposer.cs` (~1.800 líneas). Recibe el `IChordVoicer` inyectado; la articulación (`Articulation/ChordArticulator.cs`, `PlanHits` / `EmitHits`) reparte en el tiempo las notas de un voicing ya elegido. Reshaper: `Articulation/ChordReshaper.cs`. Expresiones: `Data/ChordExpressionType.cs`; plan por compases: HoldThenTurn y AlternateBars.
- **Notas comunes entre escalas:** `ModulationPlanner` (función pura, sin sorteos, semilla solo como clave de hash). Patrón a copiar para el planificador.
- **Alfabeto de calidades:** hasta las novenas (`MusicTheory.ChordQuality`, §4.1 de `authoring/SSoT_Authoring_Chord_Progressions.md`). **No hay `Minor11`**: los ejemplos de los videos no se pueden escribir tal cual en C#.
- **El bajo:** toca la fundamental; los acordes hoy también. La idea de repartir el acorde entre Sibi y Conito está en `ALWTTT25/Docs/reference/ideas/2026-11-12_bajo_y_piano_reparten_el_acorde.md`.
- **Contrato:** `runtime/SSoT_Composer_Backing_Track.md` (voicing, articulación, §6 hint direccional, §7 pin de inversión).

## Alcance de WH-1a

**Entra:**
1. Un planificador **puro** (sin `ctx.rng`, sin Unity, semilla solo como clave de hash) que recibe la secuencia de acordes de la parte (clases de altura, fundamental, acorde «casa») y devuelve, por acorde, las alturas de tres líneas:
   - **Ancla:** la nota común que dura más compases seguidos (desempate: color del acorde «casa», 7.ª, 9.ª u 11.ª, antes que su fundamental). Se corta si no hay nota común (tritono) y vuelve cuando reaparece.
   - **Voz de arriba:** pasos cortos, **en movimiento contrario a las fundamentales** cuando el salto es evidente (clases de intervalo 1 y 6 de la brújula), cierre en una nota del acorde «casa».
   - **Contramelodía interior:** una voz por pasos entre notas del acorde, en sentido contrario a la de arriba (el «espejo alrededor del ancla» de §12).
2. **El relleno:** el resto de notas del acorde dentro de una **franja fija** (una octava por defecto), con **segundas permitidas** junto al ancla (la tensión de semitono), la nota de arriba despejada (nada a menos de 2 semitonos debajo) y la opción de duplicar el ancla una octava abajo.
3. **La intensidad desde la brújula:** cuantas menos notas comunes entre acordes vecinos, más reglas activas (§11). Un solo dato, no trece perillas.
4. **Superficie opt-in** en la carta de acordes o en `VoiceLeadingConfig` (D4). Apagado = byte-idéntico.
5. **Página de oído A–Z** (antes del código), con al menos: los tres ejemplos de los videos (Cm11–E♭m11, Cm11–A♭m11, Cm11–D♭m11), una progresión diatónica (I–V–vi–IV), una cadencia ii–V–I y una progresión de ALWTTT; cada una apagada / encendida, y con y sin fundamental en el piano.

**No entra (fases siguientes, §13 de la nota):** el ritmo propio de la contramelodía y sus notas de paso (WH-1c), el plan de ritmo armónico compartido y la anticipación (WH-1b), la batería y el house (WH-1d), los adornos de compás de giro y la segunda vuelta (WH-1e) y la prioridad según quién suena (WH-1f).

## Decisiones a presentar (formato D, antes del código)

1. **D1 · La costura.** A: una pasada previa que planifica toda la parte y fija, por acorde, las alturas que el voicer debe respetar (el voicer actual sigue para el resto). B: un `IChordVoicer` nuevo que recibe la progresión entera (cambia la interfaz). C: el planificador emite el voicing completo y salta el voicer. *Propuesta: A, porque no toca el contrato del voicer y deja el apagado byte-idéntico de forma natural.*
2. **D2 · Ancla o voz de arriba (D-WH-2 de la nota).** Cuando se pisan, ¿quién manda? *Propuesta: el ancla, salvo en el compás de giro.*
3. **D3 · Las fundamentales.** ¿El piano suelta la fundamental cuando el modo está encendido (la toca el bajo), solo si hay bajo en la parte, o se deja para WH-1c? Afecta a cuántas voces quedan para la contramelodía.
4. **D4 · Superficie.** Campo en `VoiceLeadingConfig` (preset de voicing) o en la carta de acordes (`BackingCardConfigSO`), y cómo encaja con los futuros niveles de coordinación (un dato que resuelve las perillas).
5. **D5 · El m11.** ¿Añadir `Minor11` al final del enum (obliga a tocar a la vez parser, prompt del LLM, editor y lista de sufijos) o probar con m9 y extensiones de color que añade el voicer? Las notas comunes cambian (Cm9–E♭m9 comparten 2, no 3).
6. **D6 · Cómo interactúa con la articulación.** Arpegios, BassUpperSplit y Bossa reparten las notas de un voicing: ¿respetan el orden de las líneas (la de arriba sigue arriba) o se aplican igual que hoy?

## Definición de hecho

- Opt-in; **apagado = byte-idéntico** (test). Determinista: misma semilla, mismas alturas.
- Planificador puro con tests EditMode: los tres ejemplos de los videos dan el ancla esperada (mi♭ / si♭ / mi♭), la voz de arriba va en sentido contrario a las fundamentales en el salto de semitono, ninguna voz salta más de un tono en esos casos, y el tritono corta el ancla.
- Página de oído A–Z aprobada por Claudio y checklist del juego (Banco de cartas) con recetas pegables.
- Suite en verde (la corre Claudio); SSoT del backing al día con su OK.

## Archivos mínimos

- `Runtime/CoreScripts/Composition/Strategies/VoiceLeading.cs`, `Interfaces/IChordVoicer.cs`, `Data/VoiceLeadingConfig.cs`
- `Runtime/CoreScripts/Composition/Composers/ChordTrackComposer.cs`, `Articulation/ChordArticulator.cs`
- `Runtime/CoreScripts/Composition/ModulationPlanner.cs` (patrón de función pura)
- `Documentation~/runtime/SSoT_Composer_Backing_Track.md`, `authoring/SSoT_Authoring_Chord_Progressions.md` §4.1
- `Documentation~/research/2026-11-26-wormhole-y-neorriemanniana.md`
- `Documentation~/reference/receta-pruebas-de-oido.md` y `research/v4-comping-pruebas/` (formato de página y checklist)
- Las capturas de los videos: `D:\Projects\_bandeja\capturas\2026-11-26-wormhole\` (fuera de git)
