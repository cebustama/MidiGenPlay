# CONEXION-1 (rebanada 2) · batería «toda la banda» para el Card Bench (juego-banda.json).
# La misma escalera 0–3, ahora para bajo, acordes y batería, montada A MANO con ajustes que ya existen
# (Accent Follow, ritmo armónico, marcas de la batería). Nada de motor nuevo: sirve para decidir de oído
# la tabla que el nivel resolverá después (rebanada 3).
#   D7 = A: lo que es estilo de la carta (la figura, que los acordes empujen) va IGUAL en A y en B;
#           solo cambia quién escucha a quién.
# Pruebas 1–9: tres secciones rítmicas sin voz suben la escalera. 10–12: la banda entera con Zig
# (ahí `bench conn=` mueve además a la voz y al bajo que le contesta).
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas». Uso: python build_banda.py
import json, pathlib

NAMES = {0: "independientes", 1: "se escuchan", 2: "conversan", 3: "como uno"}

# ── La tabla propuesta: qué ajustes pone cada peldaño en cada músico ─────────────────────────────
CHORDS = {
    0: "mode=Off",
    1: "mode=Reinforce",
    2: "mode=AttacksAndGaps stab=0.5 lanes=Snare avoid=1",
    3: "mode=AttacksAndGaps stab=0.5 lanes=Snare+Cymbals avoid=1 entry=1 close=1 fullChord=1 fullBoost=8",
}
BASS = {
    0: "mode=Off hrfollow=off",
    1: "mode=Reinforce hrfollow=on",
    2: "mode=Attacks lanes=Kick avoid=1 hrfollow=on",
    3: "mode=Attacks lanes=Kick+Toms avoid=1 entry=1 close=1 hrfollow=on",
}
DRUMS = {
    0: "kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off",
    1: "kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off",
    2: "kick=add crash=alt hat=keep snare=off openhat=off setup=off leadin=on",
    3: "kick=add crash=all hat=keep snare=off openhat=on setup=on leadin=on",
}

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

class Band:
    """chords / bass = el ESTILO (igual en todos los niveles); el nivel añade la escucha."""
    def __init__(self, name, prog, pat, bpm, chords, bass, voice=None, lis="", ans=""):
        self.name, self.prog, self.pat, self.bpm = name, prog, pat, bpm
        self.chords, self.bass, self.voice, self.lis, self.ans = chords, bass, voice, lis, ans

    def recipe(self, n, side, lv):
        conn = f" conn={lv}" if self.voice else ""
        lines = [
            "clear",
            f"bench seed=7 bpm={self.bpm} progression={self.prog} pattern={self.pat}{conn}",
            f"chords {self.chords} {CHORDS[lv]}",
            f"bass {self.bass} {BASS[lv]}" + (f" {kv('ans', ANS_DEF, self.ans)}" if self.voice else ""),
            f"drums {DRUMS[lv]} fills=4",
        ]
        if self.voice:
            lines.append(f"melody card={self.voice} who=Ziggy listen=on {kv('lis', LIS_OFF, self.lis)}")
        lines.append(f"# Banda prueba {n} · {side} · nivel {lv} ({NAMES[lv]})")
        return "\n".join(lines)

T = []
def t(group, band, a, b, title, listen):
    n = len(T) + 1
    T.append({"n": n, "group": group, "title": f"{band.name} · {title}", "case": f"{a} → {b}", "listen": listen,
              "a": band.recipe(n, "A", a), "b": band.recipe(n, "B", b)})

# ── Tres secciones rítmicas sin voz ──────────────────────────────────────────────────────────────
# Funk: nadie empuja. La prueba es de ACENTOS: bajo en corcheas y acordes a contratiempo contra el bombo y la caja.
FUNK = Band("Funk", "Prog_Min_BluesSoul_i7iv7", "SP_Funk8c", 100,
            chords="expr=Offbeat push=off lead=off", bass="expr=ArpeggioUp tone=RepeatedNote")
# Rock: los acordes empujan una corchea (estilo). La prueba es del EMPUJE: quién lo sigue y cómo lo marca la batería.
ROCK = Band("Rock", "Prog_Modal_Mixo_SweetHome", "FF_Rock8c", 116,
            chords="expr=Block push=8 lead=off", bass="expr=Block tone=RepeatedNote")
# Son: acordes por tiempo que empujan una semicorchea, bajo que camina por el acorde. Acentos y empuje a la vez.
SON = Band("Latin son", "Prog_Min_Andaluza", "FF_LatinSon32_8c", 104,
           chords="expr=PerBeat push=16 lead=off", bass="expr=Block tone=ChordToneWalk")

G1 = "Funk · accents (nobody pushes)"
t(G1, FUNK, 0, 1, "they start to listen",
  "A (0): bajo y acordes tocan su figura plana. B (1): **los dos suenan más fuerte donde la batería acentúa**. ¿Se nota, o es demasiado sutil para ser un peldaño?")
t(G1, FUNK, 1, 2, "they share the hits",
  "A (1): solo refuerzan. B (2): **golpes nuevos repartidos: el bajo con el bombo, los acordes con la caja**, sin pisarse.")
t(G1, FUNK, 2, 3, "as one",
  "A (2): repartidos. B (3): además **entran y cierran juntos el fill**, el bajo sigue también los toms y los acordes dan el acorde entero en el acento.")

G2 = "Rock · the push (the chords anticipate)"
t(G2, ROCK, 0, 1, "they follow the push",
  "Los acordes se adelantan una corchea en las dos. A (0): **el bajo se queda en el tiempo** y la batería no lo marca. B (1): el bajo empuja con ellos y la batería añade un bombo.")
t(G2, ROCK, 1, 2, "the drums announce it",
  "A (1): siguen el empuje. B (2): la batería además **pone crash en cambios alternos y prepara la entrada**; el bajo golpea con el bombo y los acordes con la caja.")
t(G2, ROCK, 2, 3, "as one",
  "A (2): crash alterno. B (3): **crash en cada cambio, caja de preparación y hi-hat abierto antes**, y todos entran y cierran el fill. ¿Banda apretada o batería demasiado protagonista?")

G3 = "Latin son · accents and push together"
t(G3, SON, 0, 1, "they start to listen",
  "Acordes por tiempo con empuje de semicorchea. A (0): cada uno a lo suyo. B (1): refuerzan los acentos del son y siguen el empuje.")
t(G3, SON, 1, 2, "they share the hits",
  "A (1): refuerzan. B (2): **bajo con el bombo, acordes con la caja**, crash alterno. Con la clave de fondo, ¿se entiende el reparto?")
t(G3, SON, 2, 3, "as one",
  "A (2): repartidos. B (3): todo junto: fill compartido, crash en cada cambio y acorde entero en el acento. ¿Suma o satura?")

# ── La banda entera con Zig: aquí «conn» mueve además a la voz y al bajo que contesta ────────────
G4 = "The whole band with Zig"
BLUES = Band("Blues", "Prog_Maj_Blues8c", "FF_Rock8c", 110,
             chords="expr=Block push=8 lead=off", bass="expr=Block tone=RepeatedNote",
             voice="zig_blues", lis="breatheInFills=1 breatheChance=0.5 pushWithBand=Push pushAttack=12 bandHits=Avoid",
             ans="phrase=Walk fills=Rest")
GRITO = Band("Grito · funk", "Prog_Modal_Dorico_Vamp", "SP_Funk8c", 100,
             chords="expr=Offbeat push=off lead=off", bass="expr=Block tone=RepeatedNote pstyle=Funk ptech=Slap",
             voice="zig_grito", lis="magnet=1 dodgeSnare=1 bandHits=Double", ans="phrase=Phrases velocity=127")
RISEUP = Band("RiseUp · disco", "Prog_Maj_Axis_8c", "FF_DiscoPulse", 118,
              chords="expr=PerBeat push=8 lead=off", bass="expr=ArpeggioUp tone=RepeatedNote",
              voice="starter_rise_up", lis="breatheInFills=1 landAfterFill=1 anticipateKick=Half pushWithBand=Push pushAttack=12",
              ans="phrase=Arch octave=SecondBarUp fills=Pedal")
t(G4, BLUES, 0, 3, "nobody listens vs everybody does",
  "Las mismas cartas. A (0): cuatro músicos independientes. B (3): **toda la banda como uno**: empuje seguido y marcado, golpes repartidos, y la voz pregunta y el bajo le hace eco. ¿Es esta la diferencia que quieres que dé un combo al máximo?")
t(G4, GRITO, 0, 2, "from nothing to conversation",
  "A (0): independientes. B (2): **se reparten los golpes y conversan**: la voz se imanta y calla en 3–4, el bajo contesta con frases de funk en slap. (Sin eco: con esta melodía no subía.)")
t(G4, RISEUP, 1, 3, "from listening to as one",
  "A (1): todos se escuchan (refuerzos, empuje seguido, la voz respira y anticipa el bombo). B (3): además golpes repartidos, fill compartido, crash en cada cambio y eco del bajo. ¿Se oye como un salto de dos peldaños?")

out = {
    "id": "CONEXION-BANDA",
    "title": "Connection levels · the whole band (rhythm section step by step, then with Zig)",
    "before": [
        "Unity con foco y el Banco compilado. No hace falta script de preparación: todo el material ya existe.",
        "**Esta batería no prueba motor nuevo.** Cada peldaño está montado a mano con ajustes que ya existen, para decidir de oído la tabla que después resolverá el nivel solo.",
        "En A y B la figura de cada carta y el empuje de los acordes son los mismos (eso es estilo); solo cambia **quién escucha a quién**. 0 = independientes, 1 = se escuchan, 2 = conversan (se reparten), 3 = como uno.",
        "Pruebas 1–9: sección rítmica sin voz (la B de una prueba es la A de la siguiente). Pruebas 10–12: la banda entera; escúchalas con **▶ with voice**.",
        "En la nota, di sobre todo **qué peldaño no se distingue del anterior** y qué ajuste sobra o molesta: de ahí sale la tabla definitiva.",
    ],
    "tests": T,
}
p = pathlib.Path(__file__).with_name("juego-banda.json")
p.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(T)} pruebas -> {p.name}")
