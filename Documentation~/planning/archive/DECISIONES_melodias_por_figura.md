# Decisiones: melodías por figura (MGP-MEL-FIGURE-1)

Respondidas por Claudio el 2026-11-14 en el wrapped (https://claude.ai/artifact/49MAHQ21B2kUS6a1gL3h1Q, db `decisiones`; fuente en `Documentation~/reference/melodias-figura-wrapped/`). Planificación, no autoridad: la autoridad, cuando cierre el batch, es el SSoT de melodía.

| D | Elección | Qué queda decidido |
| --- | --- | --- |
| D-MELFIG-1 | A | Planificador puro `MelodyFigurePlanner` (grados y tiempos, sin Unity ni `System.Random`); el composer emite como el camino patrón. `melodyMode = Procedural \| Figure` en `MelodyCardConfigSO`, Procedural por defecto. |
| D-MELFIG-2 | A | Precedencia: override de render > `patternOverride` de la carta > modo figura > `TrackParameters.Pattern` > procedural. |
| D-MELFIG-3 | A | Manda el Backing: el planificador recibe el grado raíz del acorde que suena y forma la tríada en la escala. **Nota de Claudio:** si no hay progresión (la melodía va primero), se elige una; y la carta debe poder forzar una progresión aunque ninguna lo haga aún. |
| D-MELFIG-3b | A | `progressionOverride` opcional en la carta: se aplica solo si la parte aún no tiene progresión; si llega tarde, aviso en el log. Sin progresión: la procedural de hoy (con los parámetros de la carta, a la cola). |
| D-MELFIG-4 | B, en su propia sesión | Se añaden las escalas que faltan, pero antes hay que diseñarlo: los modos están ligados a palabras clave del gameplay (HAPPY, SAD, FUNKY…) y a `TonalityEffect` (RandomMajorish/Minorish). Preguntas de Claudio: ¿subsección de otras?, ¿encapsuladas?, ¿la palabra clave en la carta? Consultar a Music Lab. En este batch: el planificador acepta escalas de cualquier largo y la paridad cubre las 16. Arranque: `ARRANQUE_tonalidades_nuevas.md`. |
| D-MELFIG-5 | A | Solo 4/4; en otro compás vuelve al procedural con un aviso. Celdas de 3/4 y 6/8 a la cola (Music Lab). |
| D-MELFIG-6 | A | Semilla fija de la carta por defecto; interruptor «variar por canción» que mezcla el `trackSeed`. |
| D-MELFIG-7 | A | Una sola octava de base que deje la melodía entera dentro del instrumento, centrada, sin azar. |
| D-MELFIG-8 | A | 7 figuras, celdas (con 3+1), reglas, velocidad con crescendo y notas de la firma. Fuera: caída, Rise Up exacto, DUET-1. **Nota de Claudio (prioritaria):** quiere añadir y probar estilos de voz fácilmente (¿assets?), y explorar sílabas y el potencial de Pink Trombone → ALWTTT `Docs/planning/active/ARRANQUE_estilos_de_voz.md`, siguiente sesión extra. |
| D-MELFIG-9 | A | Importador `TM1` / JSON → vista previa → aplicar a `MelodyCardConfigSO`; carta TEST de figura en ALWTTT. |
| D-MELFIG-10 | A | Paridad en todo el catálogo, umbral todo igual; si `exp` o `sin` separan casos, cuantizar en los dos lados. |
| D-MELFIG-11 | A | Apagado = byte-idéntico: suite completa más prueba de huella. |
| D-MELFIG-12 | A | La firma no recortaba la nota previa desde la segunda frase (el taller la buscaba con `filter().pop()` en el array que crece). Arreglado en el taller y en C#: se recorta la nota previa real justo hasta la firma. Paridad repetida: 5.088 idénticos. |

## Cierre (2026-11-14)

- **Cerrado.** Suite en verde dos veces (Claudio). Banco de cartas: el bajo y la batería idénticos entre A y B; «se nota la diferencia y es bastante mejor». Importador probado con un TM1 de Ola: «funciona muy bien».
- Pregunta de Claudio, ¿todas las notas en la escala y los acordes?: sí en la escala, siempre; en tiempos 1 y 3, notas de la tríada diatónica (8.736 de 8.736, test nuevo). Hueco: un acorde cromático se lee como su tríada diatónica (a la cola).
- El campo `figure` de la carta pasa a `figureSettings` (error del Inspector `figure.figure`).
- Taller de melodías: selector «Rise Up · recetas · Nueva» y la figura destacada (pedido de Claudio), artefacto y web.

## Estado durante la sesión (2026-11-14)

- Hecho, sin commit: `MelodyFigurePlanner` (Runtime), modo figura y `progressionOverride` en `MelodyCardConfigSO`, `ComposeFigure` + `ResolveProgression` en `MelodyTrackComposer`, `ResolvedSource.CardFigure`, importador `MidiGenPlay ▸ Melody ▸ Import Melody Workshop Version…`, tests (`MelodyFigurePlannerTests`, `MelodyWorkshopImportTests`), carta TEST Melody Figure en `DevTestCardsCreator` (ALWTTT).
- Paridad JS = C#: 5.088 casos / 129.564 notas idénticos (`ALWTTT25/Docs/reference/taller-melodia/paridad/figuras/`). Compila fuera de Unity (solo fallan archivos de UI por TextMeshPro, ajenos).
- Hallazgo: la firma no recorta la nota anterior desde la segunda frase (el taller busca la «nota previa» en el array que va creciendo); portado tal cual por la paridad. Decisión pendiente: D-MELFIG-12.
- Falta (Claudio): suite en Unity, Create Test Cards, banco A/B, probar el importador, oído.
