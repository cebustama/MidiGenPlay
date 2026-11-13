# Arranque: las frases del bajo, al juego

Prompt de arranque de la continuación de la sesión 2a bis de `Sesiones_MidiGenPlay.md`. Lo escribí el 2026-11-12, al cerrar la parte del taller. Es planificación, no autoridad.

## Pegar en la sesión nueva

> Lee y sigue `Documentation~/planning/active/ARRANQUE_bajo_frases_port.md`. Objetivo: portar a C# el modo C del Taller de bajo (frases ancladas en el bombo y el crash; `accentFollow = Phrases`) con prueba de paridad JS = C#, y un importador en Unity que aplique una versión guardada del taller (JSON «Copiar para la carta» o código TB1) a una carta de bajo y de ritmo. Las decisiones D0–D9 ya están tomadas: no las reabras. Preséntame solo las decisiones nuevas en formato D antes de construir.

## Antes de empezar

- Regla de Claudio: MidiGenPlay va cuando esa semana ya se cumplieron las sesiones de ALWTTT del plan DEMO-1211 (`ALWTTT25/Docs/planning/active/DEMO-1211_Plan_de_Sesiones.md`). La semana del 9 al 13 de noviembre ya está cumplida.
- Commits solo con pathspec. Las dudas musicales, a Music Lab (subagente).

## Lo que hay (comprobado el 2026-11-12; releer antes de afirmar)

- **Prototipo aprobado.** Claudio oyó C en el Taller de bajo (https://claude.ai/artifact/4jqLinQEZaRZLQ8PByhopd; web `/privado/taller-bajo/`): «está increíble». El motor es `PHR`, dentro del bloque `/*ENGINE*/` de `ALWTTT25/Docs/reference/taller-bajo/template.html`, escrito para portarlo 1:1 (hash entero murmur3, sin `Math.random`, beats en double, sin DOM).
- **Diseño y fuentes:** `IDEA_bajo_frases_en_acentos.md` (lo que pidió Claudio), `research/2026-11-12_bajo_frases_music_lab.md` (las 12 frases, la velocidad, las notas muertas y los niveles) y la fila 2a bis de la cola (decisiones).
- **Decisiones tomadas:**
  - D1 = A: el instrumento sale de los onsets publicados (`ctx.GetRhythmOnsetsForPart`). El canal de acentos no cambia.
  - D2 = B: los anclajes son bombo y crash; hay opción de «seguir la caja».
  - D3 = A: las 12 frases van en el código.
  - D4 = A: un modo `Phrases` en `AccentFollowMode`, añadido al final del enum.
  - D5: `phraseStyle`, con Rock por defecto.
  - D6: la ley de velocidad de Music Lab.
  - D7: notas muertas, apagadas por defecto.
  - D8 = A: anticipación.
  - D9: los niveles de pista quedan fuera, pero Claudio los quiere pronto.
- **Campos propuestos** (son los que escribe «Copiar para la carta»): `phraseStyle` (Rock / Pop / Funk / Ballad), `phraseFollowSnare`, `phraseDeadNotes` (Off / Snare), `phraseAnticipation` y `phraseSeed`.
- **Reglas del motor PHR** (resumen; manda el código JS):
  - Anclajes:
    - Son anclajes los inicios de acorde y los instantes en que el bombo o el crash suenan fuertes, con `(vel/127)² ≥ umbral`.
    - Si un bombo sincopado anticipa un cambio de acorde dentro de un pulso, toca ya el acorde siguiente y quita el anclaje de ese cambio.
    - Un bombo sincopado que no anticipa nada se salta con p = 0,4, salvo que sea el primero del compás.
    - Cada estilo limita los anclajes de batería por compás: rock 3, pop 3, funk 4 y balada 2.
    - En modo Gap no hay nada desde el primer acento de fill del compás hasta el final del compás.
  - Frases:
    - Se elige la plantilla más larga que quepa en el hueco y en el estilo, con un sorteo por hash con la sal 1.
    - La duración de cada nota es la de la plantilla × `gate` del estilo. La última nota dura como mucho el 70 % de su espacio.
    - Se deja una cola de 1/8 de pulso antes del anclaje siguiente (1/4 en funk).
  - Velocidad:
    - Primera nota: B + round(16 × peso), con +6 en el último anclaje de los compases 4 y 8.
    - Nota de paso: B − 12. Octava en funk: B − 4. Resto: B − 6.
    - Variación ±4 por hash con la sal 3. Todo se limita entre 40 y 120.
  - Nota de paso «A»: medio tono si cambia el acorde (abajo en rock, pop y balada; alterna en funk) y un paso de escala si no cambia. Nunca por debajo de MIDI 28.
  - Notas muertas en la caja:
    - Solo golpes de caja con vel ≥ 70, y solo cuando el bajo está en silencio y no empieza una nota en el 1/8 de pulso siguiente.
    - Probabilidad 0,7 (sal 4). Duración 0,0625 pulsos. Velocidad 32 ± 4 (sal 5).
    - La altura es la de la última nota tocada.
- **Diferencias del taller con el juego que el port tiene que resolver:**
  - La octava: en el juego la decide `ctx.rng`; en el taller la raíz va siempre entre MIDI 28 y 39.
  - La escala: el taller trabaja en Do mayor o eólico.
  - La semilla del bajo: decidir de dónde sale. Opción: `ResolveFillSeed` del trackSeed o un campo de la carta, y `phraseSeed` como semilla extra.
  - La base B de la velocidad: en el taller es la del evento de la progresión.
- **Versiones guardadas:** el taller guarda versiones (db del artefacto o navegador). El código TB1 es `TB1:` + JSON de los controles en base64. «Copiar para la carta» da el JSON con los nombres de campo de `RhythmCardConfigSO` y `BasslineCardConfigSO`.
- **Modo 🎲 Aleatorio** en el taller: cada vuelta trae ajustes al azar, de solo el bajo o de bajo y batería. Lo pidió Claudio el 2026-11-12. El paso entre vueltas no se comprobó con audio en el navegador.

## Decisiones que la sesión debe presentar (formato D)

1. **Semilla y octava** del modo Phrases en el juego (ver arriba).
2. **Importador:** una ventana de editor o un botón en `BasslineCardEditorWindow`; si escribe en una carta existente o crea una nueva; qué hacer con el patrón de batería, que en el JSON va por GUID, y con la paleta de fills. Normalize → preview → apply, sin escrituras silenciosas.
3. **Paridad:** extender `paridad/` (casos.mjs + Paridad.cs) con casos de PHR.
4. **¿Exportar desde el juego al taller?** Una carta → código TB1, para oírla en la web.

## Pendiente heredado

- Niveles de pista (D9 = B «pronto»): propuesta de Music Lab N1–N4 en la nota de research; en ALWTTT, `Docs/reference/ideas/2026-11-12_niveles_de_pista.md`.
- 2b, el comping (`ARRANQUE_comping_escucha.md`), después.
- Oír en el juego una carta con `accentFollow = Attacks`.

## Al cerrar

Archivar este arranque, marcar la fila en `Sesiones_MidiGenPlay.md`, SSoT del bajo (§3.8 o §3.9), changelog y `CURRENT_STATE.md` (con el OK de Claudio), y dejar listo el arranque siguiente.
