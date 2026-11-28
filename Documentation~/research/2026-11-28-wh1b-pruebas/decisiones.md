# WH-1b · Decisiones del plan de ritmo armónico (2026-11-28)

Claudio aprobó D1–D7 tal cual («OK con todas tus decisiones», 2026-11-28, 00:xx). Es planificación, no autoridad: al implementarse, manda el SSoT del backing (y el del bajo).

**Orden:** WH-1b va antes que V7 (Claudio pegó el arranque de WH-1b; se tomó como confirmación).

**Hallazgos del código que cambian el planteamiento (comprobados el 2026-11-27):**
- Hay dos sitios que emiten acordes (grid y procedural, §8.4). Los dos tienen que leer el plan.
- El bajo solo anticipa en el modo `Phrases` (`BassPhrasePlanner`): un bombo sincopado justo antes de un cambio toca el acorde siguiente.
- Orden de composición: batería → acordes → bajo (MGP-ALWTTT-BASS-ORDER-1, Rhythm en su propia pasada).

| D | Qué | Decidido |
| --- | --- | --- |
| **D1** | Dónde vive el plan | **B.** Función pura `HarmonicRhythmPlanner.Plan`, que llaman acordes y bajo. La carta de acordes publica sus ajustes en el contexto de la parte y el bajo los lee. En WH-1d la llamada pasa al orquestador (la batería compone antes); es la misma función y el resultado no cambia. |
| **D2** | El bajo | **A.** Lee el plan cuando está encendido. En las figuras normales, misma regla que los acordes. En `Phrases`, sus anclas de cambio se mueven al punto del plan, y el bombo no vuelve a anticipar un cambio que el plan ya anticipó. Pocket, SelfPocket y Walk no lo leen todavía (aviso en el log; WH-1c/d). Apagado = el bajo de hoy. |
| **D3** | Superficie | **A.** Bloque `harmonicRhythm` en la carta de acordes (Sibi decide cuándo cambia la armonía) y `followHarmonicRhythm` en la de bajo (encendido por defecto). Sin pista de acordes no hay plan. Encaja con V8 (un dato de nivel resolverá las perillas). |
| **D4** | Qué reglas | **A.** Perillas sueltas, sin presets: `anticipation` (Off / Corchea / Semicorchea; todos los cambios menos el primero del render), `restrike` (& del 3; en otros compases, el & del penúltimo tiempo), `breath` (silencio antes del cambio: Off / Semicorchea / Corchea), `density` (0–1, qué parte de los cambios se adelanta; hash con la semilla). «1 + 3» no entra en el plan: es de la progresión. |
| **D5** | Convivencia con la articulación | **El golpe que se adelanta.** El acorde anterior se corta en el punto de empuje; el primer golpe del nuevo se adelanta y queda ligado sobre la barra. Si la figura no toca en el 1 (Offbeat, Bossa), se añade un golpe corto de empuje. Arpegio: solo se adelanta la primera nota. El re-ataque solo parte un golpe que siga sonando en ese punto (Block, el grave de BassUpperSplit y Bossa); las figuras rítmicas no se tocan. HoldThenTurn y AlternateBars: el empuje usa la figura del compás del acorde nuevo. V4: el plan se aplica al final, después de los acentos. El empuje usa el voicing del acorde nuevo (también el de `LinePlanner`). Los marcadores `chd:` se quedan en el tiempo nominal (V7 leerá el plan). No se anticipa si el cambio no cae en un tiempo o si el acorde anterior dura menos de un tiempo. El último acorde del render no se corta; desde la 2.ª vuelta, el primero también se adelanta. |
| **D6** | La frase, como dato | **A.** Por cambio: compás de la frase, compás de giro, número de frase y vuelta. Frase de N compases (la de HoldThenTurn) o 4. Nadie lo usa todavía (WH-1d/e); con tests. |
| **D7** | Claves de receta | **A.** `chords … push=off|8|16 restrike=on|off breath=off|16|8 pushdens=0..1`; `bass … hrfollow=on|off`. |

**Siguiente:** la página de oído A–Z (`index.html` en esta carpeta), y después el código.
