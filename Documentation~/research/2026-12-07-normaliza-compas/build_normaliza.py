# NORMALIZA-COMPAS-1 · hoja de oído para el Banco de cartas (Card Bench ▸ Test battery).
# Genera normaliza-compas.json. Reejecutable: python build_normaliza.py
#
# A = la carta de género tal cual (elige su paleta del compás; referencia).
# B = un patrón de OTRO compás forzado con `pattern=`: pasa por
#     RhythmTrackComposer.FitPatternToMeter (KeepBeats). Antes del 7-dic se estiraba.
import json, io

BAND = {
    "rock": "chords card=starter_wormus_minor expr=PowerChord inst=Distortion_Guitar\nbass card=conito_root_line",
    "drums": None,
}

def recipe(meter, drums, band, tag, seed=11, bpm=126):
    lines = ["clear", f"bench seed={seed} bpm={bpm} meter={meter}", f"drums {drums}"]
    if band:
        lines.append(band)
    lines.append(f"# normaliza · {tag}")
    return "\n".join(lines)

T = []
def test(group, title, case, listen, meter, card, pattern, band, bpm=126):
    n = len(T) + 1
    T.append({
        "n": n, "group": group, "title": title, "case": case, "listen": listen,
        "a": recipe(meter, f"card={card}", band, f"{title} · A · carta", bpm=bpm),
        "b": recipe(meter, f"card={card} pattern={pattern}", band, f"{title} · B · {pattern} ajustado", bpm=bpm),
    })

G1 = "Longer bar · the pattern starts again (N1)"
G2 = "Shorter bar · the pattern is cut (N2)"
G3 = "Another beat unit · real time (N3)"

test(G1, "Rock 4/4 on 5/4", "A the card (Rock54) · B FF_Rock8c fitted",
     "B es el patrón de 4/4 `FF_Rock8c` sobre una parte en 5/4. Hoy por la mañana lo oíste estirado (golpes entre pulsos). "
     "Ahora debe sonar **en el pulso**: bombo y caja en sus tiempos de siempre y, en el **tiempo 5, otra vez el bombo del 1**. "
     "Metrónomo encendido. ✓ = B cae en el pulso y se aguanta como 5/4. ~ = en pulso, pero el 5 repetido molesta. ✗ = B sigue fuera de pulso.",
     "5/4", "c2_rock_routine", "FF_Rock8c", BAND["rock"])
test(G1, "Rock 4/4 on 5/4 · drums alone", "A the card · B FF_Rock8c fitted",
     "Lo mismo que la 1, **solo batería**, para oír el tiempo 5 sin distracciones. ✓ = cinco tiempos claros en B.",
     "5/4", "c2_rock_routine", "FF_Rock8c", None)
test(G1, "Funk 4/4 on 5/4 · drums alone", "A the card (Funk54) · B SP_Funk8c fitted",
     "Un patrón con semicorcheas y síncopas. ✓ = en B las síncopas conservan su sitio y nada cae entre pulsos.",
     "5/4", "c2_funk_pocket", "SP_Funk8c", None, bpm=100)
test(G1, "Swing 4/4 on 5/4 · drums alone", "A the card (Jazz54) · B SP_Jazz8c fitted",
     "Rejilla de tresillos. ✓ = el swing de B sigue siendo swing (no se vuelve recto ni se deforma).",
     "5/4", "c2_swing_routine", "SP_Jazz8c", None, bpm=132)
test(G2, "Rock 4/4 on 3/4 · drums alone", "A the card (Rock34) · B FF_Rock8c fitted",
     "B toca **los tres primeros tiempos** del patrón de 4/4 y vuelve a empezar: la caja del 4 desaparece. "
     "✓ = B cae en el pulso y se oye un 3/4 (aunque más pobre que A). ✗ = fuera de pulso.",
     "3/4", "c2_rock_routine", "FF_Rock8c", None)
test(G3, "Rock 4/4 on 6/8 · drums alone", "A the card (Rock68) · B FF_Rock8c fitted",
     "En 6/8 una negra dura dos corcheas: B toca **las tres primeras negras** del patrón (bombo en la corchea 1, caja en la 3, bombo en la 5). "
     "Va a sonar a **3/4 dentro del 6/8** (una hemiola), a la velocidad de siempre, no acelerado. "
     "✓ = en pulso y sin acelerarse. ~ = en pulso, pero choca con el 3+3. ✗ = fuera de pulso o acelerado.",
     "6/8", "c2_rock_routine", "FF_Rock8c", None)
test(G3, "Rock 6/8 on 4/4 · drums alone", "A the card (Rock44) · B CS_RockBallad68 fitted",
     "Al revés: un patrón de 6/8 sobre 4/4. Sus seis corcheas ocupan los tres primeros tiempos y el **cuarto tiempo vuelve a empezar** el patrón. "
     "✓ = en pulso. ~ = en pulso pero raro. ✗ = fuera de pulso.",
     "4/4", "c2_rock_routine", "CS_RockBallad68", None)

doc = {
    "id": "NORMALIZA-COMPAS-1",
    "title": "NORMALIZA-COMPAS-1 · a pattern from another meter keeps its beats",
    "setup": [],
    "before": [
        "Unity recompilado sin errores con el paquete del 7-dic (NORMALIZA-COMPAS-1).",
        "**Metrónomo encendido**: la pregunta de toda la hoja es si los golpes de B caen sobre el pulso.",
        "A es siempre la carta de género tal cual (elige sola su paleta del compás): es la referencia, no lo que se juzga.",
        "B fuerza con `pattern=` un patrón de otro compás. El «antes» de B es lo que oíste en la columna B de las pruebas 1–5 de `compases.json` (el 4 contra 5 estirado).",
        "En cada columna, la línea «meter: … (forced)» confirma el compás.",
        "Si el log saca «⚠ not understood» o «⚠ pattern … not found», anótalo en esa prueba.",
    ],
    "tests": T,
}
with io.open("normaliza-compas.json", "w", encoding="utf-8", newline="\n") as f:
    json.dump(doc, f, ensure_ascii=False, indent=1)
print(len(T), "pruebas")
