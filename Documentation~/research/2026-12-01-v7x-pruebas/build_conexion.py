# MGP-BAND-CONNECTION-1 · batería corta para el Card Bench (juego-conexion.json): los cuatro niveles de
# conexión sobre las mismas cartas. A y B solo se diferencian en «bench conn=N».
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas». Uso: python build_conexion.py
import json, pathlib

DRUMS = "kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off fills=4"
BASS = "expr=Block tone=RepeatedNote mode=Off hrfollow=on"

def recipe(n, side, conn, card, pat, prog, bpm, bass):
    return "\n".join([
        "clear",
        f"bench seed=7 bpm={bpm} progression={prog} pattern={pat} conn={conn}",
        "chords expr=Block push=off lead=off mode=Off",
        f"bass {bass}",
        f"drums {DRUMS}",
        f"melody card={card} who=Ziggy",
        f"# Conexión prueba {n} · {side} · nivel {conn}",
    ])

T = []
def t(title, listen, card, a, b, pat="FF_Rock8c", prog="WH1a_06", bpm=110, bass=BASS):
    n = len(T) + 1
    T.append({
        "n": n, "group": "Connection levels", "title": title, "case": f"{a} → {b}", "listen": listen,
        "a": recipe(n, "A", a, card, pat, prog, bpm, bass),
        "b": recipe(n, "B", b, card, pat, prog, bpm, bass),
    })

t("RiseUp · independent vs listening",
  "A (nivel 0): cada uno a lo suyo. B (nivel 1): **la voz escucha a la batería** (respira en el fill, aterriza después). ¿Se nota que B está más unida?",
  "starter_rise_up", 0, 1, pat="FF_DiscoPulse", bpm=118)
t("Blues · listening vs conversation",
  "A (nivel 1): la voz escucha pero canta los cuatro compases. B (nivel 2): **la voz calla en 3–4 y el bajo contesta** con su propia frase.",
  "zig_blues", 1, 2)
t("Blues · own phrases vs echo",
  "A (nivel 2): el bajo contesta con su frase. B (nivel 3): **el bajo contesta con el ritmo que cantó la voz**. ¿Se oye el salto de nivel?",
  "zig_blues", 2, 3)
t("Grito · funk · the whole range",
  "Los dos extremos sobre las mismas cartas. A (nivel 0): independientes. B (nivel 3): eco. ¿Suena a la misma banda con más relación?",
  "zig_grito", 0, 3, pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100, bass=BASS + " pstyle=Funk")

out = {
    "id": "V7X-CONEXION",
    "title": "Connection levels · the same cards, four ways of playing together",
    "before": [
        "Unity con foco, MidiGenPlay y el Banco compilados (MGP-BAND-CONNECTION-1). La columna tiene un desplegable «Connection» y la receta `bench` acepta `conn=cards|0|1|2|3`.",
        "A y B llevan **las mismas cartas**; solo cambia el nivel. 0 = independientes, 1 = se escuchan, 2 = pregunta y respuesta con frases propias, 3 = eco.",
        "Escucha con **▶ with voice**. En la consola, `[CardBench] A: connection=…` dice el nivel de cada render.",
    ],
    "tests": T,
}
p = pathlib.Path(__file__).with_name("juego-conexion.json")
p.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(T)} pruebas -> {p.name}")
