# Construye index.html = head.part (estilo de WH-1a) + body.part, con el
# planificador de líneas de WH-1a (voicing) y el plan de ritmo armónico dentro.
import pathlib
d = pathlib.Path(__file__).parent
head = (d / "head.part").read_text(encoding="utf-8")
body = (d / "body.part").read_text(encoding="utf-8")
lines = (d.parent / "2026-11-26-wh1a-pruebas" / "planner.js").read_text(encoding="utf-8")
hr = (d / "hrplan.js").read_text(encoding="utf-8")
out = head + body.replace("/*PLANNER*/", lines + "\n" + hr)
(d / "index.html").write_text(out, encoding="utf-8")
print("index.html", len(out))
