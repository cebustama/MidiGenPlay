# Arranque: melodías por figura (F1 de la voz de Zig)

Prompt de arranque de la sesión **V2** de la tanda extra de `Sesiones_MidiGenPlay.md`. Lo escribí el 2026-11-13 al cerrar la sesión de la voz de Zig. Es planificación, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_melodias_por_figura.md`. Objetivo: portar a C# el compositor de melodías por figura del Taller de melodías de ALWTTT, con paridad JS = C#, como se hizo con las frases del bajo. Lo que hay que portar: escalera, zig-zag, saltos, ola, pedal, secuencia y paseo, más ritmo por celdas y reglas. Va opt-in: con el modo apagado, el resultado es byte-idéntico. Añade un importador del código `TM1` del taller. Empieza leyendo lo que existe y preséntame las decisiones en formato D antes de construir.

## Antes de empezar

- **Regla de Claudio:** MidiGenPlay va cuando esa semana ya se cumplieron las sesiones de ALWTTT. El 2026-11-13 Claudio dijo que van adelantados esta semana y la siguiente, y pidió sesiones extra de MidiGenPlay.
- **Cambio de alcance (2026-11-13):** D-ZIG-4 ponía F1 después de la demo. Esta tanda lo adelanta **solo en el paquete**. Entra en el juego en MUSICA-1 de ALWTTT, y solo si pasa la prueba de oído. Si no pasa, se queda apagado.
- **Commits** solo con pathspec: en ALWTTT puede haber otra sesión trabajando a la vez.
- **Dudas musicales**, a Music Lab (subagente).

## Lo que hay (comprobado el 2026-11-13; releer antes de afirmar)

### La fuente: el taller

El compositor está en `ALWTTT25/Docs/reference/taller-melodia/motor-canto.js`:
- `componer(p)` en ≈ l. 86;
- `ritmo(p, rr)` (celdas) antes de esa línea;
- `FIGURAS`, `ESCALAS` (16, de las que 7 existen en el juego), `PROGRESIONES`, `gradoAMidi` y `acordeEnGrados`.

Detalles que importan para la paridad:
- **Azar:** `rngDe(semilla, sal)` es `MV.mulberry32(seed ^ fnv1a(sal))`, con las sales `'mel'` y `'rit'`. Es portátil con `uint` y `unchecked`.
- **Celdas:** los pesos usan `Math.exp`. Al portarlo con `double`, la elección acumulada puede separarse en el último ulp. Hay que medirlo, y si pasa, cuantizar los pesos.
- **«Rise Up (exacto)»** copia `MelodyPattern_RiseUp_44_8m.asset` tal cual.

La UI y los parámetros están en `template.html`, sección «Melodía nueva»:
- figura, sube/baja en grados, dirección, rango;
- densidad, síncopa, silencios, swing;
- reglas: post-salto (von Hippel y Huron 2000), acorde en 1 y 3, cadencia, firma.

El código `TM1` y «Copiar para la carta» dan `melodiaPropuesta`.

### El destino: MidiGenPlay

Hoy la melodía se elige **nota a nota**:
- `IMelodyStrategy.PickNext` (`Runtime/CoreScripts/Composition/Interfaces/IMelodyStrategy.cs`);
- `MelodyStrategyId`: NearestChordTone, ScaleFlow, AscendingClimb;
- fábrica en `MelodyTrackComposer.cs` ≈ 1067 y `MidiGenerator.cs` ≈ 215.

La carta es `MelodyCardConfigSO : TrackStyleBundleSO`, con `leadingOverride`, `phrasePaletteOverride`, `style` (`MelodicStyleSO`) y `patternOverride` (`MelodyPatternData`, que es como suena Rise Up).

El compositor del taller piensa **la frase entera**: primero las celdas de ritmo, luego el contorno de la figura. No encaja en `PickNext`.

### El molde: las frases del bajo (MGP-BASS-PHRASE-1)

Se hizo así:
- un planificador puro, `BassPhrasePlanner`;
- un modo opt-in en la carta;
- paridad en 1.824 casos con `ALWTTT25/Docs/reference/taller-bajo/paridad/`;
- un importador con vista previa: `Editor/BassWorkshopImport*.cs`, código `TB1`, «qué cartas usan este bundle».

## Decisiones que la sesión debe presentar (formato D)

1. **Dónde vive:**
   - **A:** un planificador puro `MelodyFigurePlanner` que llena la parte entera, como el bajo, con un modo en la carta. Recomendado.
   - **B:** una cuarta `IMelodyStrategy`, que no ve la frase.
   - **C:** generar un `MelodyPatternData` al vuelo.
2. **Qué manda sobre la armonía:** el taller usa su propia progresión. En el juego la manda el Backing: hay que leer los acordes compartidos para la regla «acorde en 1 y 3» y para la cadencia.
3. **Escalas:** solo las 7 del juego, o las 16, añadiendo las que faltan al catálogo de tonalidades.
4. **Qué se porta en este batch:** las 7 figuras con las celdas y las reglas. La firma de Zig y la segunda voz (DUET-1) quedan fuera.
5. **Importador:** `TM1` → `MelodyCardConfigSO`, con vista previa, igual que `TB1`.
6. **Paridad:** el catálogo de casos (figura × semilla × escala × parámetros) y el umbral. Todo igual, como en el bajo.

## Hecho si…

- El modo figura existe en la carta y, apagado, la suite da lo mismo que antes.
- Hay paridad JS = C# en todo el catálogo.
- El importador aplica una versión del taller a una carta TEST de ALWTTT.
- Claudio la oye en el juego con las cartas TEST (DEV-TEST-1) y la semilla fijada en F12. Para eso conviene haber hecho antes **V1, pruebas repetibles**.
- **Oído con el banco (P1, hecho el 2026-11-14):** *ALWTTT ▸ Banco de cartas* renderiza la parte A con la cadena del gig sin Play, con paridad de bytes comprobada. Columna A con la carta de melodía actual y columna B con el modo figura, misma semilla, ⇄ para alternar. Es la forma rápida de la prueba de oído; el gig queda para la confirmación final.
