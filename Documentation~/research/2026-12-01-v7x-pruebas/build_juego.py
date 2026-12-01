# V7x · batería de pruebas para el Card Bench (juego.json): el bajo responde, el ataque en los empujes
# y la propuesta de escucha de cada carta de Zig.
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas».
# Todas las claves de escucha (lis.*) y de respuesta (ans.*) van escritas en A y en B: nada de la carta
# ni de los valores por defecto se cuela. «case» = el caso de la página de oído. Uso: python build_juego.py
import json, pathlib

LIS_OFF = {
    "breatheInFills": "0", "breatheChance": "1", "landAfterFill": "0", "magnet": "0", "holdOnCrash": "0",
    "anticipateKick": "Off", "dodgeSnare": "0", "pushWithBand": "Off", "pushAttack": "0", "pushBreath": "0",
    "bandHits": "Ignore", "shortUnison": "1", "turnsWithBass": "0",
}
ANS_OFF = {"mode": "Off", "phrase": "Arch", "length": "BothBars", "octaveUp": "0", "yieldToFills": "0", "velocity": "100"}

def lis(tokens):
    d = dict(LIS_OFF)
    d.update(dict(x.split("=") for x in tokens.split()))
    return "listen=on " + " ".join(f"lis.{k}={v}" for k, v in d.items())

def ans(tokens):
    d = dict(ANS_OFF)
    d.update(dict(x.split("=") for x in tokens.split()))
    return " ".join(f"ans.{k}={v}" for k, v in d.items())

DRUMS_OFF = "kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off"
DRUMS_PUSH = "kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off"
BASS = "expr=Block tone=RepeatedNote mode=Off hrfollow=on"
PULSE = "expr=ArpeggioUp tone=RepeatedNote mode=Off hrfollow=on"
PUSH = "push=8 lead=off mode=Off"
PLAIN = "push=off lead=off mode=Off"
STABS = "push=8 lead=off mode=AttacksAndGaps stab=0.5"
TURNS = "turnsWithBass=1"

def recipe(n, side, card, pat, prog, bpm, chords, drums, bass, bass_ans, melody):
    return "\n".join([
        "clear",
        f"bench seed=7 bpm={bpm} progression={prog} pattern={pat}",
        f"chords expr=Block {chords}",
        f"bass {bass} {ans(bass_ans)}",
        f"drums {drums}",
        f"melody card={card} who=Ziggy {melody}".rstrip(),
        f"# V7x prueba {n} · {side}",
    ])

T = []
def t(group, title, case, listen, card, a_lis, b_lis, a_ans="mode=Off", b_ans="mode=Off", pat="FF_Rock8c",
      prog="WH1a_06", bpm=110, chords=PLAIN, drums=DRUMS_OFF, bass=BASS):
    n = len(T) + 1
    mel = lambda x: "" if x is None else lis(x)
    T.append({
        "n": n, "group": group, "title": title, "case": case, "listen": listen,
        "a": recipe(n, "A", card, pat, prog, bpm, chords, drums, bass, a_ans, mel(a_lis)),
        "b": recipe(n, "B", card, pat, prog, bpm, chords, drums, bass, b_ans, mel(b_lis)),
    })

G1 = "The bass answers (which phrase)"
t(G1, "Blues · the arch", "A", "La voz canta los compases 1–2 y calla en 3–4. A: el bajo sigue igual (la prueba 14 de V7). B: **el bajo contesta** con el arco en corcheas. ¿Se oye como pregunta y respuesta?",
  "zig_blues", TURNS, TURNS, b_ans="mode=On phrase=Arch")
t(G1, "Blues · arch vs walking", "B", "A: el arco en corcheas. B: **walking en negras** con nota de paso. ¿Cuál contesta mejor en un blues?",
  "zig_blues", TURNS, TURNS, a_ans="mode=On phrase=Arch", b_ans="mode=On phrase=Walk")
t(G1, "Blues · arch vs Music Lab phrases", "C", "A: el arco. B: **las frases de Music Lab** (el modo Phrases de las cartas, estilo rock), ancladas al bombo y al crash.",
  "zig_blues", TURNS, TURNS, a_ans="mode=On phrase=Arch", b_ans="mode=On phrase=Phrases", bass=BASS + " pstyle=Rock")
t(G1, "Grito · funk · arch vs funk phrases", "D / E", "Con el patrón de funk y una voz ocupada. A: el arco. B: **frases de funk** (cortas, con octava y séptima).",
  "zig_grito", TURNS, TURNS, a_ans="mode=On phrase=Arch", b_ans="mode=On phrase=Phrases", bass=BASS + " pstyle=Funk",
  pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100)

G2 = "How it answers"
t(G2, "RiseUp · an octave up", "G", "A: la respuesta en el registro del bajo. B: **una octava arriba**. ¿Se distingue mejor como voz que contesta, o pierde el suelo?",
  "starter_rise_up", TURNS, TURNS, a_ans="mode=On phrase=Arch", b_ans="mode=On phrase=Arch octaveUp=1", pat="FF_DiscoPulse", bpm=118)
t(G2, "Balada · only bar 3", "H", "A: la respuesta dura los compases 3 y 4. B: **solo el 3**; en el 4 el bajo vuelve a su nota y queda aire antes de la voz.",
  "zig_balada", TURNS, TURNS, a_ans="mode=On phrase=Arch", b_ans="mode=On phrase=Arch length=FirstBar", bpm=84)
t(G2, "Blues · leave the fill to the drums", "I", "Fill de batería cada 4 compases (en el 4). A: el bajo contesta encima del fill. B: **calla en el fill**: voz, bajo y batería se turnan.",
  "zig_blues", TURNS, TURNS, a_ans="mode=On phrase=Arch", b_ans="mode=On phrase=Arch yieldToFills=1", drums=DRUMS_OFF + " fills=4")
t(G2, "Blues · with the push", "K", "Acordes y bajo empujan una corchea y la voz empuja con ellos. A: el bajo no contesta. B: **contesta y empuja**: la respuesta entra en el «y» del 4 y deja pasar la nota empujada del compás 1.",
  "zig_blues", TURNS + " pushWithBand=Push pushAttack=12", TURNS + " pushWithBand=Push pushAttack=12", b_ans="mode=On phrase=Arch",
  chords=PUSH, drums=DRUMS_PUSH)
t(G2, "Showtime · a bass card that already moves", "J", "El bajo toca corcheas todo el tiempo (ArpeggioUp, Repeated Note). A: sigue igual en 3–4. B: contesta. **¿Hay contraste suficiente** cuando la carta ya se mueve? (Si no, la variante J: simplificar bajo la voz.)",
  "starter_showtime", TURNS, TURNS, b_ans="mode=On phrase=Arch", bass=PULSE, pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100)

G3 = "Attack on the pushes"
PV7 = "pushWithBand=Push"
t(G3, "RiseUp · +12 on the pushed note", "L", "**Con ▶ with voice.** A: el empuje de V7. B: +12 de velocidad en la nota que empuja (más volumen y tensión en la voz de Zig). ¿Ahora se oye el empuje?",
  "starter_rise_up", PV7, PV7 + " pushAttack=12", chords=PUSH, drums=DRUMS_PUSH)
t(G3, "RiseUp · +12 vs +24", "M", "**Con ▶ with voice.** A: +12. B: +24. ¿Mejor, o ya grita?",
  "starter_rise_up", PV7 + " pushAttack=12", PV7 + " pushAttack=24", chords=PUSH, drums=DRUMS_PUSH)
t(G3, "RiseUp · +12 and a breath before", "N", "**Con ▶ with voice.** A: +12. B: +12 y **una semicorchea de silencio antes** de la nota empujada, para que entre limpia.",
  "starter_rise_up", PV7 + " pushAttack=12", PV7 + " pushAttack=12 pushBreath=1", chords=PUSH, drums=DRUMS_PUSH)
t(G3, "Balada · +12 and a breath, slow", "O", "**Con ▶ with voice.** Lo mismo que la anterior con la Balada a 84 BPM. A: el empuje de V7 (tu prueba 9, ✓). B: +12 y el respiro.",
  "zig_balada", PV7, PV7 + " pushAttack=12 pushBreath=1", bpm=84, chords=PUSH, drums=DRUMS_PUSH)

G4 = "Zig's cards with their proposed listening"
FULL = dict(chords=STABS, drums=DRUMS_PUSH + " fills=4")
t(G4, "Balada · breathe and push with attack", "Ba", "A: la carta como está hoy. B: **la propuesta**: respira en el fill y empuja con la banda (+12).",
  "zig_balada", None, "breatheInFills=1 pushWithBand=Push pushAttack=12", bpm=84, **FULL)
t(G4, "Blues · turns with the bass, breathe 50 %, leave holes", "Bl", "A: la carta como está. B: **la carta de la pregunta y respuesta**: canta 1–2, el bajo contesta 3–4 (arco) y deja el fill a la batería; respira en la mitad de los fills y deja hueco a los acordes.",
  "zig_blues", None, "breatheInFills=1 breatheChance=0.5 pushWithBand=Push pushAttack=12 bandHits=Avoid turnsWithBass=1",
  b_ans="mode=On phrase=Arch yieldToFills=1", pat="SP_Funk8c", **FULL)
t(G4, "Grito · breathe, magnet and holes", "Gr", "A: la carta como está. B: tus tres ✓ del Grito juntos: imantar (3), hueco (11) y respirar en el fill.",
  "zig_grito", None, "breatheInFills=1 magnet=1 bandHits=Avoid", pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100, **FULL)
t(G4, "RiseUp · the one that listens the most", "Ru", "A: la carta como está. B: respirar, aterrizar tras el fill (8), anticipar el bombo la mitad (5), empujar con ataque y hueco (15).",
  "starter_rise_up", None, "breatheInFills=1 landAfterFill=1 anticipateKick=Half pushWithBand=Push pushAttack=12 bandHits=Avoid",
  pat="FF_DiscoPulse", bpm=118, **FULL)
t(G4, "Showtime · the defaults", "Sh", "A: la carta como está. B: los valores por defecto del bloque: respirar, empujar (+12) y hueco.",
  "starter_showtime", None, "breatheInFills=1 pushWithBand=Push pushAttack=12 bandHits=Avoid", pat="SP_Funk8c", **FULL)

out = {
    "id": "V7X-JUEGO",
    "title": "V7x · The bass answers the voice (in game)",
    "before": [
        "Unity con foco, MidiGenPlay y el Banco compilados (V7x). La carta de bajo tiene un bloque «Answer the voice» (On por defecto); la receta `bass` acepta `ans.<campo>=<valor>` y la de `melody`, `lis.pushAttack` y `lis.pushBreath`. `lis.reinforce` ya no existe.",
        "El bajo solo contesta cuando la melodía deja turnos (`lis.turnsWithBass=1`). La banda es la misma en A y en B salvo lo que dice cada prueba.",
        "**Escucha con ▶ with voice** las pruebas de ataque (10–13) y las de las cartas (14–18).",
        "En la consola: `[V7X-ANSWER] Bench:` dice el bloque del bajo de cada render y `[BassTrackComposer] V7x answers the voice:` cuántas ventanas y notas contestó (con Log Generator encendido).",
    ],
    "tests": T,
}
p = pathlib.Path(__file__).with_name("juego.json")
p.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(T)} pruebas → {p.name}")
