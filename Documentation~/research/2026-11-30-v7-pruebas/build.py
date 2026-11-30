# Construye index.html = head.part (estilo de WH-1d) + body.part, con el planificador de líneas (WH-1a),
# el plan de ritmo armónico (WH-1b), la batería que lo marca (WH-1d), el Taller de melodías (motor-voz.js +
# motor-canto.js: componer, la misma melodía del modo figura), el prototipo de escucha (listen.js) y los casos.
import pathlib, subprocess
d = pathlib.Path(__file__).parent
R = d.parent
TM = pathlib.Path(r"D:\Projects\ALWTTT25\Docs\reference\taller-melodia")
subprocess.run(["python", str(d / "build_patterns.py")], check=True)
head = (R / "2026-11-28-wh1d-pruebas" / "head.part").read_text(encoding="utf-8")
head = head.replace("<title>WH-1d · La batería empuja</title>", "<title>V7 · La voz escucha</title>").replace("Hoja de pruebas WH-1d", "Hoja de pruebas V7")
assert "<title>V7 · La voz escucha</title>" in head
body = (d / "body.part").read_text(encoding="utf-8")
js = "\n".join([
    (R / "2026-11-26-wh1a-pruebas" / "planner.js").read_text(encoding="utf-8"),
    (R / "2026-11-28-wh1b-pruebas" / "hrplan.js").read_text(encoding="utf-8"),
    (R / "2026-11-28-wh1d-pruebas" / "drumplan.js").read_text(encoding="utf-8"),
    (TM / "motor-voz.js").read_text(encoding="utf-8"),
    (TM / "motor-canto.js").read_text(encoding="utf-8"),
    (d / "listen.js").read_text(encoding="utf-8"),
    "const PATTERNS=" + (d / "patterns.json").read_text(encoding="utf-8") + ";",
    "const CARTAS=" + (d / "cartas" / "cartas-notas.json").read_text(encoding="utf-8") + ";",
    (d / "cases.js").read_text(encoding="utf-8"),
])
voz, canto = (TM / "motor-voz.js").read_text(encoding="utf-8"), (TM / "motor-canto.js").read_text(encoding="utf-8")
assert "</script" not in voz + canto
# Web Worker de la voz de Zig: los dos motores y el mismo onmessage que el Taller de melodías (template.html).
worker = "\n".join([voz, canto, """self.onmessage = (ev) => {
  const m = ev.data; let r;
  if (m.tipo === 'juego') r = MC.cantarJuego(m.notas, m.perfil, m.opts);
  else r = MC.cantarV2(m.notas, m.voz, m.opts);
  MC.normalizar(r.audio, 0.11);
  self.postMessage({ id: m.id, audio: r.audio }, [r.audio.buffer]);
};"""])
assert body.count("/*WORKER*/") == 1
out = head + body.replace("/*WORKER*/", worker).replace("/*PLANNER*/", js)
(d / "index.html").write_text(out, encoding="utf-8")
print("index.html", len(out))
