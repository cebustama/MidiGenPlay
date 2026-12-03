# CONEXION-1 (rebanada 3) · batería corta para el Card Bench (juego-r3.json).
# Ahora el nivel resuelve SOLO los ajustes de escucha de bajo, acordes y batería
# (BandConnectionTable, Orquestación §5.7). Las recetas solo llevan el ESTILO de cada carta
# (figura, empuje de los acordes) y `bench conn=`: ninguna clave de escucha a mano.
#   1–6: la escalera entera en Funk (acentos) y Rock (empuje); comparar con CONEXION-BANDA 1–6.
#   7–8: R3, el nivel 1 exacto. A = el de la tabla (`conn=1`); B y C montados a mano con `conn=cards`.
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas». Uso: python build_r3.py
import json, pathlib

NAMES = {0: "independientes", 1: "se escuchan", 2: "conversan", 3: "como uno"}

class Band:
    def __init__(self, name, prog, pat, bpm, chords, bass):
        self.name, self.prog, self.pat, self.bpm, self.chords, self.bass = name, prog, pat, bpm, chords, bass

    def recipe(self, n, side, conn, chords_extra="", bass_extra="", drums_extra="", note=""):
        lines = [
            "clear",
            f"bench seed=7 bpm={self.bpm} progression={self.prog} pattern={self.pat} conn={conn}",
            f"chords {self.chords} {chords_extra}".rstrip(),
            f"bass {self.bass} {bass_extra}".rstrip(),
            f"drums fills=4 {drums_extra}".rstrip(),
            f"# R3 prueba {n} · {side} · {note or ('nivel ' + str(conn) + ' (' + NAMES.get(conn, '') + ')')}",
        ]
        return "\n".join(lines)

FUNK = Band("Funk", "Prog_Min_BluesSoul_i7iv7", "SP_Funk8c", 100,
            chords="expr=Offbeat push=off lead=off", bass="expr=ArpeggioUp tone=RepeatedNote")
ROCK = Band("Rock", "Prog_Modal_Mixo_SweetHome", "FF_Rock8c", 116,
            chords="expr=Block push=8 lead=off", bass="expr=Block tone=RepeatedNote")

T = []
def t(group, band, title, listen, a, b):
    n = len(T) + 1
    T.append({"n": n, "group": group, "title": f"{band.name} · {title}", "case": f"{a['label']} → {b['label']}",
              "listen": listen, "a": band.recipe(n, "A", **a["r"]), "b": band.recipe(n, "B", **b["r"])})

def lv(n): return {"label": str(n), "r": {"conn": n}}

G1 = "The ladder by itself · Funk (accents)"
t(G1, FUNK, "they start to listen (0 → 1)",
  "Solo cambia `conn`. B (1): **pocos golpes nuevos**, uno por compás como mucho: el bajo con el bombo, los acordes con la caja. En CONEXION-BANDA 1 «reforzar» no se oía (✗): ¿ahora sí es un peldaño?",
  lv(0), lv(1))
t(G1, FUNK, "they share the hits (1 → 2)",
  "B (2): **más golpes repartidos** (hasta 2 por compás los acordes, 4 el bajo), sin pisarse. Debería sonar como CONEXION-BANDA 2 (✓).",
  lv(1), lv(2))
t(G1, FUNK, "as one (2 → 3)",
  "B (3): además **entran y cierran juntos el fill**, el bajo oye los toms, los acordes los platos y dan el acorde entero en el acento. En CONEXION-BANDA 3 no se notaba (~); la rebanada 4 lo completará.",
  lv(2), lv(3))

G2 = "The ladder by itself · Rock (the push)"
t(G2, ROCK, "they follow the push (0 → 1)",
  "Los acordes se adelantan una corchea en las dos (estilo). A (0): **el bajo se queda en el tiempo** y la batería no marca. B (1): el bajo empuja con ellos, la batería añade un bombo, y pocos golpes nuevos. Comparar con CONEXION-BANDA 4.",
  lv(0), lv(1))
t(G2, ROCK, "the drums announce it (1 → 2)",
  "B (2): **crash en cambios alternos** y preparación de la entrada; golpes repartidos. Comparar con CONEXION-BANDA 5.",
  lv(1), lv(2))
t(G2, ROCK, "as one (2 → 3)",
  "B (3): **crash en cada cambio, caja de preparación, hi-hat abierto antes**; todos entran y cierran el fill. Comparar con CONEXION-BANDA 6 («la batería suena protagonista, pero es la idea»).",
  lv(2), lv(3))

G3 = "R3 · the exact level 1 (Funk)"
DRUMS1 = "kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off"
B = {"label": "B", "r": {"conn": "cards", "note": "candidato B: umbral alto 0.9, tope 2",
     "chords_extra": "mode=AttacksAndGaps stab=0.5 lanes=Snare avoid=1 max=2 thr=0.9",
     "bass_extra": "mode=Attacks lanes=Kick avoid=1 max=2 thr=0.9 hrfollow=on", "drums_extra": DRUMS1}}
C = {"label": "C", "r": {"conn": "cards", "note": "candidato C: solo en los platos, tope 1",
     "chords_extra": "mode=AttacksAndGaps stab=0.5 lanes=Cymbals avoid=1 max=1",
     "bass_extra": "mode=Attacks lanes=Cymbals avoid=1 max=1 hrfollow=on", "drums_extra": DRUMS1}}
A = {"label": "A", "r": {"conn": 1, "note": "candidato A (la tabla): tope 1 por compás, umbral normal"}}
t(G3, FUNK, "A (one per bar) vs B (only the heaviest accents)",
  "A: el nivel 1 de la tabla, un golpe nuevo por compás. B: hasta dos, pero solo donde el acento pesa mucho (umbral 0.9). **¿Cuál se oye más claramente como «empiezan a escucharse», sin llenar?**",
  A, B)
t(G3, FUNK, "A (one per bar) vs C (only on the cymbals)",
  "A: un golpe nuevo por compás con el bombo y la caja. C: solo donde hay plato (pocos golpes, grandes). Si el patrón casi no tiene platos, C apenas suena: eso también es respuesta. **¿Cuál prefieres para el nivel 1?**",
  A, C)

out = {
    "id": "CONEXION-R3",
    "title": "Connection levels · the level alone moves the whole band (slice 3)",
    "before": [
        "Unity con foco, el paquete recompilado y la **suite en verde** (tests nuevos: `BandConnectionTableTests`).",
        "Ninguna receta lleva claves de escucha: solo el estilo de la carta y `bench conn=`. El nivel resuelve bajo, acordes y batería solo.",
        "Pruebas 1–6: la escalera; la nota más útil es **qué peldaño no se distingue del anterior**. Compara con lo que anotaste en CONEXION-BANDA.",
        "Pruebas 7–8: el nivel 1 exacto (R3). Si gana B o C, se cambia una línea de `BandConnectionTable.Default`.",
    ],
    "tests": T,
}
p = pathlib.Path(__file__).with_name("juego-r3.json")
p.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(T)} pruebas -> {p.name}")
