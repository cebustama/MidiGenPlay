# CONEXION-1 (rebanada 4) · batería corta para el Card Bench (juego-r4.json). 8 pruebas.
# Cada prueba aísla UNA cosa de la rebanada 4 con las claves nuevas de `bench`, que editan la
# fila del nivel solo en ese render (MGP-BAND-CONNECTION-4, Orquestación §5.7):
#   uni=row|off|last|all   unidir=row|chords|bass|both   turnfill=row|card|close   slow=row|off|<bpm>
#   1–4 unísono (R4-1) · 5–6 el fill que sabe del turno (R4-2) · 7 el eco con estilo (R4-3,
#   la escalera 6 repetida) · 8 tempo lento (R4-4).
# Las recetas A y B van completas: empiezan con `clear` y montan la columna entera.
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas». Uso: python build_juego.py
import json, pathlib

T = []
def t(group, title, case, listen, a, b):
    n = len(T) + 1
    def rec(lines, side, note):
        return "\n".join(["clear"] + lines + [f"# R4 prueba {n} · {side} · {note}"])
    T.append({"n": n, "group": group, "title": title, "case": case, "listen": listen,
              "a": rec(a[0], "A", a[1]), "b": rec(b[0], "B", b[1])})

def band(prog, pat, bpm, bench, chords, bass, drums="fills=4", melody=None):
    lines = [f"bench seed=7 bpm={bpm} progression={prog} pattern={pat} {bench}",
             f"chords {chords}", f"bass {bass}", f"drums {drums}"]
    if melody: lines.append(f"melody {melody}")
    return lines

# ---- bandas (estilo de las cartas; lo mismo en A y en B)
FUNK = dict(prog="Prog_Min_BluesSoul_i7iv7", pat="SP_Funk8c", bpm=100,
            chords="expr=Offbeat push=off lead=off", bass="expr=Block tone=RepeatedNote")
ROCK = dict(prog="Prog_Modal_Mixo_SweetHome", pat="FF_Rock8c", bpm=116,
            chords="expr=Block push=8 lead=off", bass="expr=Block tone=RepeatedNote")
DISCO = dict(prog="Prog_Maj_Ragtime_SECDOM", pat="FF_DiscoPulse", bpm=118,
             chords="expr=Block push=off lead=off", bass="expr=Block tone=RepeatedNote")

G1 = "R4-1 · The unison as a gesture"
OLD3 = "conn=3 uni=off unidir=row turnfill=card slow=row"
def uni(b, bench): return band(b["prog"], b["pat"], b["bpm"], bench, b["chords"], b["bass"])

t(G1, "Funk · the last bar of the phrase, together", "A, D",
  "A: el nivel 3 de ayer (cada uno sus golpes). B: el nivel 3 nuevo: **en los compases 4 y 8 el bajo deja sus golpes de bombo y golpea donde golpean los acordes**. ¿Se oye como un remate hecho a propósito, y no como «lo que hace el motor»? Si A y B suenan igual, dímelo.",
  (uni(FUNK, OLD3), "nivel 3 sin unísono"),
  (uni(FUNK, "conn=3 uni=last unidir=chords turnfill=card slow=row"), "unísono en el último compás, el bajo copia"))
t(G1, "Rock · the last bar of the phrase, together", "D",
  "Lo mismo sobre el rock (tu ✓ del caso D, pero solo en los compases 4 y 8). **¿Basta un compás de cada cuatro para que se note el gesto?**",
  (uni(ROCK, OLD3), "nivel 3 sin unísono"),
  (uni(ROCK, "conn=3 uni=last unidir=chords turnfill=card slow=row"), "unísono en el último compás, el bajo copia"))
t(G1, "Disco · the last bar, everybody on every hit", "F",
  "Tu caso F («perfecto para disco»). B: en los compases 4 y 8 **los acordes golpean con el bombo y con la caja, y el bajo con ellos** (`unidir=both`). ¿Sigue siendo el remate de disco que oíste en la página?",
  (uni(DISCO, OLD3), "nivel 3 sin unísono"),
  (uni(DISCO, "conn=3 uni=last unidir=both turnfill=card slow=row"), "unísono en el último compás, los golpes de los dos"))
t(G1, "Funk · who leads: chords (A) or bass (B)", "A vs B",
  "Las dos llevan unísono en el último compás. A: **manda la caja** (los golpes de los acordes). B: **manda el bombo** (los acordes golpean donde golpearía el bajo; tu caso B, «increíble»). ¿Cuál quieres para el funk? Es el dato de estilo que guardaremos.",
  (uni(FUNK, "conn=3 uni=last unidir=chords turnfill=card slow=row"), "manda el acorde (caja)"),
  (uni(FUNK, "conn=3 uni=last unidir=bass turnfill=card slow=row"), "manda el bajo (bombo)"))

G2 = "R4-2 · The fill that knows about the turn"
LIS = ("listen=on lis.breatheInFills=0 lis.breatheChance=1 lis.landAfterFill=0 lis.magnet=0 lis.holdOnCrash=0 "
       "lis.anticipateKick=Off lis.dodgeSnare=0 lis.pushWithBand=Off lis.pushAttack=0 lis.pushBreath=0 "
       "lis.bandHits=Ignore lis.shortUnison=1 lis.turnsWithBass=1")
ROCK_ANS = ROCK["bass"] + " ans.mode=On ans.phrase=Arch ans.length=BothBars ans.octave=Same ans.fills=Play ans.velocity=120"
def rock_turn(bench): return band(ROCK["prog"], ROCK["pat"], ROCK["bpm"], bench, ROCK["chords"], ROCK_ANS,
                                  melody=f"card=zig_blues who=Ziggy {LIS}")
t(G2, "Rock · the fill plays the bass's rhythm", "J",
  "Nivel 2 en las dos: la voz calla en los compases 3–4 y el bajo contesta con el arco. A: el fill de siempre, **encima** de la respuesta. B: **la caja golpea donde el bajo pone sus notas**, en crescendo, y caen juntos en el 1. ¿Suena a que «se escuchan de verdad»?",
  (rock_turn("conn=2 uni=row unidir=row turnfill=card slow=off"), "fill encima de la respuesta"),
  (rock_turn("conn=2 uni=row unidir=row turnfill=close slow=off"), "el fill cierra con el bajo"))
FUNK_ANS = FUNK["bass"] + " pstyle=Funk ptech=Slap ans.mode=On ans.phrase=Phrases ans.length=BothBars ans.octave=Same ans.fills=Play ans.velocity=127"
GRITO = ("card=zig_grito who=Ziggy listen=on lis.breatheInFills=0 lis.breatheChance=1 lis.landAfterFill=0 lis.magnet=1 "
         "lis.holdOnCrash=0 lis.anticipateKick=Off lis.dodgeSnare=1 lis.pushWithBand=Off lis.pushAttack=0 lis.pushBreath=0 "
         "lis.bandHits=Double lis.shortUnison=1 lis.turnsWithBass=0")
def funk_grito(bench): return band("Prog_Modal_Dorico_Vamp", FUNK["pat"], 100, bench, FUNK["chords"], FUNK_ANS, melody=GRITO)
t(G2, "Funk · with echo: the fill closes with what the voice sang", "M",
  "Nivel 3 en las dos: el bajo hace eco del Grito. A: fill de siempre. B: **la batería termina tocando el ritmo de la voz**: los tres dicen la misma frase (tu «excelente, más de esto»). Sin unísono en las dos, para oír solo el fill.",
  (funk_grito("conn=3 uni=off unidir=row turnfill=card slow=row"), "fill encima del eco"),
  (funk_grito("conn=3 uni=off unidir=row turnfill=close slow=row"), "el fill cierra con el eco"))

G3 = "R4-3 · The echo keeps the card's style"
t(G3, "Funk · Grito · the ladder's test 6 again (2 → 3)", "escalera 6",
  "La prueba que fue ✗ el 2-dic. A (2): frases de funk en slap, igual que entonces. B (3): el eco **ahora va en slap y dibuja su arco** sobre el ritmo de la voz, en vez de quedarse plano. **¿Ahora sube respecto a A, o sigue bajando?** Sin unísono ni fill nuevo, para oír solo el eco.",
  (funk_grito("conn=2 uni=row unidir=row turnfill=card slow=off"), "nivel 2: frases en slap"),
  (funk_grito("conn=3 uni=off unidir=row turnfill=card slow=row"), "nivel 3: eco con el estilo de la carta"))

G4 = "R4-4 · Slow tempo"
BALADA_M = ("card=zig_balada who=Ziggy listen=on lis.breatheInFills=0 lis.breatheChance=1 lis.landAfterFill=1 lis.magnet=0 "
            "lis.holdOnCrash=1 lis.anticipateKick=Off lis.dodgeSnare=0 lis.pushWithBand=PushLeadBreath lis.pushAttack=12 "
            "lis.pushBreath=1 lis.bandHits=Ignore lis.shortUnison=1 lis.turnsWithBass=0")
def balada(bench): return band("Prog_Maj_Cincuentas_8c", "FF_HalfTimeHeavy", 84, bench,
    "expr=Block lines=on push=8 lead=b",
    "expr=Block tone=ChordToneWalk ans.mode=Off ans.phrase=Arch ans.length=BothBars ans.octave=Same ans.fills=Rest ans.velocity=120",
    melody=BALADA_M)
t(G4, "Balada · 84 BPM · the answer does not rest in the fill", "U, X",
  "Nivel 2 en las dos; la carta del bajo dice «callar en el fill». A: calla (1,4 s de silencio). B: la regla nueva: **por debajo de 90 BPM la respuesta sigue por debajo del fill**. Es tu nota de la escalera 9. ¿Mejor B?",
  (balada("conn=2 uni=row unidir=row turnfill=card slow=off"), "calla en el fill"),
  (balada("conn=2 uni=row unidir=row turnfill=card slow=row"), "sigue tocando (regla de los 90 BPM)"))

out = {
    "id": "CONEXION-R4",
    "title": "Connection levels · slice 4: unison, the fill in the turn, the echo's style, slow tempo",
    "before": [
        "Unity con foco, el paquete recompilado y la **suite en verde** (tests nuevos al final de `BandConnectionTableTests`; cambian tres tests de paridad del nivel 3).",
        "«B uses A's seed» encendido. Las claves nuevas (`uni`, `unidir`, `turnfill`, `slow`) van en la línea `bench` y solo valen con `conn=0..3`.",
        "Cada render dice en su lista «connection row (recipe): …» y en la consola `[CONEXION-R4] Bench A: …`: comprueba que A y B difieren en lo que dice la prueba.",
        "Si en una prueba A y B suenan **idénticas** (mismo hash de pista), anótalo: es un caso que la receta no llega a tocar, no un gusto.",
    ],
    "tests": T,
}
p = pathlib.Path(__file__).with_name("juego-r4.json")
p.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(T)} pruebas -> {p.name}")
