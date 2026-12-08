# -*- coding: utf-8 -*-
"""MGP-MEL-GLIDE-1 · batería de pruebas para el Banco de cartas de ALWTTT (Card Bench ▸ Test battery).
Genera juego.json. Uso: python build_juego.py
Claves de receta nuevas (CardBenchWindow, MEL-GLIDE-BENCH): melody glide=off|slurred|connected|all,
gli.<campo>=<valor> (MelodyGlideSettings) e inst=<MIDIInstrumentSO>."""
import io, json

BAND = ("clear\n"
        "bench seed=7 bpm={bpm} progression=WH1a_06 pattern=FF_Rock8c\n"
        "chords expr=Block push=off lead=off mode=Off\n"
        "bass expr=Block tone=RepeatedNote mode=Off hrfollow=on\n"
        "drums kick=off crash=off hat=keep snare=off openhat=off setup=off leadin=off\n")

def rec(mel, bpm=96):
    return BAND.format(bpm=bpm) + "melody " + mel

SAW = "card=TEST_MelodyFigure who=Ziggy inst=Saw_Wave figseed=7 figvary=0 fig.rests=0"
tests = []
def t(group, title, listen, a, b, bpm=96):
    n = len(tests) + 1
    tests.append({"n": n, "group": group, "title": title, "case": "NUEVO", "listen": listen,
                  "a": rec(a, bpm) + f"\n# GLIDE prueba {n} · A", "b": rec(b, bpm) + f"\n# GLIDE prueba {n} · B"})

G1 = "Apagado contra encendido (Saw Wave)"
t(G1, "Connected · notas pegadas",
  "En B, las notas que van pegadas a la anterior **entran resbalando** desde ella, como la cinta de un Moog. "
  "¿Se oye el resbalón? ¿Sin clics y sin notas que queden desafinadas? Si B suena igual que A, mira en la "
  "consola `[MelodyTrackComposer] (figure)`: debe decir `glide=Connected (n)`; si no aparece, no hubo notas pegadas.",
  SAW + " glide=off", SAW + " glide=connected")
t(G1, "All · todas las notas",
  "En B resbalan **todas** las notas menos la primera, también después de un silencio. ¿Suena a sinte "
  "monofónico o a instrumento desafinado? Fíjate también en **acordes y bajo: deben sonar igual que en A**.",
  SAW + " glide=off", SAW + " glide=all")
t(G1, "Slurred · solo las ligadas",
  "Melodía con notas largas partidas en dos ligadas (`fig.slides=1`). En B solo resbala la **segunda nota de "
  "cada ligadura**; el resto entra limpio. ¿Es el más musical de los tres modos?",
  SAW + " fig.density=0.3 fig.slides=1 glide=off", SAW + " fig.density=0.3 fig.slides=1 glide=slurred")

G2 = "Cuánto dura el resbalón"
t(G2, "Largo: 0,3 beats",
  "A = 0,15 beats (por defecto); B = 0,3. ¿El largo suena a **portamento con carácter** o a borracho? "
  "Sirve además para confirmar que lo que oyes es el glide.",
  SAW + " glide=all gli.timeBeats=0.15", SAW + " glide=all gli.timeBeats=0.3 gli.maxNoteFraction=0.75")
t(G2, "Corto: 0,06 beats",
  "A = 0,15; B = 0,06. ¿El corto se sigue oyendo como resbalón, o ya es solo un **ataque más blando**? "
  "(Candidato a valor de fábrica si 0,15 cansa.)",
  SAW + " glide=all gli.timeBeats=0.15", SAW + " glide=all gli.timeBeats=0.06")

G3 = "Límites"
t(G3, "Saltos grandes: scoop o nada",
  "Figura de saltos (`Leaps`). A = solo resbalan los pasos de hasta 2 semitonos (`maxIntervalSemitones=2`); "
  "B = también los saltos hasta la octava, que entran con un **scoop corto desde 2 semitonos** (el rango del bend). "
  "¿El scoop en los saltos suma o ensucia?",
  SAW + " fig.figure=Leaps figseed=11 glide=all gli.maxIntervalSemitones=2",
  SAW + " fig.figure=Leaps figseed=11 glide=all gli.maxIntervalSemitones=12")
t(G3, "Tempo rápido (150)",
  "A 150 BPM y con mucha densidad. El resbalón nunca pasa de media nota. ¿Alguna nota **no llega a su altura** "
  "o suena desafinada? ¿Queda algo raro al cerrar el loop?",
  SAW + " fig.density=0.9 glide=off", SAW + " fig.density=0.9 glide=all", bpm=150)
t(G3, "Otro timbre: Violin",
  "Lo mismo que la prueba 1, con violín. ¿El glide sirve en un timbre acústico, o **solo en los sintes**? "
  "(Decide qué cartas podrían llevarlo.)",
  SAW.replace("Saw_Wave", "Violin") + " glide=off", SAW.replace("Saw_Wave", "Violin") + " glide=connected")

G4 = "La voz de Zig"
t(G4, "Balada con ▶ with voice",
  "Pulsa **▶ with voice** en A y en B. Lo esperado es que **suenen igual**: la voz de Zig no debería leer el "
  "pitch bend (sus ligados van por CC68). Si B suena distinto o peor, apúntalo: habría que apagar el glide "
  "cuando canta Zig. Con ▶ normal sí debe oírse el resbalón en el instrumento MIDI.",
  "card=zig_balada who=Ziggy figvary=0 glide=off", "card=zig_balada who=Ziggy figvary=0 glide=all", bpm=84)

doc = {
    "id": "GLIDE-JUEGO",
    "title": "MGP-MEL-GLIDE-1 · Melody glide (in game)",
    "before": [
        "Unity con foco y todo compilado: la receta `melody` acepta `glide=off|slurred|connected|all`, "
        "`gli.<campo>=<valor>` e `inst=<instrumento>`. Si una receta dice «⚠ not understood: glide», el Banco no recompiló.",
        "A y B llevan la misma semilla, banda y melodía: **solo cambia el glide**. Usa «⇄ Toggle A/B».",
        "En la consola, `[MEL-GLIDE] Bench:` dice el glide aplicado a cada render. `[MelodyTrackComposer] (figure)` "
        "añade `glide=<modo> (n)` con cuántas notas resbalan (solo si el log del generador está encendido y el "
        "filtro de logs no lo oculta).",
        "El glide solo actúa en modo figura y con un rango de ±2 semitonos.",
    ],
    "tests": tests,
}
io.open("juego.json", "w", encoding="utf-8", newline="\n").write(json.dumps(doc, ensure_ascii=False, indent=1) + "\n")
print(len(tests), "pruebas")
