# Cola de sesiones de MidiGenPlay

Planning, no autoridad. Creada el 2026-11-09 con las notas de Claudio del fin de semana.

## La regla

**Una sesión de MidiGenPlay se hace solo si esa semana ya se cumplieron las sesiones de ALWTTT del plan** (`ALWTTT25/Docs/planning/active/DEMO-1211_Plan_de_Sesiones.md`; hoy, 3 por semana). Si no, se vuelve a ALWTTT. Aun así, la cola está **siempre planificada**: la siguiente sesión tiene su arranque escrito, para empezar sin pensar cuando toque.

Al cerrar una sesión: marcarla hecha aquí, archivar su arranque y escribir el de la siguiente.

## La línea: que el orden de entrada decida la composición

Idea de Claudio: que el orden de las pistas afecte siempre el método de composición. Si empieza el bajo y la segunda es la batería, se coordinan solas; si entra la batería con acentos, la melodía o el ritmo de los acordes se ajustan a ella, y así. Como una jam: cada músico improvisa y se suma a lo que ya está.

Hoy el orden es fijo por rol (MGP-ALWTTT-BASS-ORDER-1: Backing primero, semillas por rol y músico). Llegar a la idea pide que cada pista publique lo que otras escuchan (acentos, golpes) y, después, que el orden de entrada elija quién guía.

## Cola

| # | Sesión | Arranque | Estado |
| --- | --- | --- | --- |
| 1 | **Mejores baterías: acentos y fills.** Acentos publicados por la pista de ritmo; fills por lista ponderada y procedurales; variedad para que no sea monótono. | `ARRANQUE_acentos_y_fills.md` | Lista para empezar |
| 2 | **Los demás escuchan los acentos.** Bajo, luego comping de acordes, luego melodía, siguiendo los acentos publicados (uno por batch, según lo que decida la sesión 1). | Por escribir al cerrar la 1 | Planificada |
| 3 | **El orden de entrada manda.** Quien entra primero guía y los siguientes se ajustan (también el bajo guiando a la batería); qué hacen los demás en un fill. Decisión de contrato frente a BASS-ORDER-1. | Por escribir | Planificada |
| 2 bis | **Transiciones entre pistas.** Uno o dos compases que cosen la pista que termina con la siguiente (según las cartas), para que la banda suene a reacción y no a bloques. No sustituye a las progresiones de cada carta: resuelve solo la costura, a partir del último acorde de A, el primero de B y sus tonalidades. Estrategias de acordes, elegidas por peso o por parámetros (tensión, carta): dominante del destino (por defecto), ii–V al destino, acorde pivote común, aproximación cromática, corte / «hit». Batería = fill (sesión 1); bajo = notas de paso a la tónica del destino (sesión 3); melodía = silencio o anticipación. **Pregunta de integración (ALWTTT, sin comprobar):** cómo encadena el paquete las secuencias, y el punto de no retorno (congelar la config de la siguiente pista al entrar en el último compás). La transición no puntúa (no romper el «previsto = real» del Big Num). Prototipo barato antes: oír las estrategias en el taller armónico web. | Por escribir al cerrar la 1 | Idea (Claudio, 2026-11-10), después de la demo |
| — | **Prueba de oro entre lenguajes: motor C# ↔ taller armónico JS.** El taller (`ALWTTT25/Docs/reference/taller-armonia/template.html`) imita a mano `RomanProgressionParser` y `AllowedSuffixes`; hoy nada avisa si se separan. Un test EditMode exporta a JSON cómo lee el motor cada caso de un catálogo, y `scripts/oro.js` compara el taller con ese JSON. Sirve en las dos direcciones: un cambio del motor se nota en el taller, y un experimento que funcione en la página se pasa a C# a mano y la prueba confirma que dan lo mismo. El agente de armonía valida con el taller, así que también lo protege. | Por escribir | Idea (Claudio, 2026-11-10: «me parece importante»; desde `agente-armonia`) |
| — | **Niveles armónicos en el motor (prioridad 2 de Claudio, 2026-11-11).** Port a C# de `arrange()` del taller armónico (`ProgressionLevelArranger`, corre después de `ChordProgressionRequality`), perillas como asset (`HarmonicLevelProfileSO`, por nivel y por perfil de estilo) y **test de paridad** con la prueba de oro del taller (la misma salida para el mismo catálogo); es la «prueba de oro entre lenguajes» de la fila anterior, en la dirección taller → motor. Más los pedidos del alfabeto que salen de la Biblioteca de Music Lab: menor con 7.ª mayor, inversiones, 6/4, tres acordes por compás. Después, en ALWTTT: rejugar la carta sube el nivel (D6). Diseño en `ALWTTT25/Docs/reference/taller-armonia/revision-music-lab-recursos-2026-11-11.md` §5. Empieza cuando el taller cierre P1–P5 (`ARRANQUE_niveles_recursos.md` de esa carpeta). | Por escribir; desbloqueada: el taller cerró P1–P5 el 2026-11-11 (v4, referencia `taller-armonia/scripts/oro-v4.json`, 792 casos; perillas nuevas `cadenaDominantes`, `disminuido`, `bVI7Menor`, `iiDelDestino`, `paso:"iiV"`, `remate:"deslizado"|"iiV"`; reglas en `revision-music-lab-reglas-P1-P5.md`) | Planificada, después de la demo |
| — | **Notas erróneas a propósito («Nervioso», desde ALWTTT).** Pedir a una pista un porcentaje de notas falsas, deterministas (misma semilla, mismos errores) y evidentes (fuera de escala, a destiempo, en el acento), para que un músico nervioso se oiga equivocarse; ALWTTT baja el porcentaje loop a loop. Nota completa en `ALWTTT25/Docs/reference/ideas/2026-11-11_nervioso.md`. | — | Idea (Claudio, 2026-11-11), después de la demo |
| — | **Galope de bajo y guitarra.** Ritmo de galope (corchea + dos semicorcheas) tocado juntos por bajo y guitarra. Encaja como figura compartida de la sesión 2 o 3, o como sesión corta propia; decidirlo al cerrar la 1. | — | Idea (Claudio, fin de semana del 2026-11-07) |
