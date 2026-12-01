# Construye index.html = head.part (estilo de WH-1d) + body.part, con el planificador de líneas (WH-1a),
# el plan de ritmo armónico (WH-1b), la batería que lo marca (WH-1d), el Taller de melodías (motor-voz.js +
# motor-canto.js), el motor de frases del Taller de bajo (PHR = BassPhrasePlanner), la escucha de la voz
# (listen.js), la respuesta del bajo (answer.js, prototipo de BassAnswerPlanner) y los casos.
# Patrones y cartas: los de la página de V7 (2026-11-30-v7-pruebas/patterns.json y cartas/cartas-notas.json).
import pathlib
d = pathlib.Path(__file__).parent
R = d.parent
V7 = R / "2026-11-30-v7-pruebas"
REF = pathlib.Path(r"D:\Projects\ALWTTT25\Docs\reference")
TM = REF / "taller-melodia"
rd = lambda p: p.read_text(encoding="utf-8")
head = rd(R / "2026-11-28-wh1d-pruebas" / "head.part")
head = head.replace("<title>WH-1d · La batería empuja</title>", "<title>V7x · El bajo responde</title>").replace("Hoja de pruebas WH-1d", "Hoja de pruebas V7x")
assert "<title>V7x · El bajo responde</title>" in head
body = rd(d / "body.part")
tb = rd(REF / "taller-bajo" / "template.html")
phr = tb[tb.index("const PHR = (() => {"):tb.index("/*/ENGINE*/")]
assert phr.rstrip().endswith("})();")
voz, canto = rd(TM / "motor-voz.js"), rd(TM / "motor-canto.js")
js = "\n".join([
    rd(R / "2026-11-26-wh1a-pruebas" / "planner.js"),
    rd(R / "2026-11-28-wh1b-pruebas" / "hrplan.js"),
    rd(R / "2026-11-28-wh1d-pruebas" / "drumplan.js"),
    voz, canto, phr,
    rd(d / "listen.js"), rd(d / "answer.js"),
    "const PATTERNS=" + rd(V7 / "patterns.json") + ";",
    "const CARTAS=" + rd(V7 / "cartas" / "cartas-notas.json") + ";",
    rd(d / "cases.js"),
])
assert "</script" not in voz + canto + phr
# Web Worker de la voz de Zig: los dos motores y el mismo onmessage que el Taller de melodías.
worker = "\n".join([voz, canto, """self.onmessage = (ev) => {
  const m = ev.data; let r;
  if (m.tipo === 'juego') r = MC.cantarJuego(m.notas, m.perfil, m.opts);
  else r = MC.cantarV2(m.notas, m.voz, m.opts);
  MC.normalizar(r.audio, 0.11);
  self.postMessage({ id: m.id, audio: r.audio }, [r.audio.buffer]);
};"""])
assert body.count("/*WORKER*/") == 1 and body.count("/*PLANNER*/") == 1
out = head + body.replace("/*WORKER*/", worker).replace("/*PLANNER*/", js)
(d / "index.html").write_text(out, encoding="utf-8")
print("index.html", len(out))
