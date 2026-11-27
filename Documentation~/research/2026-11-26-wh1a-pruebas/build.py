# Construye index.html = page.html con planner.js dentro (una sola fuente del planificador).
import pathlib
d = pathlib.Path(__file__).parent
page = (d / "page.html").read_text(encoding="utf-8")
pl = (d / "planner.js").read_text(encoding="utf-8")
(d / "index.html").write_text(page.replace("/*PLANNER*/", pl), encoding="utf-8")
print("index.html", len(page) + len(pl))
