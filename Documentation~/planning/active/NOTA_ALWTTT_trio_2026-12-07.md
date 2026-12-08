# NOTA para ALWTTT (sesión COBERTURA-2) · MGP-TRIO-1 · 2026-12-07

De la sesión MGP-TRIO-1 de MidiGenPlay (NORMALIZA-COMPAS-1, página de la rebanada 4, PARSER-M7-1). Esta sesión
**no tocó ALWTTT**. El paquete se carga desde su carpeta, así que los dos cambios de código aparecen en el Unity de
COBERTURA-2 al recompilar.

**Estado (2026-12-08):** suite EditMode en verde (Claudio) y commits hechos en MidiGenPlay, sin subir:
`01123d7` (NORMALIZA-COMPAS-1) y `45107d4` (PARSER-M7-1). Los SSoT del paquete ya están al día (`97c604b`).

**De oído (2026-12-08, `research/2026-12-07-normaliza-compas/resultados-juego-2026-12-08.md`):** 4/4 sobre 5/4 y 3/4,
✓. 4/4 sobre 6/8 «suena más 3/4» (~) y 6/8 sobre 4/4 no se entiende (✗): entre compás simple y compuesto el patrón
conserva el tiempo real y choca con el pulso. Queda como NORMALIZA-COMPAS-2. **Para las cartas:** no forzar un patrón
de 6/8 en una parte de 4/4 ni al revés; las paletas hermanas por compás siguen siendo el camino.

## 1. NORMALIZA-COMPAS-1 · un patrón de otro compás ya no se estira

| Qué | Nombre | Dónde |
| --- | --- | --- |
| Enum | `MeterFitMode { KeepBeats = 0, Stretch = 1 }` | `Runtime/CoreScripts/Composition/DrumMeterFit.cs` |
| Campo de la carta | `RhythmCardConfigSO.meterFit` (por defecto `KeepBeats`) | `Data/RhythmCardConfigSO.cs` |
| Función | `RhythmTrackComposer.FitPatternToMeter(pattern, timeSignature, mode)` | `Composers/RhythmTrackComposer.cs` |

- **Qué cambia de oído.** Solo cuando el patrón y la parte tienen distinto número de tiempos (antes se estiraba):
  ahora cada golpe conserva su sitio en tiempo real. Compás más largo: el patrón vuelve a su paso 0 (4/4 sobre 5/4 =
  tiempos 1 2 3 4 1). Más corto: se corta. Otra unidad: una negra dura dos corcheas (4/4 sobre 6/8 = sus tres
  primeras negras).
- **Qué no cambia.** Patrón y parte con el mismo número de tiempos: el mismo asset, igual byte a byte. Las cartas de
  género con paleta hermana (`DrumPaletteByMeter`) no pasan por aquí en 4/4, 3/4, 5/4 y 6/8.
- **Afecta a COBERTURA-2:** las recetas con `pattern=` forzado sobre otro compás (columna B de las pruebas 1–5 de
  `compases.json`) ya no suenan estiradas. El aviso `[C1b]` de `DrumPaletteByMeter` que dice que sin paleta hermana
  «el motor estira como antes» queda desfasado: ahora repite o corta.
- **Pedido para el Banco:** clave `drums fit=beats|stretch` (escribe `meterFit` en el clon del bundle, como las demás),
  para poder oír el estirado como modo. Sin ella no hay A/B de `Stretch`.
- **Idea abierta (N4):** una carta de polirritmia solo necesita `meterFit = Stretch` y un patrón de otro compás.

## 2. PARSER-M7-1 · «M7» es mayor 7

- `IM7`, `IVM7` → `Major7` (antes `Minor7`). `IM9` → `Major9`, `IM6` → `Major6`, `IIM` → mayor. `Im7`, `im9`, `im6`
  siguen siendo menores. `maj7`, `Maj7`, `MAJ7`, `ma7`, `Δ7` no cambian.
- `mM7`, `mmaj7`, `mMaj7`, `mm7`, `minmaj7` (menor con séptima mayor): antes `Major7`; ahora **tríada menor con
  aviso** en consola (la calidad no existe en `ChordQuality`).
- `IM11` ya no se lee como `Minor11`: aviso y calidad diatónica.
- **Ninguna progresión guardada cambia.** Revisados los 57 assets con `originalInput` de MidiGenPlay y ALWTTT y los
  scripts y JSON de sesión: nadie usa esos sufijos.
- **Taller armónico (`Docs/reference/taller-armonia/template.html`), sin editar. Dos líneas quedan desfasadas:**
  - l. 272: la lista de alias de `maj7` incluye `mm7` y `mmaj7`; en el motor ya no son mayor 7.
  - l. 317: el aviso «MidiGenPlay pasa el sufijo a minúsculas, así que «M7» se lee como m7» ya no es cierto.

## 3. Página de oído de la rebanada 4 (CONEXION-1)

No afecta a ALWTTT todavía. Página: https://claude.ai/artifact/7n7aatYdieuGKRYoP3ev3R; fuente en
`research/2026-12-07-conexion-r4-pruebas/`. El motor de la rebanada 4 queda para otra sesión.

## 4. Mapa de herramientas de prueba

`ALWTTT25/Docs/reference/Herramientas_de_prueba.md` no se tocó. Le falta, cuando COBERTURA-2 pase por ahí: la batería
`MidiGenPlay/Documentation~/research/2026-12-07-normaliza-compas/normaliza-compas.json` (7 pruebas, NORMALIZA-COMPAS-1)
y, si se añade, la clave `drums fit=`.
