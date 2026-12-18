# MGP-MEL-MODO-1 · batería del Banco de cartas (voz de Ziggy). python build_juego.py escribe juego.json y recetas-juego.md.
# Misma banda que MODO-RELATIVO-3. Necesita sus progresiones de un acorde (menú ALWTTT/Sesiones/MODO-RELATIVO-3).
import json, pathlib
d = pathlib.Path(__file__).parent
STAIR = "fig.figure=Staircase fig.up=1 fig.down=0 fig.direction=Arch fig.range=1.5 fig.chordOnStrong=0 fig.density=0.6"
ZIG = "fig.figure=ZigZag fig.up=2 fig.down=1 fig.density=0.55 fig.syncopation=0.15"
# los ajustes de la carta Swing de Ziggy (MelodyCardConfig_Swing), escritos enteros para fijar la semilla
SWING = "fig.figure=ZigZag fig.up=2 fig.down=1 fig.range=1.5 fig.density=0.55 fig.syncopation=0.5 fig.rests=0.25 fig.swing=1 fig.form=QuestionAnswer fig.motifBars=2"
ON = "fig.modeColor=1 fig.modeChance=1"
def rec(prog, fig, seed, extra, bpm=116):
    return "\n".join(["clear", f"bench seed=11 bpm={bpm} voice=VoiceProfile_Pop", "drums card=c2_swing_routine fills=4",
        "chords card=wormus_modal push=swing", "bass card=starter_finger_bass",
        f"melody card=starter_rise_up figbase=defaults figseed={seed} figvary=0 {fig}" + (f" {extra}" if extra else ""),
        f"bench progression={prog}"])   # al final: antes de «chords» crea TEST_Chords y la receta ya no pone wormus_modal
T = []
def t(group, title, case, listen, prog, fig, seed, a, b):
    T.append({"n": len(T) + 1, "group": group, "title": title, "case": case, "listen": listen, "a": rec(prog, fig, seed, a), "b": rec(prog, fig, seed, b)})
OFFON = "A: today · B: mode interval on"
t("The mode, told by the voice", "Phrygian", OFFON, "Solo el acorde de tónica, Ziggy en escalera. ¿Se oye el **♭2 pegado a la tónica** y el modo se reconoce sin el acorde ♭II?", "MR3_Frigio_Tonica", STAIR, 7, "", ON)
t("The mode, told by the voice", "Dorian", OFFON, "Igual, en dórico: la **6.ª mayor junto a la 5.ª**. ¿Deja de sonar a menor normal?", "MR3_Dorico_Tonica", STAIR, 7, "", ON)
t("The mode, told by the voice", "Lydian", OFFON, "Igual, en lidio: la **♯4 junto a la 5.ª**. ¿Flota, o suena a nota falsa?", "MR3_Lidio_Tonica", STAIR, 7, "", ON)
t("The mode, told by the voice", "Mixolydian", OFFON, "Igual, en mixolidio: la **♭7 junto a la tónica**.", "MR3_Mixolidio_Tonica", STAIR, 7, "", ON)
t("New, not heard yet", "Order of the pair · resolve or approach", "A: b2 then 1 · B: 1 then b2", "Nuevo. A: cae en el ♭2 y **resuelve** en la tónica. B: sale de la tónica y **se queda** en el ♭2. ¿Valen las dos? ✓ = las dos. ~ = solo una (di cuál). ✗ = ninguna.", "MR3_Frigio_Tonica", ZIG, 11, ON + " fig.modeHold=0 fig.modePair=Resolve", ON + " fig.modeHold=0 fig.modePair=Approach")
t("New, not heard yet", "The mode's note, short or sustained", "A: hold off · B: hold on", "Nuevo en la pareja: la ♯4 se **sostiene** antes de resolver. ¿Mejor sostenida?", "MR3_Lidio_Tonica", ZIG, 11, ON + " fig.modeHold=0 fig.modePair=Resolve", ON + " fig.modeHold=1 fig.modePair=Resolve")
t("In Ziggy's songs", "Swing card, question and answer", OFFON, "Los ajustes de la carta Swing de Ziggy, en dórico y con una sola armonía. El motivo se repite **con su intervalo**. ¿Sigue sonando a pregunta y respuesta?", "MR3_Dorico_Tonica", SWING, 71, "", ON)
t("In Ziggy's songs", "With the real dorian progression", "A: chance 0 · B: chance 1", "Con im7 – IV9 – im7 – iim7 – IV7, que ya cuenta el modo. En el juego saldrá una u otra según la semilla: ¿**valen las dos**?", "Prog_Modal_Dorico_Vamp", SWING, 71, "fig.modeColor=1 fig.modeChance=0", ON)
bat = {"id": "MEL-MODO-1", "title": "The melody tells the mode (MGP-MEL-MODO-1)",
       "setup": [{"label": "Create the one-chord vamps (only if a recipe says «not found»)", "menu": "ALWTTT/Sesiones/MODO-RELATIVO-3/1. Crear progresiones de prueba"}],
       "before": ["Unity con el paquete recompilado y la suite en verde (tests nuevos: MelodyModeColorTests).", "«B uses A's seed» encendido."], "tests": T}
(d / "juego.json").write_text(json.dumps(bat, ensure_ascii=False, indent=1), encoding="utf-8", newline="\n")
md = ["# Recetas MEL-MODO-1", "", "Banco de cartas ▸ Test battery ▸ `juego.json` (esta carpeta). O pegar a mano:", ""]
for x in T: md += [f"## {x['n']} · {x['title']}", "", x["listen"], "", "Columna A", "", "```", x["a"], "```", "", "Columna B", "", "```", x["b"], "```", ""]
(d / "recetas-juego.md").write_text("\n".join(md), encoding="utf-8", newline="\n"); print(len(T), "pruebas")
