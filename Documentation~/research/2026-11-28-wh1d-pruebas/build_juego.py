# WH-1d · batería de pruebas para el Card Bench (juego.json).
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas».
# A = WH-1b (la batería no marca), B = WH-1d con la variante. Mismo caso de la
# página de oído en «case». Uso: python build_juego.py
import json, pathlib

OFF = "drums kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off"

def recipe(n, side, pat, prog, bpm, chords, drums, bass="bass expr=Block tone=RepeatedNote mode=Off hrfollow=on"):
    return "\n".join([
        "clear",
        f"bench seed=7 bpm={bpm} progression={prog} pattern={pat}",
        f"chords expr=Block lines=on restrike=off breath=off pushdens=1 {chords}",
        bass,
        drums,
        f"# WH-1d prueba {n} · {side}",
    ])

def explicit(tokens):
    """B: every drum key spelled out (OFF with the case's changes), so the card's own values never leak in."""
    d = dict(x.split("=") for x in OFF.split()[1:])
    d["leadin"] = "on"
    d.update(dict(x.split("=") for x in tokens.split()))
    return "drums " + " ".join(f"{k}={v}" for k, v in d.items())

T = []
def t(group, title, case, listen, pat, prog, bpm, b_drums, chords="push=8 lead=off", a_drums=OFF,
      a_chords=None, bass=None, a_bass=None):
    n = len(T) + 1
    kw = {} if bass is None else {"bass": bass}
    akw = {} if (a_bass or bass) is None else {"bass": a_bass or bass}
    T.append({
        "n": n, "group": group, "title": title, "case": case, "listen": listen,
        "a": recipe(n, "A", pat, prog, bpm, a_chords or chords, a_drums, **akw),
        "b": recipe(n, "B", pat, prog, bpm, chords, explicit(b_drums), **kw),
    })

G1 = "El bombo marca el empuje (A = WH-1b, B = WH-1d)"
t(G1, "Rock · pop · añadir", "B", "El bombo **añade** un golpe en el & del 4 y conserva el del 1, la opción que preferiste. ¿Suena igual de bien con los sonidos del juego?", "FF_Rock8c", "WH1a_06", 120, "kick=add")
t(G1, "Rock · pop · mover", "A", "El bombo del 1 **se mueve** al & del 4: el 1 queda vacío. Compáralo con la 1.", "FF_Rock8c", "WH1a_06", 120, "kick=move")
t(G1, "Rock · semitono · añadir + crash", "C", "La prueba 1 de WH-1b otra vez: **¿ahora la batería complementa la entrada sincopada?**", "FF_Rock8c", "WH1a_01", 96, "kick=add crash=all")
t(G1, "Funk · tercera menor · añadir", "G", "La prueba 2 de WH-1b con funk.", "SP_Funk8c", "WH1a_02", 100, "kick=add")
t(G1, "Disco · Core Minor · mover", "H", "FF_DiscoPulse (el de TEST_Rhythm) sobre la progresión real. En la página te gustó «muchísimo».", "FF_DiscoPulse", "Prog_Min_ivV_T2_8c", 118, "kick=move")
t(G1, "Rock · Core Minor · crash en compases alternos", "D (nota)", "Tu nota de D: el crash **en un cambio sí y otro no**, para que se note más. ¿Es el nivel 2 que buscabas?", "FF_Rock8c", "Prog_Min_ivV_T2_8c", 120, "kick=add crash=alt")

G2 = "Detalles de la batería (D3)"
t(G2, "Rock · crash + charles callado en el 1", "I", "El 1 queda vacío mientras suena el crash (la propuesta de Music Lab).", "FF_Rock8c", "WH1a_06", 120, "kick=add crash=all hat=mute")
t(G2, "Rock · charles abierto antes", "J", "El charles se abre **un tiempo antes** del empuje. En la página: «B está genial».", "FF_Rock8c", "WH1a_06", 120, "kick=add crash=all hat=mute openhat=on")
t(G2, "Rock · bombo y caja al unísono", "K", "El «hit» corto, sin plato: el de Ringo.", "FF_Rock8c", "WH1a_06", 120, "kick=move snare=on")
t(G2, "Funk · charles callado en el 1", "L", "Las semicorcheas del charles se interrumpen en el 1 del cambio. En la página: «increíble».", "SP_Funk8c", "WH1a_01", 100, "kick=add hat=mute")

G3 = "Jazz y semicorchea"
t(G3, "Jazz · empuje swing, big band", "O", "A: el empuje recto de WH-1b, sin batería. B: **todo empuja en el & swingueado** (tresillo); la caja prepara, bombo y crash en el empuje. En la página: «Excelente».", "SP_Jazz8c", "WH1a_07", 160, "kick=move crash=all hat=mute setup=on", chords="push=swing lead=off", a_chords="push=8 lead=off")
t(G3, "Funk · semicorchea", "P", "La prueba 14 de WH-1b otra vez: el bombo marca la última semicorchea del compás. **¿Ahora funciona?**", "SP_Funk8c", "WH1a_02", 100, "kick=move", chords="push=16 lead=off")
t(G3, "Rock · semicorchea + crash", "S", "Un patrón de corcheas con el empuje en semicorchea y crash.", "FF_Rock8c", "WH1a_06", 120, "kick=move crash=all hat=mute", chords="push=16 lead=off")

G4 = "Fills que desembocan en el empuje (D4)"
t(G4, "Disco · fill cada 4 compases", "T", "A y B con un fill cada 4 compases. En A el fill termina en el 4 y el crash cae en el 1; en B **el fill se corta en el & del 4 y el crash cae con el acorde**.", "FF_DiscoPulse", "WH1a_06", 118, "kick=add fills=4", a_drums=OFF + " fills=4")
t(G4, "Disco · fill + crash · Core Minor", "U", "Lo mismo sobre la progresión real, con crash en cada empuje.", "FF_DiscoPulse", "Prog_Min_ivV_T2_8c", 118, "kick=add crash=all fills=4", a_drums=OFF + " fills=4")

G5 = "La preparación (D5): nota muerta del bajo y bombo fantasma"
LB = "push=8 lead=b leadevery=1"
t(G5, "Rock · preparación B (un tiempo antes)", "W", "La que más gustó en la página («increíble»). A ya tiene el bombo que marca; B añade **la nota muerta y el fantasma un tiempo antes**.", "FF_Rock8c", "WH1a_06", 120, "kick=add", chords=LB, a_drums="drums kick=add leadin=off", a_chords="push=8 lead=off")
t(G5, "Funk · preparación B", "Z", "Lo mismo en funk.", "SP_Funk8c", "WH1a_01", 100, "kick=add", chords=LB, a_drums="drums kick=add leadin=off", a_chords="push=8 lead=off")
t(G5, "Rock · preparación A (en el 4)", "V", "En rock te gustó; en funk, no tanto. ¿Con los sonidos del juego?", "FF_Rock8c", "WH1a_06", 120, "kick=add", chords="push=8 lead=a leadevery=1", a_drums="drums kick=add leadin=off", a_chords="push=8 lead=off")
t(G5, "Funk · semicorchea + preparación C, compases alternos", "R (nota)", "Tu nota de R: «overdone», mejor **un cambio sí y otro no**.", "SP_Funk8c", "WH1a_02", 100, "kick=move", chords="push=16 lead=c leadevery=2", a_drums="drums kick=move leadin=off", a_chords="push=16 lead=off")

G6 = "El bajo vuelve al bombo"
PH = "bass expr=Block tone=RepeatedNote mode=Phrases hrfollow=off"
t(G6, "Bajo en Phrases, siguiendo solo al bombo", "AC / prueba 19", "La prueba 19 de WH-1b: el bajo en Phrases **dejaba de seguir al bombo**. Ahora el bajo no lee el plan (hrfollow=off): solo escucha al bombo, que empuja. ¿Vuelven a coincidir?", "FF_Rock8c", "WH1a_06", 120, "kick=add", bass=PH)
t(G6, "Todo junto · Core Minor", "AD", "Bajo en Phrases, crash al empezar la frase, el 1 vacío y preparación B. En la página: «suena como una banda escuchándose».", "FF_Rock8c", "Prog_Min_ivV_T2_8c", 120, "kick=add crash=phrase hat=mute", chords=LB, a_chords="push=8 lead=off", bass=PH)

out = {
    "id": "WH1D-JUEGO",
    "title": "WH-1d · The drums mark the push (in game)",
    "setup": [
        {"label": "Prepare WH-1a test progressions", "menu": "ALWTTT/Sesiones/WH-1a ▸ Preparar pruebas de líneas (7 progresiones)"},
    ],
    "before": [
        "Unity con foco, MidiGenPlay y el Banco compilados (WH-1d). En una carta de ritmo (TEST Rhythm) hay una categoría plegable «Harmonic Rhythm» con Kick, Crash, Hat on the 1, Snare unison, Open hat prep, Snare set-up y Ghost lead-in; en los acordes, «Push» admite swing y hay «Lead-in» y «Lead-in every».",
        "Las progresiones WH1a_01 … WH1a_07 deben existir (Assets/Dev/TestCards/WH1a). Si no, el botón de arriba las crea.",
        "En el Banco: «B uses A's seed» marcado. Auto-render encendido.",
        "Si en B no cambia nada: con logGenerator encendido, la consola dice «WH-1d prepass … pushed=N/M» (orquestador) y «[WH-1d] … marks the plan» (batería). Si dice «no plan», la progresión no se resolvió antes de componer.",
        "A es WH-1b tal cual (la batería no marca); B, WH-1d. Las notas del render dicen «drums mark kick=…».",
    ],
    "tests": T,
}
d = pathlib.Path(__file__).parent
(d / "juego.json").write_text(json.dumps(out, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print("juego.json", len(T), "tests")
