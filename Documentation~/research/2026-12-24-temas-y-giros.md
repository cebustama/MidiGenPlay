# Temas y giros · cómo llega a las cartas lo que se aprobó en CONOCIDAS-1

2026-12-24. Diseño propuesto por el agente (✦ IA), sin decidir ni programar. Parte de `2026-12-24-conocidas-pruebas/resultados-2026-12-24.md`.

## Regla para todo lo que venga

Claudio, 24-dic: «cómo hacemos que esto sea alcanzable en términos de cartas: **cuáles, de quién y en qué orden**? Recuerda estas preguntas para todo el diseño de melodías y progresiones de aquí en adelante». Toda propuesta de melodía o progresión lleva esas tres respuestas.

## 1. Quién manda sobre los acordes

**Hoy (código leído, no ejecutado):**

- La carta de melodía ya puede traer su progresión (`MelodyCardConfigSO.progressionOverride`), pero solo vale si la parte no tiene ninguna. Con una carta de acordes que traiga la suya, gana la de acordes y la consola avisa (`MelodyTrackComposer.ResolveProgression`, D-MELFIG-3b).
- Para los acordes, el orden es: impuesta en el render > `progressionOverride` de la carta > su paleta > patrón > la de la casa (`SongOrchestrator.BackingTrackCarriesHarmonySource`).
- Imponer una progresión a la pista de acordes ya funciona y conserva lo demás de la carta: figura, instrumento, acentos. Es `patternOverride` sobre Backing.

**Propuesta: la carta «Tema».** Es la idea de Claudio («fixed»). Un Tema guarda melodía escrita y progresión propia. Mientras suena:

- Cualquier carta de acordes pone articulación, instrumento, técnica y acentos, y toca la progresión del Tema.
- El orden no importa: acordes antes o después dan lo mismo desde el siguiente loop.
- Si entra otro Tema, manda el último. Si el Tema se va, la carta de acordes recupera su progresión.
- La previsión lo dice: «sigue el tema de Ziggy».

El motor casi no cambia: ALWTTT pasa la progresión del Tema como impuesta a Backing.

**Lo que se pierde, y por qué conviene que haya pocos:** con un Tema en juego, dos cartas de Sibi se distinguen menos, porque ya no se oye su progresión. Si toda melodía fuera Tema, sobrarían las paletas de acordes. Las melodías por figura siguen como hoy.

**Los acordes cambian sin romper el Tema (caso F).** Una progresión cualquiera puede chocar con la melodía. El Tema guarda dos o tres «suelos» ya oídos, y una carta de Sibi con la palabra **Rearmonizar** pasa al siguiente.

## 2. Variaciones sin un asset por cada una

Un solo asset base y una lista de **giros**: operaciones con parámetros que se aplican al componer. Hay dos precedentes que ya funcionan así, sobre una copia y sin sorteos del motor: `ChordProgressionRequality` (cambia calidades según el modo) y `ProgressionLevelApply` (adornos por semilla, desde la vuelta 2).

| Giro | Parámetros | Sale de |
| --- | --- | --- |
| **Cola** | cuántos acordes del final y cuáles los sustituyen | A (IV–iv–I), B (♭VI–♭VII–I) |
| **Modo** | modo de destino | C, E |
| **Último acorde** | calidad o grado nuevo | D (acaba en mayor) |
| **Suelo** | qué rearmonización del Tema | F |
| **Espejo** | eje | ESPEJO-0, si se aprueba |

Comunes a todos: **desde qué vuelta** (2 por defecto: la primera se oye tal cual), **peso** y semilla de la canción. La Folía sería un asset con `Cola(4, ♭VI–♭VII–I–I)`. Cada base lleva solo los giros que se han oído en ella; una lista abierta para todas daría combinaciones que nadie ha escuchado.

**Límite:** un giro que toca una melodía escrita debe cambiar también la melodía, o la nota larga choca (en A, la voz baja a ♭6 con el iv). Con melodías por figura no hace falta: leen el acorde.

## 3. Cuáles, de quién y en qué orden

| Caso | Cartas y orden | Qué falta |
| --- | --- | --- |
| A, B, C, D | Una carta de acordes de **Sibi**. El giro entra solo en la segunda vuelta | Giros; bases en borrador |
| E · otro modo | **Ziggy** juega el Tema; **Sibi** acompaña; después, la carta de modo menor | Tema. La melodía está escrita en grados y debería seguir al modo; los acordes, solo si la base permite recalcular calidades. Sin probar |
| F · otros acordes | **Ziggy** juega el Tema; en un loop posterior, **Sibi** juega Rearmonizar | Tema, suelos y la palabra |
| G · el bajo la roba | **Ziggy** juega el Tema de Grieg; después, una carta de **Conito** que se lo quita y Ziggy lo termina | Que el bajo toque los compases de otra pista. Hoy solo responde (`BassAnswerPlanner`) |
| H · el motivo | **Ziggy** juega el Tema; la segunda vez (repetirlo o alargar) entra desarrollado | «Desarrollar», abajo. Es FIG-VAR |

Las cartas aún no tienen efecto de juego. El público puntúa género e instrumento, no armonía (`ALWTTT25/Docs/reference/ideas/2026-12-22_espejos_sibi_y_c2.md`, «Límites»): sin efecto propio, serían solo sonido.

## 4. Por qué funciona Fray Santiago

Lectura del caso H, nota por nota. La teoría de fondo (Meyer, *Emotion and Meaning in Music*; Huron, *Sweet Anticipation*) va de memoria, sin cotejar.

1. **La canción fabrica su propia expectativa.** Repite cada frase: 1231 1231, 345 345. Al cuarto compás ya sabes qué viene, aunque no la conocieras.
2. **La sorpresa cae donde esperas algo concreto:** el principio de la tercera frase, no un punto cualquiera.
3. **Cambia una cosa y conserva el resto.** 1-2-3-1 pasa a 1'-7-6-1': mismo ritmo, mismos tamaños de paso, dirección contraria. Por eso se reconoce.
4. **Los acordes avisan.** Tras cuatro compases de tónica quieta entra vi: el oído sabe que ha cambiado algo.
5. **Se repite y deja de parecer un error.** 6-5-4-6 es la misma idea más abajo.
6. **Vuelve a casa.** Reaparece 3-4-5 tal cual y cierra 2-7-1.

**Lista para el sistema.** Una variación sorprende bien si:

- [ ] la idea se ha oído al menos dos veces;
- [ ] cambia en un límite de frase;
- [ ] conserva el ritmo y cambia una sola dimensión (dirección, modo, acordes o músico);
- [ ] el cambio se repite una vez;
- [ ] vuelve un trozo reconocible antes de cerrar.

Los demás casos la cumplen en parte: E cambia solo el modo; F, solo los acordes; G, solo el músico. **Es una hipótesis con un caso muy claro, no una ley.** La página siguiente debería romper cada punto por separado para ver cuál pesa.

**En el motor:** operación «Desarrollar» sobre una melodía escrita, sin sorteos: tomar el motivo (primer compás), invertirlo, ponerlo en secuencia, devolver el segundo motivo y cadenciar. Primer cliente: la segunda vez de un Tema.

## 5. ¿Cuánto se puede cambiar antes de que sea otra? (nota de Claudio en A)

Página de oído **DISTANCIA-0**: el canon con 1, 2, 3… acordes cambiados, y la misma cantidad cambiada al principio, en medio o al final; con melodía y sin ella. La pregunta es una sola: «¿sigue siendo ella?». Da el tope de giros por vuelta.

## Decisiones

| # | Pregunta | Opciones | Recomendación ✦ IA |
| --- | --- | --- | --- |
| D-TEMA-1 | ¿Quién manda con un Tema en juego? | A) el Tema, siempre · B) quien entró primero · C) como hoy, los acordes | **A** |
| D-TEMA-2 | ¿Cuántos? | A) pocas cartas raras · B) cualquier melodía | **A** |
| D-TEMA-3 | ¿Los giros son automáticos o de carta? | A) automáticos desde la vuelta 2 · B) solo con carta · C) los suaves (cola, último acorde) automáticos; modo, suelo y espejo, con carta | **C** |

## Orden propuesto

1. DISTANCIA-0, a oído, con la lista del punto 4.
2. **GIROS-1** (motor): cola y último acorde, sobre la Folía y la rueda de quintas. Sin assets duplicados.
3. **TEMA-1** (motor y ALWTTT): el Himno y la gruta de Grieg, con la regla de quién manda.
4. Desarrollar y «el bajo la roba», con FIG-VAR.
