# V7 · batería de pruebas para el Card Bench (juego.json): la melodía escucha a la banda.
# Formato: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Batería de pruebas».
# A = la carta de Zig tal como está (escucha apagada), B = la misma con la escucha (lis.*).
# Misma banda en A y en B. «case» = el caso de la página de oído. Uso: python build_juego.py
import json, pathlib

# B con TODAS las claves de escucha escritas: nada de la carta ni de los valores por defecto se cuela.
LIS_OFF = {
    "breatheInFills": "0", "breatheChance": "1", "landAfterFill": "0", "magnet": "0", "holdOnCrash": "0",
    "anticipateKick": "Off", "dodgeSnare": "0", "reinforce": "0", "pushWithBand": "Off", "bandHits": "Ignore",
    "shortUnison": "1", "turnsWithBass": "0",
}

def lis(tokens):
    d = dict(LIS_OFF)
    d.update(dict(x.split("=") for x in tokens.split()))
    return "listen=on " + " ".join(f"lis.{k}={v}" for k, v in d.items())

DRUMS_OFF = "kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off"
BASS = "bass expr=Block tone=RepeatedNote mode=Off hrfollow=on"

def recipe(n, side, card, pat, prog, bpm, chords, drums, melody_extra):
    return "\n".join([
        "clear",
        f"bench seed=7 bpm={bpm} progression={prog} pattern={pat}",
        f"chords expr=Block {chords}",
        BASS,
        f"drums {drums}",
        f"melody card={card} who=Ziggy {melody_extra}".rstrip(),
        f"# V7 prueba {n} · {side}",
    ])

T = []
def t(group, title, case, listen, card, b_lis, pat="FF_Rock8c", prog="WH1a_06", bpm=110,
      chords="push=off lead=off mode=Off", drums=DRUMS_OFF, a_lis=None):
    n = len(T) + 1
    T.append({
        "n": n, "group": group, "title": title, "case": case, "listen": listen,
        "a": recipe(n, "A", card, pat, prog, bpm, chords, drums, lis(a_lis) if a_lis is not None else ""),
        "b": recipe(n, "B", card, pat, prog, bpm, chords, drums, lis(b_lis)),
    })

PUSH = "push=8 lead=off mode=Off"
STABS = "push=off lead=off mode=AttacksAndGaps stab=0.5"

G1 = "Respirar en el fill (la prioridad)"
t(G1, "Balada · respirar en cada fill", "A", "La voz deja el fill a la batería (fill cada 4 compases). Pulsa **▶ with voice** en A y en B: ¿se oye a la banda «contestando» en el hueco?",
  "zig_balada", "breatheInFills=1", bpm=84, drums=DRUMS_OFF + " fills=4")
t(G1, "Blues · respirar al 50 %", "A (nota)", "Tu nota de A: **con un % configurable**. Fill cada 2 compases y la voz respira en la mitad (sembrado: la misma canción respira en los mismos fills). ¿Suena a decisión o a azar?",
  "zig_blues", "breatheInFills=1 breatheChance=0.5", pat="SP_Funk8c", drums=DRUMS_OFF + " fills=2")

G2 = "Qué hace la voz con la batería"
t(G2, "Grito · imantar (b)", "E", "Un ataque a una semicorchea de un bombo o caja fuertes salta encima. En la página: «mucho más orgánica».",
  "zig_grito", "magnet=1", pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100)
t(G2, "Balada · nota larga en el crash (c)", "F", "La nota del crash se sostiene hasta el siguiente tiempo fuerte. Con el crash en cada cambio para que haya más.",
  "zig_balada", "holdOnCrash=1", bpm=84, chords=PUSH, drums="kick=add crash=all hat=keep snare=off openhat=off setup=off leadin=off")
t(G2, "RiseUp · anticipar el bombo, la mitad (f)", "I", "La nota del 3 pasa al «y» del 2 en un compás de cada dos. En la página: «se nota la diferencia».",
  "starter_rise_up", "anticipateKick=Half")
t(G2, "Showtime · esquivar la caja (f′)", "J", "La nota larga que cae con la caja del 2 o el 4 pasa al «y». Music Lab la desaconseja; a ti te gustó. ¿Con la voz?",
  "starter_showtime", "dodgeSnare=1")
t(G2, "Balada · reforzar (a), con la voz", "D", "En la página no se oyó con el sinte (D ✗). **Escúchala solo con ▶ with voice**: +16 en los acentos fuertes, −8 en el resto. ¿Ahora se nota? Si no, se borra.",
  "zig_balada", "reinforce=1", bpm=84)
t(G2, "RiseUp · aterrizar tras el fill (e)", "C", "La nota del crash que cierra el fill suena más fuerte y dura dos tiempos. En la página no destacaba (C ~): ¿con la voz y los sonidos del juego?",
  "starter_rise_up", "breatheInFills=1 landAfterFill=1", pat="FF_DiscoPulse", bpm=118, drums=DRUMS_OFF + " fills=4")

G3 = "Empujar con la banda (niveles)"
t(G3, "Balada · nivel 1: empujar", "K", "Acordes y bajo empujan una corchea y el bombo lo marca. A: la voz se queda en el 1 (nivel 0). B: la voz empuja con ellos. En la página: «B suena coordinado».",
  "zig_balada", "pushWithBand=Push", bpm=84, chords=PUSH, drums="kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off")
t(G3, "Grito · nivel 1 frente a nivel 2", "M / N", "A = nivel 1 (empujar). B = nivel 2: además calla en la preparación y respira con la banda (la banda respira una corchea y prepara). En la página: «se sienten los espacios».",
  "zig_grito", "pushWithBand=PushLeadBreath", pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100,
  chords="push=8 breath=8 lead=b leadevery=1 mode=Off", drums="kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=on",
  a_lis="pushWithBand=Push")

G4 = "Hueco o unísono con acordes y bajo"
t(G4, "Grito · dejar hueco", "P / S", "Los acordes golpean en cada bombo o caja fuerte (Attacks + Gaps, stab de corchea). B: la voz **deja el hueco**. Tu veredicto general: «los huecos añaden mucho a la expresión».",
  "zig_grito", "bandHits=Avoid", pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100, chords=STABS)
t(G4, "Grito · unísono corto", "R", "Lo contrario: la voz golpea **con** los acordes, una corchea. En la página: «me gusta muchísimo».",
  "zig_grito", "bandHits=Double shortUnison=1", pat="SP_Funk8c", prog="Prog_Min_ivV_T2_8c", bpm=100, chords=STABS)
t(G4, "Blues · unísono solo en el compás de giro", "T", "El unísono como momento: solo en el compás 4 de cada frase. En la página: «suena intencionado».",
  "zig_blues", "bandHits=DoubleTurn shortUnison=1", pat="SP_Funk8c", chords=STABS)

G5 = "Turnos voz–bajo (X, versión mínima)"
t(G5, "Blues · la voz canta 1–2 y calla 3–4", "X", "**Solo la mitad de X:** la voz calla en los compases 3–4 de cada frase; el bajo todavía no responde (sigue igual). ¿El hueco ya invita a la respuesta? La parte del bajo es el siguiente paso.",
  "zig_blues", "turnsWithBass=1")

G6 = "Todo junto"
t(G6, "RiseUp · respirar + empujar + hueco", "U / V", "La combinación candidata a valor por defecto de las cartas: respirar en el fill, empujar (nivel 1) y dejar hueco. En la página: «increíble».",
  "starter_rise_up", "breatheInFills=1 pushWithBand=Push bandHits=Avoid",
  chords="push=8 lead=off mode=AttacksAndGaps stab=0.5", drums="kick=add crash=off hat=keep snare=off openhat=off setup=off leadin=off fills=4")

out = {
    "id": "V7-JUEGO",
    "title": "V7 · The melody listens to the band (in game)",
    # Sin «setup»: WH1a_06 (I–V–vi–IV) ya está en git (ALWTTT 7e907dc) y Prog_Min_ivV_T2_8c es de Resources.
    # El botón de WH-1a solo la recreaba, y de paso tocaba TEST_Chords_StyleBundle: no hace falta.
    "before": [
        "Unity con foco, MidiGenPlay y el Banco compilados (V7). En una carta de melodía hay un bloque «Listen to the band» (Off por defecto); la receta `melody` acepta `listen=on` y `lis.<campo>=<valor>`.",
        "Las cartas son las reales de Zig (Balada, Blues, Grito, RiseUp, Showtime). A = la carta como está hoy; B = la misma con la escucha. La banda es la misma en A y en B.",
        "**Escucha cada prueba con ▶ with voice** (Zig cantando): la página de oído usaba un sinte. La 7 (reforzar) solo tiene sentido con la voz.",
        "En la consola, `[V7-LISTEN] Bench:` dice qué escucha cada render; `[MelodyTrackComposer] (figure)` dice `listen=On` y `D0=sounding-chord` cuando la banda empuja.",
    ],
    "tests": T,
}
p = pathlib.Path(__file__).with_name("juego.json")
p.write_text(json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(T)} pruebas → {p.name}")
