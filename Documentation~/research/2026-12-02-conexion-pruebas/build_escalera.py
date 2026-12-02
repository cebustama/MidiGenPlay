# CONEXION-1 · batería «la escalera» para el Card Bench (juego-escalera.json).
# Tres bandas suben la escalera entera (0→1, 1→2, 2→3) y tres más saltan de 0 a 3.
# En cada prueba A y B llevan LAS MISMAS cartas y ajustes: solo cambia «bench conn=N».
# Todas las claves lis.* y ans.* van escritas, para que nada de la carta se cuele: lo que la voz
# hace al escuchar (nivel 1+) y la frase con que el bajo contesta (nivel 2) son las de la receta.
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas».
# Uso: python build_escalera.py
import json, pathlib

LIS_OFF = {
    "breatheInFills": "0", "breatheChance": "1", "landAfterFill": "0", "magnet": "0", "holdOnCrash": "0",
    "anticipateKick": "Off", "dodgeSnare": "0", "pushWithBand": "Off", "pushAttack": "0", "pushBreath": "0",
    "bandHits": "Ignore", "shortUnison": "1", "turnsWithBass": "0",
}
ANS_DEF = {"mode": "On", "phrase": "Arch", "length": "BothBars", "octave": "Same", "fills": "Play", "velocity": "120"}

def kv(prefix, base, tokens):
    d = dict(base)
    d.update(dict(x.split("=") for x in tokens.split()))
    return " ".join(f"{prefix}.{k}={v}" for k, v in d.items())

LEVEL = {0: "independientes", 1: "se escuchan", 2: "conversación", 3: "eco"}

class Band:
    def __init__(self, name, card, prog, pat, bpm, chords, bass, drums, lis, ans):
        self.name, self.card, self.prog, self.pat, self.bpm = name, card, prog, pat, bpm
        self.chords, self.bass, self.drums, self.lis, self.ans = chords, bass, drums, lis, ans

    def recipe(self, n, side, conn):
        return "\n".join([
            "clear",
            f"bench seed=7 bpm={self.bpm} progression={self.prog} pattern={self.pat} conn={conn}",
            f"chords {self.chords}",
            f"bass {self.bass} {kv('ans', ANS_DEF, self.ans)}",
            f"drums {self.drums}",
            f"melody card={self.card} who=Ziggy listen=on {kv('lis', LIS_OFF, self.lis)}",
            f"# Escalera prueba {n} · {side} · nivel {conn} ({LEVEL[conn]})",
        ])

T = []
def t(group, band, a, b, title, listen):
    n = len(T) + 1
    T.append({
        "n": n, "group": group, "title": f"{band.name} · {title}", "case": f"{a} → {b}", "listen": listen,
        "a": band.recipe(n, "A", a), "b": band.recipe(n, "B", b),
    })

# ── Tres bandas que suben la escalera entera ─────────────────────────────────────────────────────
# 1 · Blues: I7–IV7–V7, rock. Los acordes empujan una corchea y dan golpes cortos; fill cada 4.
BLUES = Band("Blues", "zig_blues", "Prog_Maj_Blues8c", "FF_Rock8c", 110,
    chords="expr=Block push=8 lead=off mode=AttacksAndGaps stab=0.5",
    bass="expr=Block tone=RepeatedNote mode=Off hrfollow=on",
    drums="kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off fills=4",
    lis="breatheInFills=1 breatheChance=0.5 pushWithBand=Push pushAttack=12 bandHits=Avoid",
    ans="phrase=Walk fills=Rest")
# 2 · Funk: vamp dórico. Acordes a contratiempo con golpes en los acentos; bajo con frases de funk en slap.
FUNK = Band("Funk", "zig_grito", "Prog_Modal_Dorico_Vamp", "SP_Funk8c", 100,
    chords="expr=Offbeat push=off lead=off mode=AttacksAndGaps stab=0.5",
    bass="expr=Block tone=RepeatedNote mode=Off hrfollow=on pstyle=Funk ptech=Slap",
    drums="kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off fills=4",
    lis="magnet=1 dodgeSnare=1 bandHits=Double shortUnison=1",
    ans="phrase=Phrases velocity=127")
# 3 · Balada: I–vi–IV–V a medio tiempo. Acordes con líneas y preparación; la batería marca el empuje con crash.
BALADA = Band("Balada", "zig_balada", "Prog_Maj_Cincuentas_8c", "FF_HalfTimeHeavy", 84,
    chords="expr=Block lines=on push=8 lead=b mode=Off",
    bass="expr=Block tone=ChordToneWalk mode=Off hrfollow=on",
    drums="kick=move crash=phrase hat=keep snare=off openhat=off setup=on leadin=on fills=4",
    lis="landAfterFill=1 holdOnCrash=1 pushWithBand=PushLeadBreath pushAttack=12 pushBreath=1",
    ans="phrase=Arch length=FirstBar octave=Up")

G1 = "Blues · up the ladder"
t(G1, BLUES, 0, 1, "they start to listen",
  "A (0): cada uno a lo suyo. B (1): **la voz respira en la mitad de los fills, empuja con los acordes y les deja hueco** a sus golpes. Canta los cuatro compases en las dos.")
t(G1, BLUES, 1, 2, "question and answer",
  "A (1): la voz escucha pero no para. B (2): **calla en 3–4 y el bajo contesta en walking**, y deja el fill a la batería.")
t(G1, BLUES, 2, 3, "the bass echoes the voice",
  "A (2): el bajo contesta con su walking. B (3): **contesta con el ritmo que la voz acaba de cantar**. ¿Se oye que este peldaño es más que el anterior?")

G2 = "Funk · up the ladder"
t(G2, FUNK, 0, 1, "they start to listen",
  "A (0): independientes. B (1): **la voz se imanta a los acentos, esquiva la caja y dobla los golpes de los acordes** con notas cortas.")
t(G2, FUNK, 1, 2, "question and answer",
  "A (1): voz ocupada los cuatro compases. B (2): **calla en 3–4 y el bajo contesta con frases de funk en slap**, a tope de volumen.")
t(G2, FUNK, 2, 3, "the bass echoes the voice",
  "A (2): frases de funk propias. B (3): **eco del ritmo de una voz ocupada** (pierde el slap: el eco usa notas del acorde). ¿Sube o baja respecto a A?")

G3 = "Ballad · up the ladder"
t(G3, BALADA, 0, 1, "they start to listen",
  "A (0): independientes. B (1): **la voz aterriza después del fill, aguanta la nota en el crash y empuja con la banda**. Es lento: fíjate en dónde caen las notas, no en el volumen (el ataque de la voz aún no se oye).")
t(G3, BALADA, 1, 2, "question and answer",
  "A (1): la voz canta todo. B (2): **calla en 3–4 y el bajo contesta solo en el compás 3, una octava arriba**; el 4 queda con aire.")
t(G3, BALADA, 2, 3, "the bass echoes the voice",
  "A (2): el arco agudo de un compás. B (3): **eco**, también una octava arriba y de un compás. ¿Funciona el eco en lento?")

# ── Tres bandas más, de un extremo al otro ───────────────────────────────────────────────────────
G4 = "Other bands · both ends (0 vs 3)"
RISEUP = Band("RiseUp · disco · secondary dominants", "starter_rise_up", "Prog_Maj_Ragtime_SECDOM", "FF_DiscoPulse", 118,
    chords="expr=PerBeat push=off lead=off mode=Reinforce",
    bass="expr=ArpeggioUp tone=RepeatedNote mode=Off hrfollow=on",
    drums="kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off fills=4",
    lis="breatheInFills=1 landAfterFill=1 anticipateKick=All",
    ans="phrase=Arch octave=SecondBarUp fills=Pedal")
SHOWTIME = Band("Showtime · latin son · Andalusian", "starter_showtime", "Prog_Min_Andaluza", "FF_LatinSon32_8c", 104,
    chords="expr=Block push=16 lead=off mode=Off",
    bass="expr=Block tone=ChordToneWalk mode=Off hrfollow=on",
    drums="kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off fills=4",
    lis="breatheInFills=1 anticipateKick=Half pushWithBand=Push pushAttack=12",
    ans="phrase=Walk fills=Rest")
HIPHOP = Band("Grito · hip-hop · Phrygian", "zig_grito", "Prog_Modal_Frigio_Descenso", "SP_HipHop8c", 92,
    chords="expr=Block push=swing lead=off mode=AttacksAndGaps stab=0.5",
    bass="expr=Block tone=RepeatedNote mode=Off hrfollow=on pstyle=Funk",
    drums="kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off fills=4",
    lis="magnet=1 breatheInFills=1 bandHits=DoubleTurn pushWithBand=Push pushAttack=12",
    ans="phrase=Phrases fills=Rest")
t(G4, RISEUP, 0, 3, "the whole range",
  "El bajo ya se mueve (arpegio en corcheas). A (0): independientes. B (3): la voz **respira y aterriza con el fill, anticipa el bombo**, calla en 3–4 y el bajo **le hace eco, el compás 4 una octava arriba, con nota fija bajo el fill**.")
t(G4, SHOWTIME, 0, 3, "the whole range",
  "Acordes que empujan una semicorchea sobre el son. A (0): independientes. B (3): la voz **anticipa la mitad de los bombos, empuja con la banda y respira en el fill**; el bajo le hace eco y calla en el fill.")
t(G4, HIPHOP, 0, 3, "the whole range",
  "Empuje con swing y golpes de acordes. A (0): independientes. B (3): la voz **se imanta, dobla los golpes de la banda y empuja**; el bajo le hace eco. ¿Suena a la misma banda con más relación, o a enredo?")

out = {
    "id": "CONEXION-ESCALERA",
    "title": "Connection levels · the ladder (three bands step by step, three more end to end)",
    "before": [
        "Unity con foco, MidiGenPlay y el Banco compilados (MGP-BAND-CONNECTION-1). No hace falta ningún script de preparación: todo el material ya existe.",
        "En cada prueba A y B llevan **las mismas cartas y ajustes**; solo cambia el nivel (`bench conn=`). 0 = independientes, 1 = la voz escucha, 2 = pregunta y respuesta con frases propias, 3 = eco.",
        "Pruebas 1–9: tres bandas suben la escalera peldaño a peldaño (la B de una prueba es la A de la siguiente). Pruebas 10–12: otras tres bandas, de 0 a 3.",
        "El nivel solo gobierna a la voz y al bajo que le contesta. Lo que acordes y bajo oyen de la batería (golpes, empujes) **suena igual en A y en B**, también en el nivel 0.",
        "Escucha con **▶ with voice**. En la consola, `[CardBench] A: connection=…` dice el nivel de cada render.",
    ],
    "tests": T,
}
p = pathlib.Path(__file__).with_name("juego-escalera.json")
p.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(T)} pruebas -> {p.name}")
